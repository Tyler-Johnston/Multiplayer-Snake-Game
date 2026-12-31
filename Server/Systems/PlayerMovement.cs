using Shared.Components;
using Shared.Entities;
using Shared.Systems;

namespace Server.Systems
{
    /// <summary>
    /// Moves snakes by the amounts their clients report, so both sides agree on
    /// where each turn happened. A client can't move further than real time
    /// allows, and its snake keeps going if it stops reporting.
    /// </summary>
    public class PlayerMovement : Shared.Systems.System
    {
        // How far ahead of real time a client may get, to allow for uneven frames
        private const float MaxAheadMs = 100;
        // How far behind it may get before the server moves the snake itself
        private const float MaxBehindMs = 250;

        private readonly Dictionary<uint, float> m_owedMs = new Dictionary<uint, float>();

        public PlayerMovement() : base(typeof(Movement), typeof(Position), typeof(Trail))
        {
        }

        public override bool add(Entity entity)
        {
            bool interested = base.add(entity);
            if (interested)
            {
                m_owedMs[entity.id] = 0;
            }
            return interested;
        }

        public override void remove(uint id)
        {
            base.remove(id);
            m_owedMs.Remove(id);
        }

        public void move(Entity snake, float milliseconds)
        {
            // Written so that NaN is rejected too
            if (!(milliseconds > 0))
            {
                return;
            }
            float allowed = MathF.Min(milliseconds, m_owedMs[snake.id] + MaxAheadMs);
            m_owedMs[snake.id] -= allowed;
            SnakeMotion.advance(snake, allowed);
            SnakeMotion.recordTrail(snake);
        }

        public override void update(TimeSpan elapsedTime)
        {
            foreach (var snake in m_entities.Values)
            {
                m_owedMs[snake.id] += (float)elapsedTime.TotalMilliseconds;
                move(snake, m_owedMs[snake.id] - MaxBehindMs);
            }
        }
    }
}
