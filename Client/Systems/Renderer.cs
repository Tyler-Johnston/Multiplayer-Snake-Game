
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Shared.Entities;
using System;
using Microsoft.Xna.Framework.Content;
using Shared;
using Shared.Components;
using Shared.Systems;
using System.Linq;
using CS5410.Particles;


namespace Client.Systems
{
    public class Renderer : Shared.Systems.System
    {

        private SpriteFont m_font;
        private Texture2D m_background;
        private ContentManager m_contentManager;
        private int m_viewportOffsetX = 0;
        private int m_viewportOffsetY = 0;
        int VPW = 1300;
        int VPH = 750;

        private const int WorldHeight = Arena.Size;
        private const int WorldWidth = Arena.Size;
        private uint? m_playerId = null;
        private uint? playerScore = null;
        private uint? killCount = null;
        private uint? highestPosition = null;
        private float foodAnimateTime = 0f;
        private const float foodAnimateInterval = 1.5f;
        private ParticleSystem m_particleSystemFood;
        private ParticleSystemRenderer m_renderFood;
        private ParticleSystem m_particleSystemDeath;
        private ParticleSystemRenderer m_renderDeath;

        public ContentManager ContentManager
        {
            set 
            { 
                m_contentManager = value;
                InitializeContent();
            }
        }


        public Renderer() :
            base(
                typeof(Client.Components.Sprite),
                typeof(Shared.Components.Position),
                typeof(Shared.Components.Size)
                )
        {
        }

        private void InitializeContent()
        {
            if (m_contentManager != null)
            {
                m_background = m_contentManager.Load<Texture2D>("background");
                m_font = m_contentManager.Load<SpriteFont>("Fonts/menu");
                
                m_particleSystemFood = new ParticleSystem(
                    new Vector2(WorldWidth+300, WorldHeight+300), // Assuming starting position
                    10, // Max particles
                    5, // Initial particles
                    0.1f, // Birth rate
                    0.05f, // Death rate
                    500, // Max life of a particle
                    100); // Min life of a particle
                m_renderFood = new ParticleSystemRenderer("Textures/particle");
                m_renderFood.LoadContent(m_contentManager);

                m_particleSystemDeath = new ParticleSystem(
                    new Vector2(WorldWidth+300, WorldHeight+300), // Assuming starting position
                    18, // Max particles
                    5, // Initial particles
                    0.4f, // Birth rate
                    0.03f, // Death rate
                    500, // Max life of a particle
                    100); // Min life of a particle
                m_renderDeath = new ParticleSystemRenderer("Textures/fire");
                m_renderDeath.LoadContent(m_contentManager);
            }
        }

        public override void update(TimeSpan elapsedTime) { }

        /// <summary>
        /// Follow a new snake, forgetting the results of the last one.
        /// </summary>
        public void setPlayer(uint id)
        {
            m_playerId = id;
            playerScore = null;
            killCount = null;
            highestPosition = null;
        }


        public void update(TimeSpan elapsedTime, SpriteBatch spriteBatch)
        {
            m_particleSystemFood.update(elapsedTime);
            m_particleSystemDeath.update(elapsedTime);
            spriteBatch.Begin();
            updateViewport();

            spriteBatch.Draw(m_background, new Rectangle(-m_viewportOffsetX, -m_viewportOffsetY, WorldWidth, WorldHeight), Color.White);
            foreach (Entity entity in m_entities.Values)
            {
                RenderEntity(entity, spriteBatch);
                foodAnimateTime += (float)elapsedTime.TotalSeconds;
                if (foodAnimateTime >= foodAnimateInterval)
                {
                    animateFood(entity);
                    foodAnimateTime = 0f;
                }
            }

            if (m_playerId.HasValue && m_entities.ContainsKey(m_playerId.Value))
            {
                Entity player = m_entities[m_playerId.Value];
                if (player.contains<Score>() && player.contains<KillCount>())
                {
                    playerScore = (uint)player.get<Score>().score;
                    killCount = (uint)player.get<KillCount>().killCount;
                    UpdateHighestPosition(player);
                    Vector2 scorePosition = new Vector2(50, 50);
                    spriteBatch.DrawString(m_font, $"Score: {playerScore}", scorePosition, Color.White);
                }
            }
            else if (playerScore != null && killCount != null)
            {
                spriteBatch.DrawString(m_font, $"Final Score: {playerScore.Value}", new Vector2(550,250), Color.White);
                spriteBatch.DrawString(m_font, $"Kill Count: {killCount.Value}", new Vector2(550,315), Color.White);
                spriteBatch.DrawString(m_font, $"Highest Position: {highestPosition.Value}", new Vector2(550,380), Color.White);
                spriteBatch.DrawString(m_font, "Press Enter to play again", new Vector2(550,445), Color.White);
            }

            RenderScoreBoard(spriteBatch);
            spriteBatch.End();
        }

