using Microsoft.Xna.Framework;
using System;

namespace CS5410.Particles
{
    public class Particle
    {
        public Particle(Vector2 center, Vector2 direction, float speed, Vector2 size, TimeSpan lifetime, Color color)
        {
            this.name = m_nextName++;
            this.center = center;
            this.direction = direction;
            this.speed = speed;
            this.size = size;
            this.lifetime = lifetime;
            this.color = color;
        }

        // Update method now takes a TimeSpan for elapsedTime
        public bool update(TimeSpan elapsedTime)
        {
            // Update how long it has been alive
            alive += elapsedTime;

            // Update its center
            center.X += (float)(elapsedTime.TotalMilliseconds * speed * direction.X);
            center.Y += (float)(elapsedTime.TotalMilliseconds * speed * direction.Y);

            // Return true if this particle is still alive
            return alive < lifetime;
        }

        public long name;
        public Vector2 size;
        public Vector2 center;
        public Color color;
        // From 1 when it appears to 0 when it is gone
        public float remaining => MathHelper.Clamp(1 - (float)(alive / lifetime), 0, 1);
        private Vector2 direction;
        private float speed;
        private TimeSpan lifetime;
        private TimeSpan alive = TimeSpan.Zero;
        private static long m_nextName = 0;
    }
}
