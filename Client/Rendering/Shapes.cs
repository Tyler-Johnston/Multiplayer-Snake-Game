using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Client.Rendering
{
    /// <summary>
    /// Draws the basic shapes everything else is made of. Their textures are
    /// calculated once, with smooth edges at every size.
    /// </summary>
    public class Shapes
    {
        private const int TextureSize = 128;

        private readonly Texture2D m_pixel;
        private readonly Texture2D m_disc;
        private readonly Texture2D m_glow;

        public Shapes(GraphicsDevice device)
        {
            m_pixel = new Texture2D(device, 1, 1);
            m_pixel.SetData(new[] { Color.White });

            m_disc = createTexture(device, (x, y, pixel) => Color.White * coverage(1 - length(x, y), pixel));
            m_glow = createTexture(device, (x, y, pixel) => Color.White * MathF.Pow(Math.Max(0, 1 - length(x, y)), 2));
        }

        public void disc(SpriteBatch spriteBatch, Vector2 center, float radius, Color color)
        {
            drawCentered(spriteBatch, m_disc, center, radius, color);
        }

        public void glow(SpriteBatch spriteBatch, Vector2 center, float radius, Color color)
        {
            drawCentered(spriteBatch, m_glow, center, radius, color);
        }

        public void rectangle(SpriteBatch spriteBatch, Rectangle area, Color color)
        {
            spriteBatch.Draw(m_pixel, area, color);
        }

        private static void drawCentered(SpriteBatch spriteBatch, Texture2D texture, Vector2 center, float radius, Color color)
        {
            spriteBatch.Draw(texture, center, null, color, 0, new Vector2(TextureSize / 2), 2 * radius / TextureSize, SpriteEffects.None, 0);
        }

        /// <summary>
        /// Calculates a texture from a function of x and y between -1 and 1, and
        /// the size of a pixel on that scale. Smaller versions are included so
        /// that it stays smooth when shrunk.
        /// </summary>
        private static Texture2D createTexture(GraphicsDevice device, Func<float, float, float, Color> colorAt)
        {
            var texture = new Texture2D(device, TextureSize, TextureSize, true, SurfaceFormat.Color);
            for (int level = 0; level < texture.LevelCount; level++)
            {
                int size = Math.Max(1, TextureSize >> level);
                float pixel = 2f / size;
                var data = new Color[size * size];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = colorAt((i % size + 0.5f) * pixel - 1, (i / size + 0.5f) * pixel - 1, pixel);
                }
                texture.SetData(level, null, data, 0, data.Length);
            }
            return texture;
        }

        // How much of a pixel is inside a shape, given its distance from the edge
        private static float coverage(float inside, float pixel) => MathHelper.Clamp(inside / pixel, 0, 1);

        private static float length(float x, float y) => MathF.Sqrt(x * x + y * y);
    }
}
