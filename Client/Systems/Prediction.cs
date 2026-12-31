using Microsoft.Xna.Framework;
using Shared.Components;
using Shared.Entities;
using Shared.Systems;
using System;
using System.Collections.Generic;

namespace Client.Systems
{
    /// <summary>
    /// Moves the player's own snake right away instead of waiting for the
    /// server, then corrects it if the server ends up disagreeing.
    /// </summary>
    public class Prediction
    {
        private readonly Queue<(Shared.Messages.Input input, Vector2 position, float orientation)> m_unconfirmed = new();
        private uint m_nextMessageId = 0;

        /// <summary>
        /// Moves the snake by one frame. Returns the message that makes the
        /// server do the same.
        /// </summary>
        public Shared.Messages.Input step(Entity snake, List<Input.Type> inputs, TimeSpan elapsedTime)
        {
            var message = new Shared.Messages.Input(snake.id, inputs, (float)elapsedTime.TotalMilliseconds)
            {
                messageId = m_nextMessageId++
            };
            apply(snake, message);
            SnakeMotion.recordTrail(snake);
            return message;
        }

        /// <summary>
        /// Handles the server's position for the snake as of one of our messages.
        /// </summary>
        public void reconcile(Entity snake, uint messageId, Vector2 serverPosition, float serverOrientation)
        {
            while (m_unconfirmed.Count > 0 && m_unconfirmed.Peek().input.messageId < messageId)
            {
                m_unconfirmed.Dequeue();
            }
            if (m_unconfirmed.Count == 0 || m_unconfirmed.Peek().input.messageId != messageId)
            {
                return;
            }

            var predicted = m_unconfirmed.Dequeue();
            if (Vector2.Distance(predicted.position, serverPosition) < 0.5f && predicted.orientation == serverOrientation)
            {
                return;
            }

            // Start from the server's position and redo everything it hasn't seen yet
            var position = snake.get<Position>();
            position.position = serverPosition;
            position.orientation = serverOrientation;
            var redo = m_unconfirmed.ToArray();
            m_unconfirmed.Clear();
            foreach (var (input, _, _) in redo)
            {
                apply(snake, input);
            }
            SnakeMotion.recordTrail(snake);
        }

        /// <summary>
        /// Forget the previous snake.
        /// </summary>
        public void reset()
        {
            m_unconfirmed.Clear();
        }

        private void apply(Entity snake, Shared.Messages.Input message)
        {
            foreach (var input in message.inputs)
            {
                SnakeMotion.turn(snake, input);
            }
            SnakeMotion.advance(snake, message.elapsedMs);
            var position = snake.get<Position>();
            m_unconfirmed.Enqueue((message, position.position, position.orientation));
        }
    }
}
