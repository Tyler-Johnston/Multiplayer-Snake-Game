using Shared.Entities;
using Shared.Messages;
using Shared.Systems;

namespace Server.Systems
{
    public class Network : Shared.Systems.System
    {
        private const float UpdateIntervalMs = 50;
        private float m_sinceUpdateMs = 0;
        public delegate void Handler(int clientId, TimeSpan elapsedTime, Shared.Messages.Message message);
        public delegate void DisconnectHandler(int clientId);

        private Dictionary<Shared.Messages.Type, Handler> m_commandMap = new Dictionary<Shared.Messages.Type, Handler>();
        private DisconnectHandler? m_disconnectHandler;

        private readonly Func<uint, int?> m_ownerOf;
        private readonly PlayerMovement m_movement;
        // The last input applied to each snake
        private readonly Dictionary<uint, uint> m_lastInputId = new Dictionary<uint, uint>();

        /// <summary>
        /// Primary activity in the constructor is to setup the command map
        /// that maps from message types to their handlers.
        /// </summary>
        /// <param name="ownerOf">Finds the client that controls an entity</param>
        public Network(Func<uint, int?> ownerOf, PlayerMovement movement) :
            base(
                typeof(Shared.Components.Movement),
                typeof(Shared.Components.Position)
            )
        {
            m_ownerOf = ownerOf;
            m_movement = movement;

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

            m_sinceUpdateMs += (float)elapsedTime.TotalMilliseconds;
            if (m_sinceUpdateMs >= UpdateIntervalMs)
            {
                m_sinceUpdateMs = 0;
                updateClients();
            }
        }

        public override void remove(uint id)
        {
            base.remove(id);
            m_lastInputId.Remove(id);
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
        /// Turns and moves a snake the way its client did.
        /// </summary>
        private void handleInput(int clientId, Shared.Messages.Input message)
        {
            // Input can arrive after the snake has died, and clients may only steer their own
            if (m_ownerOf(message.entityId) != clientId || !m_entities.TryGetValue(message.entityId, out var snake))
            {
                return;
            }

            bool turned = false;
            foreach (var input in message.inputs)
            {
                turned |= SnakeMotion.turn(snake, input);
            }
            if (turned)
            {
                // Other clients need the exact corner to draw the same path
                MessageQueueServer.instance.broadcastMessage(new UpdateEntity(snake), clientId);
            }

            m_movement.move(snake, message.elapsedMs);
            if (message.messageId.HasValue)
            {
                m_lastInputId[snake.id] = message.messageId.Value;
            }
        }

        /// <summary>
        /// Tell everyone where each snake is.
        /// </summary>
        private void updateClients()
        {
            foreach (var snake in m_entities.Values)
            {
                int? owner = m_ownerOf(snake.id);
                MessageQueueServer.instance.broadcastMessage(new UpdateEntity(snake), owner);

                // The owner also needs to know which of its inputs this includes
                if (owner.HasValue && m_lastInputId.TryGetValue(snake.id, out uint inputId))
                {
                    MessageQueueServer.instance.sendMessage(owner.Value, new UpdateEntity(snake) { messageId = inputId });
                }
            }
        }
    }
}
