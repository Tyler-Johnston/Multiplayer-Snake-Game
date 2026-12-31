using Client.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CS5410
{
    public class CreditsView : GameStateView
    {
        private Ui m_ui;

        public override void loadContent(ContentManager contentManager)
        {
            m_ui = new Ui(contentManager, m_spriteBatch.GraphicsDevice);
        }

        public override GameStateEnum processInput(GameTime gameTime)
        {
            if (Keyboard.GetState().IsKeyDown(Keys.Escape))
            {
                return GameStateEnum.MainMenu;
            }

            return GameStateEnum.Credits;
        }

        public override void render(GameTime gameTime)
        {
            Ui.begin(m_spriteBatch);
            var area = m_ui.page(m_spriteBatch, "Credits", 570, 348, "Esc to go back");
            int x = area.Center.X;
            m_ui.text(m_spriteBatch, "Developed by", x, area.Y + 27, Palette.MutedText, align: Align.Center);
            m_ui.text(m_spriteBatch, "Tyler Johnston", x, area.Y + 57, Palette.Text, Ui.Medium, Align.Center);
            m_ui.text(m_spriteBatch, "Liam McDonald", x, area.Y + 96, Palette.Text, Ui.Medium, Align.Center);
            m_ui.text(m_spriteBatch, "Chase Cheney", x, area.Y + 135, Palette.Text, Ui.Medium, Align.Center);
            m_ui.text(m_spriteBatch, "Music by", x, area.Y + 189, Palette.MutedText, align: Align.Center);
            m_ui.text(m_spriteBatch, "Alec and Adam Weesner", x, area.Y + 216, Palette.Text, Ui.Medium, Align.Center);
            m_ui.text(m_spriteBatch, "Sound effects by", x, area.Y + 267, Palette.MutedText, align: Align.Center);
            m_ui.text(m_spriteBatch, "Leohpaz", x, area.Y + 294, Palette.Text, Ui.Medium, Align.Center);
            m_spriteBatch.End();
        }

        public override void update(GameTime gameTime)
        {
        }
    }
}
