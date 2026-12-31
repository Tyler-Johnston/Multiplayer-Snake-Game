using Microsoft.Xna.Framework;
using Shared.Components;
using Shared.Entities;
using Shared.Messages;
using Shared.Systems;
using Shared;
using System.Collections.Generic;
using System;

namespace Server
{
    public class GameModel
    {
        private Dictionary<int, int> m_invincible = new Dictionary<int, int>(); // SnakeIds of invincible snakes
        private int m_nextSnakeId = 0;
        private int m_nextFoodId = 0;
        private HashSet<int> m_clients = new HashSet<int>();
        private Dictionary<uint, Entity> m_entities = new Dictionary<uint, Entity>();
        internal IReadOnlyDictionary<uint, Entity> entities => m_entities;
        private Dictionary<int, uint> m_clientToEntityId = new Dictionary<int, uint>();
        private List<Entity> m_foodList = new List<Entity>();
        private Random random = new Random();

        private int maxFoodThreshold = 100;
        private const float foodUpdateInterval = 5f;
        private float foodUpdateTime = 0f;
        private const float foodAnimateInterval = 1f;
        private float foodAnimateTime = 0f;
        private int minFoodSize = 20;
        private int maxFoodSize = 70;
        private const int maxNameLength = 12;
        private const float snakeSize = 50;
        private const float snakeMoveRate = 0.2f;
        private const int spawnMargin = 400;
        private const int spawnAttempts = 20;

        Systems.Network m_systemNetwork;
        Systems.PlayerMovement m_systemMovement = new Server.Systems.PlayerMovement();

        public GameModel()
        {
            m_systemNetwork = new Server.Systems.Network(entityToClientId, m_systemMovement);
        }

        /// <summary>
        /// This is where the server-side simulation takes place.  Messages
        /// from the network are processed and then any necessary client
        /// updates are sent out.
        /// </summary>
        public void update(TimeSpan elapsedTime)
        {
            foreach (var item in m_invincible)
            {
                m_invincible[item.Key] = item.Value + elapsedTime.Milliseconds;
                if (item.Value >= 3000) 
                {
                    m_invincible.Remove(item.Key);
                }
            }
            m_systemNetwork.update(elapsedTime, MessageQueueServer.instance.getMessages());
            m_systemMovement.update(elapsedTime);
            checkSnakeCollisionwithFood(elapsedTime);
            removeSnakesAtBorders(elapsedTime);
            checkSnakeCollision(elapsedTime);

            foodUpdateTime += (float)elapsedTime.TotalSeconds;
            if (foodUpdateTime >= foodUpdateInterval)
            {
                updateFood();
                foodUpdateTime = 0f;
            }
        }

        private IEnumerable<Entity> snakes => m_entities.Values.Where(e => e.contains<Trail>());

        private void checkSnakeCollision(TimeSpan elapsedTime)
        {
            var bodies = snakes.Select(snake => (snake, pieces: SnakeMotion.pieces(snake))).ToList();

            // Which snakes died, and the snake each one ran into
            var deaths = new List<(Entity snake, Entity killer)>();
            foreach (var (snake, _) in bodies)
            {
                if (m_invincible.ContainsKey(snake.get<SnakeId>().id))
                {
                    continue;
                }

                var head = snake.get<Position>().position;
                foreach (var (other, pieces) in bodies)
                {
                    float reach = (snake.get<Size>().size.X + other.get<Size>().size.X) / 2;
                    if (other != snake && pieces.Any(piece => Vector2.Distance(head, piece.position) <= reach))
                    {
                        deaths.Add((snake, other));
                        break;
                    }
                }
            }

            // Credit every kill before removing anyone, as two snakes can kill each other
            foreach (var (_, killer) in deaths)
            {
                killer.get<KillCount>().killCount += 1;
                MessageQueueServer.instance.broadcastMessage(new Shared.Messages.UpdateEntity(killer));
            }

            foreach (var (snake, _) in deaths)
            {
                snakeDeath(snake);
            }
        }

        private void removeSnakesAtBorders(TimeSpan elapsedTime)
        {
            foreach (var snake in snakes.ToList())
            {
                var head = snake.get<Position>().position;
                float radius = snake.get<Size>().size.X / 2;
                if (head.X <= radius || head.X >= Arena.Size - radius || head.Y <= radius || head.Y >= Arena.Size - radius)
                {
                    snakeDeath(snake);
                }
            }
        }

