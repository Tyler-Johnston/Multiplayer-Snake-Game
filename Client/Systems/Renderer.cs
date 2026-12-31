using Client.Rendering;
using CS5410.Particles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Shared.Components;
using Shared.Entities;
using Shared.Systems;
using System;
using System.Linq;

namespace Client.Systems
{
    public class Renderer : Shared.Systems.System
    {
        private readonly ParticleSystem m_eatParticles = new ParticleSystem(6, 2, 0.1f, 0.05f, 450, 100);
        private readonly ParticleSystem m_deathParticles = new ParticleSystem(11, 4, 0.12f, 0.06f, 800, 200);
        private Shapes m_shapes;
        private PixelCanvas m_canvas;
        private ArenaPainter m_arena;
        private SnakePainter m_snakes;
        private Hud m_hud;

        private Vector2 m_camera;
        private double m_seconds = 0;
        private uint? m_playerId = null;
        // Kept to show once the player's snake is gone
        private int m_score;
        private int m_kills;
        private int m_bestRank;

        public Renderer() : base(typeof(Position), typeof(Size))
        {
        }

        public void initialize(ContentManager content, GraphicsDevice device)
        {
            m_shapes = new Shapes(device);
            m_arena = new ArenaPainter(device, m_shapes);
            m_canvas = new PixelCanvas(device);
            m_snakes = new SnakePainter(m_canvas, m_shapes);
            m_hud = new Hud(new Ui(content, device));
        }

        /// <summary>
        /// Follow a new snake, forgetting the results of the last one.
        /// </summary>
        public void setPlayer(uint id)
        {
            m_playerId = id;
            m_score = 0;
            m_kills = 0;
            m_bestRank = int.MaxValue;
        }

        public override void update(TimeSpan elapsedTime) { }

        public void update(TimeSpan elapsedTime, SpriteBatch spriteBatch)
        {
            m_seconds += elapsedTime.TotalSeconds;
            m_eatParticles.update(elapsedTime);
            m_deathParticles.update(elapsedTime);

            var ranked = m_entities.Values
                .Where(entity => entity.contains<Trail>())
                .OrderByDescending(snake => snake.get<Score>().score)
                .ToList();
            Entity player = ranked.Find(snake => snake.id == m_playerId);
            if (player != null)
            {
                m_camera = Camera.follow(player.get<Position>().position);
                m_score = player.get<Score>().score;
                m_kills = player.get<KillCount>().killCount;
                m_bestRank = Math.Min(m_bestRank, ranked.IndexOf(player) + 1);
            }

            var view = new Rectangle((int)m_camera.X, (int)m_camera.Y, Camera.Width, Camera.Height);
            var orbs = m_entities.Values.Where(entity => entity.contains<Shared.Components.Food>()).ToList();

            m_canvas.begin(spriteBatch, m_camera);
            foreach (var orb in orbs)
            {
                drawOrb(orb);
            }
            // The player goes last, on top of everyone else
            foreach (var snake in ranked.OrderBy(snake => snake == player))
            {
                m_snakes.draw(snake, view, m_seconds);
            }
            drawParticles(m_eatParticles);
            drawParticles(m_deathParticles);
            m_canvas.end();

            m_arena.drawFloor(spriteBatch, m_camera);

            // Everything in here is drawn at its position in the world
            spriteBatch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Matrix.CreateTranslation(-m_camera.X, -m_camera.Y, 0));
            m_arena.drawWalls(spriteBatch);
            foreach (var orb in orbs)
            {
                drawOrbGlow(spriteBatch, orb);
            }
            if (player != null)
            {
                m_snakes.drawGlow(spriteBatch, player, view);
            }
            spriteBatch.End();

            m_canvas.present(spriteBatch, m_camera);

            Ui.begin(spriteBatch);
            foreach (var snake in ranked)
            {
                m_hud.drawName(spriteBatch, snake.get<Name>().name, snake.get<Position>().position - m_camera - new Vector2(0, 60));
            }
            m_hud.drawLeaderboard(spriteBatch, ranked, m_playerId);
            if (player != null)
            {
                m_hud.drawScore(spriteBatch, m_score, m_kills);
            }
            else if (m_playerId.HasValue)
            {
                m_hud.drawResults(spriteBatch, m_score, m_kills, m_bestRank);
            }
            spriteBatch.End();
        }

        public void triggerOnEatParticles(Entity food)
        {
            m_eatParticles.Emit(food.get<Position>().position, 10, Palette.orb(food.id));
        }

        /// <summary>
        /// The whole body bursts, not just the head.
        /// </summary>
        public void triggerOnDeathParticles(Entity snake)
        {
            Color color = Palette.snake(snake.get<SnakeId>().id);
            m_deathParticles.Emit(snake.get<Position>().position, 20, color);
            foreach (var (position, _) in SnakeMotion.pieces(snake))
            {
                m_deathParticles.Emit(position, 6, color);
            }
        }

        private void drawOrb(Entity orb)
        {
            Color color = Palette.orb(orb.id);
            var center = PixelCanvas.toPixel(orb.get<Position>().position);
            int diameter = (int)orb.get<Size>().size.X / PixelCanvas.Scale * 3 / 4 | 1;
            m_canvas.outline(center, diameter, Color.Lerp(color, Color.Black, 0.65f));
            m_canvas.disc(center, diameter, Color.Lerp(color, Color.Black, 0.25f));
            m_canvas.lit(center, diameter, color);
            m_canvas.disc(center - new Point(diameter / 5), Math.Max(1, diameter / 4), Color.White);
        }

        private void drawOrbGlow(SpriteBatch spriteBatch, Entity orb)
        {
            // Each orb pulses at its own moment
            float pulse = 1 + 0.15f * MathF.Sin((float)(m_seconds * 3 % Math.Tau) + orb.id);
            m_shapes.glow(spriteBatch, orb.get<Position>().position, orb.get<Size>().size.X * 1.1f * pulse, Palette.orb(orb.id) * 0.35f);
        }

        private void drawParticles(ParticleSystem system)
        {
            foreach (var particle in system.particles)
            {
                int diameter = (int)MathF.Ceiling(particle.size.X * particle.remaining / PixelCanvas.Scale);
                m_canvas.disc(PixelCanvas.toPixel(particle.center), Math.Max(1, diameter), particle.color);
            }
        }
    }
}
