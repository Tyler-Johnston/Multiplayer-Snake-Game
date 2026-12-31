using Microsoft.Xna.Framework;
using Shared.Entities;
using Shared.Messages;

namespace Server.Systems
{
    public class Network : Shared.Systems.System
    {
        public int lastFullUpdate = 0;
        public delegate void Handler(int clientId, TimeSpan elapsedTime, Shared.Messages.Message message);
        public delegate void DisconnectHandler(int clientId);
        public delegate void InputHandler(Entity entity, Shared.Components.Input.Type type, TimeSpan elapsedTime);

        private Dictionary<Shared.Messages.Type, Handler> m_commandMap = new Dictionary<Shared.Messages.Type, Handler>();
        private DisconnectHandler m_disconnectHandler;

        private HashSet<uint> m_reportThese = new HashSet<uint>();
        private readonly Func<int, uint, bool> m_ownsEntity;

        /// <summary>
        /// Primary activity in the constructor is to setup the command map
        /// that maps from message types to their handlers.
        /// </summary>
        /// <param name="ownsEntity">Whether a client controls the given entity</param>
        public Network(Func<int, uint, bool> ownsEntity) :
            base(
                typeof(Shared.Components.Movement),
                typeof(Shared.Components.Position)
            )
        {
            m_ownsEntity = ownsEntity;

            // Register our own disconnect handler
            registerHandler(Shared.Messages.Type.Disconnect, (int clientId, TimeSpan elapsedTime, Shared.Messages.Message message) =>
            {
                if (m_disconnectHandler != null)
                {
                    m_disconnectHandler(clientId);
                }
            });

            // Register our own input handler
            registerHandler(Shared.Messages.Type.Input, (int clientId, TimeSpan elapsedTime, Shared.Messages.Message message) =>
            {
                handleInput(clientId, (Shared.Messages.Input)message);
            });
        }

        // Have to implement this because it is abstract in the base class
        public override void update(TimeSpan elapsedTime) { }

        /// <summary>
        /// Have our own version of update, because we need a list of messages to work with, and
        /// messages aren't entities.
        /// </summary>
        public void update(TimeSpan elapsedTime, Queue<Tuple<int, Message>> messages)
        {
            lastFullUpdate += elapsedTime.Milliseconds;
            // Updates 10 times a second
            if (lastFullUpdate >= 100) // Change this interval for less/more updates
            {
                updateAll(elapsedTime);
                lastFullUpdate = 0;
            }
            if (messages != null)
            {
                while (messages.Count > 0)
                {
                    var message = messages.Dequeue();
                    if (m_commandMap.ContainsKey(message.Item2.type))
                    {
                        m_commandMap[message.Item2.type](message.Item1, elapsedTime, message.Item2);
                    }
                }
            }

            // Send updated game state updates back out to connected clients
            updateClients(elapsedTime);
        }

        public void registerDisconnectHandler(DisconnectHandler handler)
        {
            m_disconnectHandler = handler;
        }

        public void registerHandler(Shared.Messages.Type type, Handler handler)
        {
            m_commandMap[type] = handler;
        }

        /// <summary>
        /// Handler for the Input message.  This simply passes the responsibility
        /// to the registered input handler.
        /// </summary>
        /// <param name="message"></param>
        private void handleInput(int clientId, Shared.Messages.Input message)
        {
            // Input can arrive after the snake has died, and clients may only steer their own
            if (!m_ownsEntity(clientId, message.entityId) || !m_entities.TryGetValue(message.entityId, out var entity))
            {
                return;
            }
            Entity? turnPoint = null;
            foreach (var input in message.inputs)
            {
                switch (input)
                {
                    case Shared.Components.Input.Type.TurnLeft:
                        turnPoint = Shared.Entities.Utility.turnLeft(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnRight:
                        turnPoint = Shared.Entities.Utility.turnRight(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnUp:
                        turnPoint = Shared.Entities.Utility.turnUp(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnDown:
                        turnPoint = Shared.Entities.Utility.turnDown(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnUpRight:
                        turnPoint = Shared.Entities.Utility.turnUpRight(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnDownRight:
                        turnPoint = Shared.Entities.Utility.turnDownRight(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnUpLeft:
                        turnPoint = Shared.Entities.Utility.turnUpLeft(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                    case Shared.Components.Input.Type.TurnDownLeft:
                        turnPoint = Shared.Entities.Utility.turnDownLeft(entity);
                        m_reportThese.Add(message.entityId);
                        break;
                }

                if (turnPoint != null)
                {
                    var id = turnPoint.get<Shared.Components.SnakeId>().id;
                    foreach (Entity e in m_entities.Values)
                    {
                        if (e.contains<Shared.Components.SnakeId>())
                        {
                            if (e.get<Shared.Components.SnakeId>().id == id)
                            {
                                if (e.contains<Shared.Components.TurnPointQueue>())
                                {
                                    e.get<Shared.Components.TurnPointQueue>().queue.Enqueue(turnPoint);
                                }
                            }
                        }
                    }
                }

                if (turnPoint != null)
                {
                    MessageQueueServer.instance.broadcastMessage(new NewEntity(turnPoint));
                }
            }
        }

        private void updateAll(TimeSpan elapsedTime)
        {
            foreach (var entity in m_entities.Values)
            {
                var message = new Shared.Messages.UpdateEntity(entity, elapsedTime);
                MessageQueueServer.instance.broadcastMessage(message);
            }
        }

        /// <summary>
        /// For the entities that have updates, send those updates to all
        /// connected clients.
        /// </summary>
        private void updateClients(TimeSpan elapsedTime)
        {
            foreach (var entityId in m_reportThese)
            {
                // The player may have disconnected right after their input
                if (!m_entities.TryGetValue(entityId, out var entity))
                {
                    continue;
                }
                var message = new Shared.Messages.UpdateEntity(entity, elapsedTime);
                MessageQueueServer.instance.broadcastMessage(message);
            }

            m_reportThese.Clear();
        }
    }
}
