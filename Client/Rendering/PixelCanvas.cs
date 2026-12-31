using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Client.Rendering
{
    /// <summary>
    /// A low resolution picture of the view that is enlarged with hard edges,
    /// so everything drawn on it is pixel art on the same grid.
    /// </summary>
    public class PixelCanvas
    {
        /// <summary>
        /// How many screen pixels wide each pixel on the canvas is.
        /// </summary>
        public const int Scale = 3;

        private enum Shape
        {
            Disc,
            Outline,
            Lit
        }

        private readonly GraphicsDevice m_device;
        private readonly RenderTarget2D m_target;
        private readonly Dictionary<(Shape shape, int diameter), Texture2D> m_textures = new Dictionary<(Shape, int), Texture2D>();
        private SpriteBatch m_spriteBatch;
        private Point m_origin;

        public PixelCanvas(GraphicsDevice device)
        {
            m_device = device;
            // One extra on each axis, as the view rarely lines up with the grid
            m_target = new RenderTarget2D(device, Camera.Width / Scale + 2, Camera.Height / Scale + 2);
        }

        /// <summary>
        /// Start drawing on the canvas. This clears the screen, so it has to come first in a frame.
        /// </summary>
        public void begin(SpriteBatch spriteBatch, Vector2 camera)
        {
            m_spriteBatch = spriteBatch;
            // The grid stays fixed to the world, so nothing shimmers as the view moves
            m_origin = new Point((int)MathF.Floor(camera.X / Scale), (int)MathF.Floor(camera.Y / Scale));
            m_device.SetRenderTarget(m_target);
            m_device.Clear(Color.Transparent);
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        }

        public void end()
        {
            m_spriteBatch.End();
            m_device.SetRenderTarget(null);
        }

        /// <summary>
        /// Puts the finished canvas on screen.
        /// </summary>
        public void present(SpriteBatch spriteBatch, Vector2 camera)
        {
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            spriteBatch.Draw(m_target, (m_origin.ToVector2() * Scale) - camera, null, Color.White, 0, Vector2.Zero, Scale, SpriteEffects.None, 0);
            spriteBatch.End();
        }

        /// <summary>
        /// Finds the pixel that contains a position in the world.
        /// </summary>
        public static Point toPixel(Vector2 world)
        {
            return new Point((int)MathF.Floor(world.X / Scale), (int)MathF.Floor(world.Y / Scale));
        }

        /// <summary>
        /// Draws a circle. Odd diameters are exactly centered on the pixel.
        /// </summary>
        public void disc(Point center, int diameter, Color color)
        {
            draw(Shape.Disc, center, diameter, color);
        }

        /// <summary>
        /// Draws a circle that is one pixel bigger all the way around, to go beneath the real one.
        /// </summary>
        public void outline(Point center, int diameter, Color color)
        {
            draw(Shape.Outline, center, diameter, color);
        }

        /// <summary>
        /// Draws the part of a circle that is lit from the top left, to go over a darker one.
        /// </summary>
        public void lit(Point center, int diameter, Color color)
        {
            draw(Shape.Lit, center, diameter, color);
        }

        private void draw(Shape shape, Point center, int diameter, Color color)
        {
            if (!m_textures.TryGetValue((shape, diameter), out var texture))
            {
                texture = createTexture(shape, diameter);
                m_textures[(shape, diameter)] = texture;
            }
            m_spriteBatch.Draw(texture, (center - m_origin - new Point(diameter / 2 + 1)).ToVector2(), color);
        }

        private Texture2D createTexture(Shape shape, int diameter)
        {
            // Slightly under half, which avoids single pixels sticking out at the sides.
            // The smallest ones are squares, as they have no room for a curve.
            float radius = diameter <= 3 ? diameter : diameter / 2f - 0.1f;
            float middle = (diameter - 1) / 2f;
            int shade = diameter > 7 ? 2 : 1;

            bool inDisc(int x, int y)
            {
                return x >= 0 && y >= 0 && x < diameter && y < diameter
                    && (x - middle) * (x - middle) + (y - middle) * (y - middle) <= radius * radius;
            }
            bool inShape(int x, int y) => shape switch
            {
                Shape.Outline => inDisc(x, y) || inDisc(x - 1, y) || inDisc(x + 1, y) || inDisc(x, y - 1) || inDisc(x, y + 1),
                Shape.Lit => inDisc(x, y) && inDisc(x + shade, y + shade),
                _ => inDisc(x, y),
            };

            // One pixel of room on every side for the outline
            int size = diameter + 2;
            var data = new Color[size * size];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = inShape(i % size - 1, i / size - 1) ? Color.White : Color.Transparent;
            }
            var texture = new Texture2D(m_device, size, size);
            texture.SetData(data);
            return texture;
        }
    }
}
