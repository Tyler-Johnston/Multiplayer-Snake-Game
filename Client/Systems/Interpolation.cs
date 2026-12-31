using Client.Components;
using Microsoft.Xna.Framework;
using Shared.Components;
using Shared.Entities;
using Shared.Systems;
using System;

namespace Client.Systems
{
    /// <summary>
    /// Moves other players' snakes through the places the server reports, at
    /// their normal speed. They are shown slightly late so that there is
    /// usually somewhere to go next.
    /// </summary>
    public class Interpolation : Shared.Systems.System
    {
        private const float DelayMs = 100;
        private const float MaxDelayMs = 300;

        public Interpolation() :
            base(typeof(Position), typeof(Movement), typeof(Trail))
        {
        }

        /// <summary>
        /// The player's own snake is the one with an Input component, and is
        /// moved by Prediction instead.
        /// </summary>
        public override bool add(Entity entity)
        {
            if (entity.contains<Input>() || !base.add(entity))
            {
                return false;
            }
            entity.add(new Goal());
            return true;
        }

        public override void update(TimeSpan elapsedTime)
        {
            foreach (var entity in m_entities.Values)
            {
                follow(entity, (float)elapsedTime.TotalMilliseconds);
            }
        }

        private static void follow(Entity entity, float milliseconds)
        {
            var goal = entity.get<Goal>();
            var position = entity.get<Position>();
            float moveRate = entity.get<Movement>().moveRate;

            float remaining = 0;
            Vector2 from = position.position;
            foreach (var waypoint in goal.waypoints)
            {
                remaining += Vector2.Distance(from, waypoint.position);
                from = waypoint.position;
            }

            if (goal.waiting && remaining < moveRate * DelayMs)
            {
                return;
            }
            goal.waiting = false;

            float distance = moveRate * milliseconds;
            // Catch up if too far behind, such as after a network hiccup
            distance = Math.Max(distance, remaining - moveRate * MaxDelayMs);

            while (goal.waypoints.Count > 0)
            {
                var next = goal.waypoints.Peek();
                Vector2 toNext = next.position - position.position;
                float length = toNext.Length();
                if (length > distance)
                {
                    position.position += toNext * (distance / length);
                    SnakeMotion.recordTrail(entity);
                    return;
                }
                distance -= length;
                position.position = next.position;
                position.orientation = next.orientation;
                SnakeMotion.recordTrail(entity);
                goal.waypoints.Dequeue();
            }
            goal.waiting = true;
        }
    }
}