        public void triggerOnEatParticles(Vector2 position)
        {
            int entityX = (int)(position.X - m_viewportOffsetX);
            int entityY = (int)(position.Y - m_viewportOffsetY);
            Vector2 updatedPos = new Vector2(entityX, entityY);
            m_particleSystemFood.Emit(updatedPos, 10);
        }

        public void triggerOnDeathParticles(uint id)
        {
            var position = m_entities[id].get<Position>().position;
            int entityX = (int)(position.X - m_viewportOffsetX);
            int entityY = (int)(position.Y - m_viewportOffsetY);
            Vector2 updatedPos = new Vector2(entityX, entityY);
            m_particleSystemDeath.Emit(updatedPos, 20);
        }

        private void UpdateHighestPosition(Entity player)
        {
            var currentRank = m_entities.Values
                .Where(e => e.contains<Score>())
                .OrderByDescending(e => e.get<Score>().score)
                .ToList().FindIndex(e => e == player) + 1;

            if (!highestPosition.HasValue || currentRank < highestPosition.Value)
            {
                highestPosition = (uint?)currentRank;
            }
        }

        private void RenderScoreBoard(SpriteBatch spriteBatch)
        {
            var topEntities = m_entities.Values
                .Where(e => e.contains<Score>())
                .OrderByDescending(e => e.get<Score>().score)
                .Take(5);

            int rank = 1;
            Vector2 scorePosition = new Vector2(1000, 50);
            foreach (var entity in topEntities)
            {
                string scoreText = $"{rank++}) {entity.get<Name>()?.name ?? "Unknown"}: {entity.get<Score>().score}";
                spriteBatch.DrawString(m_font, scoreText, scorePosition, Color.White);
                scorePosition.Y += 60;
            }
        }

        public void updateViewport()
        {
            if (m_playerId != null && m_entities.ContainsKey(m_playerId.Value))
            {
                Entity entity = m_entities[m_playerId.Value];
                var position = entity.get<Shared.Components.Position>().position;
                m_viewportOffsetX = (int)Math.Min(Math.Max(position.X - VPW / 2, 0), WorldWidth - VPW);
                m_viewportOffsetY = (int)Math.Min(Math.Max(position.Y - VPH / 2, 0), WorldHeight - VPH);
            }
        }

        private void animateFood(Entity entity)
        {
            if (entity.contains<FoodSpriteType>())
            {
                var foodSpriteType = entity.get<FoodSpriteType>().foodSpriteType;
                string newTexture = (foodSpriteType == "Frame1") ? "Textures/egg2" : "Textures/egg";
                string newFoodSpriteType = (foodSpriteType == "Frame1") ? "Frame2" : "Frame1";

                // Remove the current Appearance and FoodSpriteType components
                entity.remove<Components.Sprite>();
                entity.remove<FoodSpriteType>();
                Texture2D myTexture = m_contentManager.Load<Texture2D>(newTexture);
                entity.add(new Components.Sprite(myTexture));
                entity.add(new FoodSpriteType(newFoodSpriteType));
            }
        }

        public void RenderEntity(Entity entity, SpriteBatch spriteBatch)
        {
            var pos = entity.get<Shared.Components.Position>().position;
            var orientation = entity.get<Shared.Components.Position>().orientation;
            var size = entity.get<Shared.Components.Size>().size;

            if (entity.contains<Trail>())
            {
                string suffix = entity.contains<Input>() ? "" : "_enemy";
                var body = m_contentManager.Load<Texture2D>("Textures/body" + suffix);
                var tail = m_contentManager.Load<Texture2D>("Textures/tail" + suffix);
                var pieces = SnakeMotion.pieces(entity);
                // From the tail forward, so each piece overlaps the one behind it
                for (int i = pieces.Count - 1; i >= 0; i--)
                {
                    drawSprite(spriteBatch, i == pieces.Count - 1 ? tail : body, pieces[i].position, size, pieces[i].orientation);
                }
            }
            drawSprite(spriteBatch, entity.get<Components.Sprite>().texture, pos, size, orientation);

            if (entity.contains<Shared.Components.Name>())
            {
                var name = entity.get<Shared.Components.Name>().name;
                Vector2 textPosition = new Vector2(
                    (int)(pos.X - m_viewportOffsetX),
                    (int)(pos.Y - m_viewportOffsetY) - 70);

                spriteBatch.DrawString(m_font, name, textPosition, Color.White);
            }
            m_renderFood.draw(spriteBatch, m_particleSystemFood);
            m_renderDeath.draw(spriteBatch, m_particleSystemDeath);
        }

        private void drawSprite(SpriteBatch spriteBatch, Texture2D texture, Vector2 position, Vector2 size, float orientation)
        {
            var rectangle = new Rectangle(
                (int)(position.X - m_viewportOffsetX),
                (int)(position.Y - m_viewportOffsetY),
                (int)size.X,
                (int)size.Y);
            var center = new Vector2(texture.Width / 2, texture.Height / 2);
            spriteBatch.Draw(texture, rectangle, null, Color.White, orientation, center, SpriteEffects.None, 0);
        }
    }
}
