using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using CS5410.Random;


namespace CS5410.Particles
{
    public class ParticleSystem
    {
        private Dictionary<long, Particle> m_particles = new Dictionary<long, Particle>();
        public Dictionary<long, Particle>.ValueCollection particles { get { return m_particles.Values; } }
        private RandomMisc m_random = new RandomMisc();
        private int m_sizeMean; // pixels
        private int m_sizeStdDev;   // pixels
        private float m_speedMean;  // pixels per millisecond
        private float m_speedStDev; // pixels per millisecond
        private float m_lifetimeMean; // milliseconds
        private float m_lifetimeStdDev; // milliseconds

        public ParticleSystem(int sizeMean, int sizeStdDev, float speedMean, float speedStdDev, int lifetimeMean, int lifetimeStdDev)
        {
            m_sizeMean = sizeMean;
            m_sizeStdDev = sizeStdDev;
            m_speedMean = speedMean;
            m_speedStDev = speedStdDev;
            m_lifetimeMean = lifetimeMean;
            m_lifetimeStdDev = lifetimeStdDev;
        }

        public void Emit(Vector2 position, int numberOfParticles, Color color)
        {
            for (int i = 0; i < numberOfParticles; i++)
            {
                Particle newParticle = createEmittedParticle(position, color);
                m_particles.Add(newParticle.name, newParticle);
            }
        }

        private Particle createEmittedParticle(Vector2 position, Color color)
        {
            float size = Math.Max(1, (float)m_random.nextGaussian(m_sizeMean, m_sizeStdDev));
            var p = new Particle(
                position,
                m_random.nextCircleVector(),
                (float)m_random.nextGaussian(m_speedMean, m_speedStDev),
                new Vector2(size, size),
                new TimeSpan(0, 0, 0, 0, (int)(m_random.nextGaussian(m_lifetimeMean, m_lifetimeStdDev))),
                color
            );
            return p;
        }

        public void update(TimeSpan elapsedTime)
        {
            List<long> removeMe = new List<long>();
            foreach (Particle p in m_particles.Values)
            {
                // Assuming Particle.update now takes TimeSpan instead of GameTime
                if (!p.update(elapsedTime))
                {
                    removeMe.Add(p.name);
                }
            }

            // Remove dead particles
            foreach (long key in removeMe)
            {
                m_particles.Remove(key);
            }
        }

    }
}
