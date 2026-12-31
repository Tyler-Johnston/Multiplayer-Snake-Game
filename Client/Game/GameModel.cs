using CS5410;
using CS5410.Controls;
using CS5410.HighScores;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Shared.Entities;
using System;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;
using Client.Audio;

namespace Client
{
    public class GameModel
    {
        public Dictionary<uint, Entity> m_entities = new Dictionary<uint, Entity>();
        private readonly Systems.Prediction m_prediction = new Systems.Prediction();
        private Systems.Network m_systemNetwork;
        private Systems.KeyboardInput m_systemKeyboardInput;
        private Systems.Interpolation m_systemInterpolation = new Systems.Interpolation();
        private Systems.Renderer m_systemRenderer = new Systems.Renderer();
        private readonly GameSounds m_sounds = new GameSounds();
        public string controlScheme = "None";
        private bool isControlSet = false;

        public GameModel()
        {
            m_systemNetwork = new Systems.Network(m_prediction);
            m_systemKeyboardInput = new Systems.KeyboardInput(m_prediction);
        }

        /// <summary>
        /// Whether the player has a living snake.
        /// </summary>
        public bool isPlayerAlive { get; private set; } = false;

        /// <summary>
        /// This is where everything performs its update.
        /// </summary>
        public void update(TimeSpan elapsedTime)
        {
            if (!isControlSet && controlScheme != "None")
            {
                m_systemKeyboardInput.controlScheme = controlScheme;
                isControlSet = true;
            }
            m_systemNetwork.update(elapsedTime, MessageQueueClient.instance.getMessages());
            m_systemKeyboardInput.update(elapsedTime);
            m_systemInterpolation.update(elapsedTime);
            m_sounds.update(elapsedTime, m_entities.Values.Where(entity => entity.contains<Shared.Components.Trail>()));
        }

        public void render(TimeSpan elapsedTime, SpriteBatch spriteBatch)
        {
            m_systemRenderer.update(elapsedTime, spriteBatch);
        }

        /// <summary>
        /// This is where all game model initialization occurs.  In the case
        /// of this "game', start by initializing the systems and then
        /// loading the art assets.
        /// </summary>
        public bool initialize(ContentManager contentManager, GraphicsDevice graphicsDevice)
        {
            m_systemRenderer.initialize(contentManager, graphicsDevice);
            
            m_systemNetwork.registerNewEntityHandler(handleNewEntity);
            m_systemNetwork.registerRemoveEntityHandler(handleRemoveEntity);

            return true;
        }

        public void join(string name)
        {
            m_systemNetwork.join(name);
        }

        public void shutdown()
        {

        }

        public void signalKeyPressed(Keys key)
        {
            m_systemKeyboardInput.keyPressed(key);
        }

        public void signalKeyReleased(Keys key)
        {
            m_systemKeyboardInput.keyReleased(key);
        }

        /// <summary>
        /// Based upon an Entity received from the server, create the
        /// entity at the client.
        /// </summary>
        private Entity createEntity(Shared.Messages.NewEntity message)
        {
            Entity entity = new Entity(message.id);

            if (message.hasSnakeId)
            {
                entity.add(new Shared.Components.SnakeId(message.snakeId));
            }

            if (message.hasScore)
            {
                entity.add(new Shared.Components.Score(message.score));
            }

            if (message.hasKillCount)
            {
                entity.add(new Shared.Components.KillCount(message.killCount));
            }

            if (message.hasFood)
            {
                entity.add(new Shared.Components.Food());
            }

            if (message.hasCollision)
            {
                entity.add(new Shared.Components.Collision());
            }

            if (message.hasName)
            {
                entity.add(new Shared.Components.Name(message.name));
            }

            if (message.hasTrail)
            {
                entity.add(new Shared.Components.Trail(message.trail));
            }

            if (message.hasPosition)
            {
                entity.add(new Shared.Components.Position(message.position, message.orientation));
            }

            if (message.hasSize)
            {
                entity.add(new Shared.Components.Size(message.size));
            }

            if (message.hasMovement)
            {
                entity.add(new Shared.Components.Movement(message.moveRate));
            }

            if (message.hasInput)
            {
                entity.add(new Shared.Components.Input(message.inputs));
            }

            return entity;
        }
        
        private void RecordHighScore(Entity entity)
        {
            if (entity.contains<Shared.Components.Score>() && entity.contains<Shared.Components.Name>())
            {
                var score = m_systemNetwork.GetScore(entity.id);
                string name = entity.get<Shared.Components.Name>().name;
                HighScore newHighScore = new HighScore()
                {
                    Score = (uint)score,
                    PlayerName = name,
                    TimeStamp = DateTime.Now
                };
                HighScoreManager.AddHighScore(newHighScore);
            }
        }

        /// <summary>
        /// As entities are added to the game model, they are run by the systems
        /// to see if they are interested in knowing about them during their
        /// updates.
        /// </summary>
        private void addEntity(Entity entity)
        {
            if (entity == null)
            {
                return;
            }

            m_entities[entity.id] = entity;
            m_systemKeyboardInput.add(entity);
            m_systemRenderer.add(entity);
            m_systemNetwork.add(entity);
            m_systemInterpolation.add(entity);
        }

        /// <summary>
        /// All entity lists for the systems must be given a chance to remove
        /// the entity.
        /// </summary>
        private void removeEntity(uint id)
        {

            if (m_entities.ContainsKey(id))
            {
                if (m_entities[id].contains<Shared.Components.Food>())
                {
                    m_systemRenderer.triggerOnEatParticles(m_entities[id]);
                }
                if (m_entities[id].contains<Shared.Components.SnakeId>())
                {
                    m_sounds.snakeDied(m_entities[id]);
                    m_systemRenderer.triggerOnDeathParticles(m_entities[id]);
                    RecordHighScore(m_entities[id]);
                    if (m_entities[id].contains<Shared.Components.Input>())
                    {
                        isPlayerAlive = false;
                    }
                }

                m_entities.Remove(id);
                m_systemKeyboardInput.remove(id);
                m_systemNetwork.remove(id);
                m_systemRenderer.remove(id);
                m_systemInterpolation.remove(id);
            }
        }

        private void handleNewEntity(Shared.Messages.NewEntity message)
        {
            Entity entity = createEntity(message);
            addEntity(entity);
            // Only the player's own snake can be controlled
            if (entity.contains<Shared.Components.Input>())
            {
                isPlayerAlive = true;
                m_prediction.reset();
                m_systemRenderer.setPlayer(entity.id);
                m_sounds.playerSpawned(entity);
            }
        }


        /// <summary>
        /// Handler for the RemoveEntity message.  It removes the entity from
        /// the client game model (that's us!).
        /// </summary>
        private void handleRemoveEntity(Shared.Messages.RemoveEntity message)
        {
            removeEntity(message.id);
        }

    }
}
