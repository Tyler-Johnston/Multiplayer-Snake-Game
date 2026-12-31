using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Shared.Components;
using Shared.Entities;
using Shared.Systems;
using System;
using System.Collections.Generic;

namespace Client.Rendering
{
    /// <summary>
    /// Draws pixel art snakes as closely spaced discs along their trail, which
    /// join into one body whichever way it bends.
    /// </summary>
    public class SnakePainter
    {
        private const float TailLength = 110;
        private const int TailDiameter = 5;
        private const float BandLength = 24;
        // The body is drawn in chunks from the tail up, so it has an outline where it crosses itself
        private const int ChunkSize = 24;
        private const int ChunkOverlap = 10;

        private readonly PixelCanvas m_canvas;
        private readonly Shapes m_shapes;

        public SnakePainter(PixelCanvas canvas, Shapes shapes)
        {
            m_canvas = canvas;
            m_shapes = shapes;
        }

        /// <summary>
        /// A soft light around the player's own snake, drawn beneath the canvas.
        /// </summary>
        public void drawGlow(SpriteBatch spriteBatch, Entity snake, Rectangle view)
        {
            const float spacing = 30;
            Color color = Palette.snake(snake.get<SnakeId>().id) * 0.16f;
            float radius = snake.get<Size>().size.X * 1.2f;
            view.Inflate((int)radius, (int)radius);
            foreach (var (position, _) in sampleBody(snake, spacing))
            {
                if (view.Contains(position))
                {
                    m_shapes.glow(spriteBatch, position, radius, color);
                }
            }
        }

        public void draw(Entity snake, Rectangle view, double seconds)
        {
            Color color = Palette.snake(snake.get<SnakeId>().id);
            Color outline = Color.Lerp(color, Color.Black, 0.7f);
            Color shadow = Color.Lerp(color, Color.Black, 0.32f);
            Color band = Color.Lerp(color, Color.Black, 0.14f);
            Color shine = Color.Lerp(color, Color.White, 0.45f);

            var head = snake.get<Position>().position;
            float size = snake.get<Size>().size.X;
            int fullDiameter = odd(size / PixelCanvas.Scale - 2);
            view.Inflate((int)size, (int)size);

            // One disc for each pixel of length
            const float spacing = PixelCanvas.Scale;
            var body = new List<(Point pixel, int diameter, bool isBand)>();
            var samples = sampleBody(snake, spacing);
            for (int i = 0; i < samples.Count; i++)
            {
                if (view.Contains(samples[i].position))
                {
                    float fromTail = MathHelper.Clamp((samples.Count - i) * spacing / TailLength, 0, 1);
                    int diameter = odd(MathHelper.Lerp(TailDiameter, fullDiameter, MathF.Sqrt(fromTail)));
                    body.Add((PixelCanvas.toPixel(samples[i].position), diameter, (int)(i * spacing / BandLength) % 2 == 1));
                }
            }

            for (int last = body.Count - 1; last >= 0; last -= ChunkSize)
            {
                int first = Math.Max(0, last - ChunkSize + 1);
                // Each layer goes a little further back than the one it covers
                drawLayer(last, first, piece => m_canvas.outline(piece.pixel, piece.diameter, outline));
                drawLayer(last + ChunkOverlap, first, piece => m_canvas.disc(piece.pixel, piece.diameter, shadow));
                // Lit from the top left
                drawLayer(last + 2 * ChunkOverlap, first, piece => m_canvas.lit(piece.pixel, piece.diameter, piece.isBand ? band : color));
                drawLayer(last + 3 * ChunkOverlap, first, piece =>
                {
                    int offset = piece.diameter / 4;
                    m_canvas.disc(piece.pixel - new Point(offset), piece.diameter > 9 ? 2 : 1, shine);
                });
            }

            void drawLayer(int from, int to, Action<(Point pixel, int diameter, bool isBand)> drawPiece)
            {
                for (int i = Math.Min(from, body.Count - 1); i >= to; i--)
                {
                    drawPiece(body[i]);
                }
            }

            if (view.Contains(head))
            {
                drawHead(PixelCanvas.toPixel(head), snake.get<Position>().orientation, fullDiameter + 2, color, outline, shadow, shine, seconds);
            }
        }

        private void drawHead(Point head, float orientation, int diameter, Color color, Color outline, Color shadow, Color shine, double seconds)
        {
            // Everything is placed relative to where the snake faces, and is the
            // same on both sides, so it never looks upside down
            var forward = new Vector2(MathF.Cos(orientation), MathF.Sin(orientation));
            var side = new Vector2(-forward.Y, forward.X);
            Point at(float ahead, float across)
            {
                Vector2 offset = forward * ahead + side * across;
                return head + new Point(round(offset.X), round(offset.Y));
            }

            // The tongue flicks out for part of every two seconds
            int tongue = round(5 * MathF.Max(0, MathF.Sin((float)(seconds * Math.PI % Math.Tau)) - 0.3f));
            float mouth = diameter / 2f;
            for (int i = 0; i <= tongue; i++)
            {
                bool forked = i > 0 && i >= tongue - 1;
                if (tongue > 0 && !forked)
                {
                    m_canvas.disc(at(mouth + i, 0), 1, Palette.Wall);
                }
                else if (forked)
                {
                    m_canvas.disc(at(mouth + i, 1), 1, Palette.Wall);
                    m_canvas.disc(at(mouth + i, -1), 1, Palette.Wall);
                }
            }

            m_canvas.outline(head, diameter, outline);
            m_canvas.disc(head, diameter, shadow);
            m_canvas.lit(head, diameter, color);
            m_canvas.disc(head - new Point(diameter / 4 + 1), 2, shine);

            foreach (int eye in new[] { -1, 1 })
            {
                m_canvas.outline(at(diameter * 0.18f, diameter * 0.26f * eye), 5, outline);
                m_canvas.disc(at(diameter * 0.18f, diameter * 0.26f * eye), 5, Color.White);
                m_canvas.disc(at(diameter * 0.18f + 1, diameter * 0.26f * eye), 3, new Color(18, 20, 30));
            }
        }

        /// <summary>
        /// Finds places along the body. A snake that just grew hasn't stretched
        /// out yet, so the part still waiting at the end of its tail is left out.
        /// </summary>
        private static List<(Vector2 position, float orientation)> sampleBody(Entity snake, float spacing)
        {
            var samples = snake.get<Trail>().sample(spacing, (int)(SnakeMotion.bodyLength(snake) / spacing));
            while (samples.Count > 1 && samples[^1].position == samples[^2].position)
            {
                samples.RemoveAt(samples.Count - 1);
            }
            return samples;
        }

        // The nearest odd number, for shapes that have a center pixel
        private static int odd(float value) => 2 * (int)MathF.Floor(value / 2) + 1;

        // Treats both directions the same, unlike rounding halves to even
        private static int round(float value) => (int)MathF.Round(value, MidpointRounding.AwayFromZero);
    }
}