        /// <summary>
        /// Removes the snake, leaving food where its body was.
        /// </summary>
        private void snakeDeath(Entity snake)
        {
            var places = SnakeMotion.pieces(snake).Select(piece => piece.position).Append(snake.get<Position>().position);
            foreach (var position in places)
            {
                int x = random.Next((int)position.X-30, (int)position.X+30);
                int y = random.Next((int)position.Y-30, (int)position.Y+30);
                x = Math.Clamp(x, 30, Arena.Size - 30);
                y = Math.Clamp(y, 30, Arena.Size - 30);
                int size = random.Next(minFoodSize, maxFoodSize);
                addFood(new Vector2(x, y), size);
            }

            removeEntity(snake.id);
            MessageQueueServer.instance.broadcastMessage(new Shared.Messages.RemoveEntity(snake.id));
        }

        private void checkSnakeCollisionwithFood(TimeSpan elapsedTime)
        {
            foreach (Entity entity in snakes.ToList())
            {
                var snakePos = entity.get<Shared.Components.Position>().position;
                float snakeRadius = entity.get<Shared.Components.Size>().size.X / 2;

                List<Entity> eatenFoods = new List<Entity>();

                foreach (var food in m_foodList)
                {
                    var foodPos = food.get<Shared.Components.Position>().position;
                    float foodRadius = food.get<Shared.Components.Size>().size.X / 2;

                    float dx = snakePos.X - foodPos.X;
                    float dy = snakePos.Y - foodPos.Y;
                    float distance = (float)Math.Sqrt(dx * dx + dy * dy);

                    if (distance <= snakeRadius + foodRadius)
                    {
                        eatenFoods.Add(food);
                    }
                }
                foreach (var food in eatenFoods)
                {
                    // remove that food entity
                    m_foodList.Remove(food);
                    removeEntity(food.id);
                    Message message = new Shared.Messages.RemoveEntity(food.id);
                    MessageQueueServer.instance.broadcastMessage(message);

                    // The snake's length follows from its score
                    entity.get<Score>().score += 1;
                    MessageQueueServer.instance.broadcastMessage(new Shared.Messages.UpdateEntity(entity));
                }
            }
        }

        internal void addFood(Vector2 position, int size)
        {
            Entity food = Shared.Entities.Food.create(m_nextFoodId++, "Textures/egg", position, size);
            m_foodList.Add(food);
            addEntity(food);
            MessageQueueServer.instance.broadcastMessage(new Shared.Messages.NewEntity(food));
        }

        private void updateFood()
        {
            if (m_foodList.Count < maxFoodThreshold)
            {
                int foodNeeded = maxFoodThreshold - m_foodList.Count;
                for (int i = 0; i < foodNeeded; i++)
                {
                    int x = random.Next(100, Arena.Size - 99);
                    int y = random.Next(100, Arena.Size - 99);
                    int size = random.Next(minFoodSize, maxFoodSize);
                    addFood(new Vector2(x, y), size);
                }
            }
        }

        /// <summary>
        /// Setup notifications for when new clients connect.
        /// </summary>
        public bool initialize()
        {
            m_systemNetwork.registerHandler(Shared.Messages.Type.Join, handleJoin);
            m_systemNetwork.registerDisconnectHandler(handleDisconnect);

            for (int i = 0; i < maxFoodThreshold; i++)
            {
                int x = random.Next(100, Arena.Size - 99);
                int y = random.Next(100, Arena.Size - 99);
                int size = random.Next(minFoodSize, maxFoodSize);
                addFood(new Vector2(x, y), size);
            }

            MessageQueueServer.instance.registerConnectHandler(handleConnect);

            return true;
        }

        /// <summary>
        /// Give everything a chance to gracefully shutdown.
        /// </summary>
        public void shutdown()
        {

        }

        /// <summary>
        /// Upon connection of a new client, create a player entity and
        /// send that info back to the client, along with adding it to
        /// the server simulation.
        /// </summary>
        private void handleConnect(int clientId)
        {
            // This runs on the listener thread, so the game state is left alone until the client joins
            MessageQueueServer.instance.sendMessage(clientId, new Shared.Messages.ConnectAck());
        }

