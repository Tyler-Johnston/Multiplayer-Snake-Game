using Client.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Globalization;

namespace CS5410.HighScores
{
    public class HighScoresView : GameStateView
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

            return GameStateEnum.HighScores;
        }

        public override void render(GameTime gameTime)
        {
            const int rowHeight = 39;
            var scores = HighScoreManager.HighScores;
            Ui.begin(m_spriteBatch);
            var area = m_ui.page(m_spriteBatch, "High scores", 780, Math.Max(scores.Count, 1) * rowHeight + 39, "Esc to go back");
            int y = area.Y + 24;
            if (scores.Count == 0)
            {
                m_ui.text(m_spriteBatch, "Nobody has played yet", area.Center.X, y, Palette.MutedText, Ui.Medium, Align.Center);
            }
            for (int i = 0; i < scores.Count; i++)
            {
                m_ui.text(m_spriteBatch, (i + 1).ToString(), area.X + 63, y, Palette.MutedText, Ui.Medium, Align.Right);
                m_ui.text(m_spriteBatch, scores[i].PlayerName, area.X + 90, y, Palette.Text, Ui.Medium);
                m_ui.text(m_spriteBatch, scores[i].Score.ToString(), area.X + 555, y, Palette.Accent, Ui.Medium, Align.Right);
                string date = scores[i].TimeStamp.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
                m_ui.text(m_spriteBatch, date, area.Right - 27, y + 6, Palette.MutedText, align: Align.Right);
                y += rowHeight;
            }
            m_spriteBatch.End();
        }

        public override void update(GameTime gameTime)
        {
        }
    }
}
