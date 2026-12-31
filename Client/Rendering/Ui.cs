using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Client.Rendering
{
    public enum Align
    {
        Left,
        Center,
        Right
    }

    /// <summary>
    /// Draws the text and panels for the menus and the HUD, in the same pixel
    /// art style as the snakes.
    /// </summary>
    public class Ui
    {
        // Text sizes, in screen pixels for each dot of the font
        public const int Small = 2;
        public const int Medium = 3;
        public const int Title = 6;

        // Panels are made of blocks this big, just like the snakes
        private const int Block = PixelCanvas.Scale;
        private const int CapitalHeight = 10;

        private readonly Texture2D m_pixel;
        private readonly SpriteFont m_font;
        private readonly int m_capitalTop;

        public Ui(ContentManager content, GraphicsDevice device)
        {
            m_font = content.Load<SpriteFont>("Fonts/pixel");
            m_capitalTop = m_font.GetGlyphs()['H'].Cropping.Y;
            m_pixel = new Texture2D(device, 1, 1);
            m_pixel.SetData(new[] { Color.White });
        }

        /// <summary>
        /// Use this instead of SpriteBatch.Begin, as smoothing would blur the text.
        /// </summary>
        public static void begin(SpriteBatch spriteBatch)
        {
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        }

        public static int height(int scale) => CapitalHeight * scale;

        // Without the gap that follows the last letter
        public int width(string text, int scale) => ((int)m_font.MeasureString(text).X - 1) * scale;

        /// <param name="y">The top of the capital letters</param>
        public void text(SpriteBatch spriteBatch, string text, int x, int y, Color color, int scale = Small, Align align = Align.Left)
        {
            int left = align switch
            {
                Align.Center => x - width(text, scale) / 2,
                Align.Right => x - width(text, scale),
                _ => x,
            };
            spriteBatch.DrawString(m_font, text, new Vector2(left, y - m_capitalTop * scale), color, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
        }

        public void rectangle(SpriteBatch spriteBatch, Rectangle area, Color color)
        {
            spriteBatch.Draw(m_pixel, area, color);
        }

        /// <summary>
        /// A rectangle without its corner blocks.
        /// </summary>
        public void block(SpriteBatch spriteBatch, Rectangle area, Color color)
        {
            rectangle(spriteBatch, new Rectangle(area.X + Block, area.Y, area.Width - 2 * Block, Block), color);
            rectangle(spriteBatch, new Rectangle(area.X, area.Y + Block, area.Width, area.Height - 2 * Block), color);
            rectangle(spriteBatch, new Rectangle(area.X + Block, area.Bottom - Block, area.Width - 2 * Block, Block), color);
        }

        /// <summary>
        /// A box with a border and a shadow, to put text in.
        /// </summary>
        public void panel(SpriteBatch spriteBatch, Rectangle area)
        {
            box(spriteBatch, new Rectangle(area.X, area.Y + 2 * Block, area.Width, area.Height), Palette.PanelShadow, Palette.PanelShadow);
            box(spriteBatch, area, Palette.PanelBorder, Palette.Panel);
        }

        public void box(SpriteBatch spriteBatch, Rectangle area, Color border, Color fill)
        {
            block(spriteBatch, area, border);
            area.Inflate(-Block, -Block);
            block(spriteBatch, area, fill);
        }

        /// <summary>
        /// A key on the keyboard.
        /// </summary>
        public void key(SpriteBatch spriteBatch, string name, Rectangle area, bool active)
        {
            block(spriteBatch, new Rectangle(area.X, area.Y + Block, area.Width, area.Height), Palette.PanelShadow);
            box(spriteBatch, area, active ? Palette.Accent : Palette.PanelBorder, Palette.Background);
            text(spriteBatch, name, area.Center.X, area.Center.Y - height(Medium) / 2, active ? Palette.Accent : Palette.Text, Medium, Align.Center);
        }

        /// <summary>
        /// A panel in the middle of the screen with a title above it, for the menus.
        /// </summary>
        /// <returns>The area of the panel</returns>
        public Rectangle page(SpriteBatch spriteBatch, string title, int width, int height, string hint)
        {
            const int gap = 36;
            int top = (Camera.Height - height - Ui.height(Title) - gap) / 2;
            var area = new Rectangle((Camera.Width - width) / 2, top + Ui.height(Title) + gap, width, height);
            text(spriteBatch, title, Camera.Width / 2 + Title, top + Title, Palette.PanelShadow, Title, Align.Center);
            text(spriteBatch, title, Camera.Width / 2, top, Palette.Accent, Title, Align.Center);
            panel(spriteBatch, area);
            text(spriteBatch, hint, Camera.Width / 2, area.Bottom + 30, Palette.MutedText, Small, Align.Center);
            return area;
        }

        /// <summary>
        /// Draws the background of a row in a list if it's the selected one.
        /// </summary>
        /// <returns>The color for the row's text</returns>
        public Color row(SpriteBatch spriteBatch, Rectangle area, bool selected)
        {
            if (selected)
            {
                block(spriteBatch, area, Palette.PanelHighlight);
            }
            return selected ? Palette.Accent : Palette.Text;
        }
    }
}