        /// <summary>
        /// When a client disconnects, need to tell all the other clients
        /// of the disconnect.
        /// </summary>
        /// <param name="clientId"></param>
        private void handleDisconnect(int clientId)
        {
            m_clients.Remove(clientId);

            // Clients that never joined don't have a snake
            if (m_clientToEntityId.Remove(clientId, out uint entityId))
            {
                MessageQueueServer.instance.broadcastMessage(new Shared.Messages.RemoveEntity(entityId));
                removeEntity(entityId);
            }
        }

        /// <summary>
        /// As entities are added to the game model, they are run by the systems
        /// to see if they are interested in knowing about them during their
        /// updates.
        /// </summary>
        internal void addEntity(Entity entity)
        {
            if (entity == null)
            {
                return;
            }

            m_entities[entity.id] = entity;
            m_systemNetwork.add(entity);
            m_systemMovement.add(entity);
        }

        /// <summary>
        /// All entity lists for the systems must be given a chance to remove
        /// the entity.
        /// </summary>
        private void removeEntity(uint id)
        {
            if (m_entities.ContainsKey(id))
            {
                m_entities.Remove(id);
                m_systemNetwork.remove(id);
                m_systemMovement.remove(id);
            }
        }

        /// <summary>
        /// For the indicated client, sends messages for all other entities
        /// currently in the game simulation.
        /// </summary>
        private void reportAllEntities(int clientId)
        {
            foreach (var item in m_entities)
            {
                MessageQueueServer.instance.sendMessage(clientId, new Shared.Messages.NewEntity(item.Value));
            }
        }

        /// <summary>
        /// Handler for the Join message.  It gets a player entity created,
        /// added to the server game model, and notifies the requesting client
        /// of the player.
        /// </summary>
        /// 
        private void handleJoin(int clientId, TimeSpan elapsedTime, Shared.Messages.Message message)
        {
            Shared.Messages.Join messageJoin = (Shared.Messages.Join) message;

            // One living snake per client
            if (m_clientToEntityId.TryGetValue(clientId, out uint currentId) && m_entities.ContainsKey(currentId))
            {
                return;
            }
            var (position, orientation) = findSpawn();
            Entity player = Snake.create(++m_nextSnakeId, "Textures/head", cleanName(messageJoin.name), position, orientation, snakeSize, snakeMoveRate);
            m_invincible[m_nextSnakeId] = 0;

            // Everyone already here is new to a client joining for the first time
            if (m_clients.Add(clientId))
            {
                reportAllEntities(clientId);
            }
            MessageQueueServer.instance.sendMessage(clientId, new NewEntity(player));

            // Other clients can't control it, and see it as an enemy
            player.remove<Appearance>();
            player.add(new Appearance("Textures/head_enemy"));
            player.remove<Shared.Components.Input>();
            Message messageNewPlayer = new NewEntity(player);
            foreach (int otherId in m_clients)
            {
                if (otherId != clientId)
                {
                    MessageQueueServer.instance.sendMessage(otherId, messageNewPlayer);
                }
            }

            addEntity(player);
            m_clientToEntityId[clientId] = player.id;
        }

        /// <summary>
        /// Picks a place well away from walls and other snakes, facing the
        /// further side wall.
        /// </summary>
        internal (Vector2 position, float orientation) findSpawn()
        {
            var occupied = snakes
                .SelectMany(snake => SnakeMotion.pieces(snake).Select(piece => piece.position).Append(snake.get<Position>().position))
                .ToList();

            Vector2 best = Vector2.Zero;
            float bestDistance = -1;
            for (int i = 0; i < spawnAttempts; i++)
            {
                var candidate = new Vector2(random.Next(spawnMargin, Arena.Size - spawnMargin), random.Next(spawnMargin, Arena.Size - spawnMargin));
                float distance = occupied.Select(place => Vector2.Distance(place, candidate)).DefaultIfEmpty(float.MaxValue).Min();
                if (distance > bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            return (best, best.X < Arena.Size / 2 ? 0 : MathF.PI);
        }

        /// <summary>
        /// Clients crash when drawing characters their font doesn't have, so
        /// only let printable ASCII through.
        /// </summary>
        private static string cleanName(string name)
        {
            string clean = new string(name.Where(c => c >= ' ' && c <= '~').Take(maxNameLength).ToArray()).Trim();
            return clean.Length > 0 ? clean : "Player";
        }

        private int? entityToClientId(uint entityId)
        {
            foreach (var id in m_clientToEntityId)
            {
                if (entityId == id.Value)
                {
                    return id.Key;
                }
            }
            return null;
        }
    }
}