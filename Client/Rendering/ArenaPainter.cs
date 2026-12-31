using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Shared;
using System;

namespace Client.Rendering
{
    /// <summary>
    /// Draws the hexagon floor and the walls around it.
    /// </summary>
    public class ArenaPainter
    {
        // The smallest area that repeats: one whole hexagon, and quarters of four others
        private const int TileWidth = 156;
        private const int TileHeight = 270;

        private readonly Shapes m_shapes;
        private readonly Texture2D m_tile;

        public ArenaPainter(GraphicsDevice device, Shapes shapes)
        {
            m_shapes = shapes;
            m_tile = createTile(device);
        }

        /// <summary>
        /// Fills the screen with floor. Handles its own Begin and End, since the tile has to repeat.
        /// </summary>
        public void drawFloor(SpriteBatch spriteBatch, Vector2 camera)
        {
            // Only whole pixels can be used to pick the part of the tile, so move it by the rest
            var whole = new Point((int)MathF.Floor(camera.X), (int)MathF.Floor(camera.Y));
            spriteBatch.Begin(samplerState: SamplerState.LinearWrap);
            spriteBatch.Draw(m_tile, whole.ToVector2() - camera, new Rectangle(whole.X, whole.Y, Camera.Width + 1, Camera.Height + 1), Color.White);
            spriteBatch.End();
        }

        public void drawWalls(SpriteBatch spriteBatch)
        {
            const int outside = 200;
            const int size = Arena.Size;
            Color shade = Color.Black * 0.65f;
            m_shapes.rectangle(spriteBatch, new Rectangle(-outside, -outside, size + 2 * outside, outside), shade);
            m_shapes.rectangle(spriteBatch, new Rectangle(-outside, size, size + 2 * outside, outside), shade);
            m_shapes.rectangle(spriteBatch, new Rectangle(-outside, 0, outside, size), shade);
            m_shapes.rectangle(spriteBatch, new Rectangle(size, 0, outside, size), shade);

            // Layers of wider, fainter lines make it glow
            for (int width = 44; width > 4; width -= 4)
            {
                drawBorder(spriteBatch, width, Palette.Wall * 0.045f);
            }
            drawBorder(spriteBatch, 4, Palette.Wall);
        }

        private void drawBorder(SpriteBatch spriteBatch, int width, Color color)
        {
            int half = width / 2;
            const int size = Arena.Size;
            m_shapes.rectangle(spriteBatch, new Rectangle(-half, -half, size + width, width), color);
            m_shapes.rectangle(spriteBatch, new Rectangle(-half, size - half, size + width, width), color);
            m_shapes.rectangle(spriteBatch, new Rectangle(-half, half, width, size - width), color);
            m_shapes.rectangle(spriteBatch, new Rectangle(size - half, half, width, size - width), color);
        }

        private static Texture2D createTile(GraphicsDevice device)
        {
            var data = new Color[TileWidth * TileHeight];
            for (int i = 0; i < data.Length; i++)
            {
                float edge = distanceToEdge(new Vector2(i % TileWidth + 0.5f, i / TileWidth + 0.5f));
                float line = MathHelper.Clamp(1.5f - edge, 0, 1);
                float shade = 0.12f * MathHelper.Clamp(edge / (TileWidth / 2), 0, 1);
                data[i] = Color.Lerp(Color.Lerp(Palette.Background, Palette.Grid, shade), Palette.Grid, line);
            }
            var texture = new Texture2D(device, TileWidth, TileHeight);
            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Every point belongs to the hexagon with the nearest center, so an
        /// edge is wherever two centers are equally close.
        /// </summary>
        private static float distanceToEdge(Vector2 point)
        {
            Vector2 nearest = Vector2.Zero;
            float nearestDistance = float.MaxValue;
            var centers = new Vector2[18];
            int count = 0;
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    centers[count++] = new Vector2(x * TileWidth, y * TileHeight);
                    centers[count++] = new Vector2((x + 0.5f) * TileWidth, (y + 0.5f) * TileHeight);
                }
            }
            // The tile's far corners are nearest to centers one tile over
            for (int i = 0; i < count; i++)
            {
                centers[i] += point.X > TileWidth / 2 ? new Vector2(TileWidth, 0) : Vector2.Zero;
                centers[i] += point.Y > TileHeight / 2 ? new Vector2(0, TileHeight) : Vector2.Zero;
                float distance = Vector2.Distance(point, centers[i]);
                if (distance < nearestDistance)
                {
                    nearest = centers[i];
                    nearestDistance = distance;
                }
            }

            float edge = float.MaxValue;
            foreach (var center in centers)
            {
                if (center != nearest)
                {
                    edge = Math.Min(edge, (Vector2.DistanceSquared(point, center) - nearestDistance * nearestDistance) / (2 * Vector2.Distance(center, nearest)));
                }
            }
            return edge;
        }
    }
}
