using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Shared.Components;
using Shared.Entities;
using System.Collections.Generic;
using System.Linq;

namespace Client.Rendering
{
    /// <summary>
    /// Draws the score, leaderboard and results over the game.
    /// </summary>
    public class Hud
    {
        private const int Margin = 24;
        private const int Padding = 18;
        private const int RowHeight = 33;
        private const int LeaderboardWidth = 270;
        private const int LeaderboardRows = 5;

        private readonly Ui m_ui;

        public Hud(Ui ui)
        {
            m_ui = ui;
        }

        public void drawScore(SpriteBatch spriteBatch, int score, int kills)
        {
            m_ui.panel(spriteBatch, new Rectangle(Margin, Margin, 210, 96));
            drawStat(spriteBatch, "Score", score, Margin + 60, Margin + Padding);
            drawStat(spriteBatch, "Kills", kills, Margin + 150, Margin + Padding);
        }

        /// <param name="ranked">Every snake, best first</param>
        public void drawLeaderboard(SpriteBatch spriteBatch, List<Entity> ranked, uint? playerId)
        {
            if (ranked.Count == 0)
            {
                return;
            }

            var rows = ranked.Take(LeaderboardRows).ToList();
            int playerRank = ranked.FindIndex(snake => snake.id == playerId);
            if (playerRank >= LeaderboardRows)
            {
                // Always show how the player is doing
                rows.Add(ranked[playerRank]);
            }

            const int header = Padding + 2 * Ui.Small * 10;
            int left = Camera.Width - Margin - LeaderboardWidth;
            int right = left + LeaderboardWidth - Padding;
            m_ui.panel(spriteBatch, new Rectangle(left, Margin, LeaderboardWidth, header + RowHeight * rows.Count + 9));
            m_ui.text(spriteBatch, "Leaderboard", left + Padding, Margin + Padding, Palette.MutedText);

            var area = new Rectangle(left + 9, Margin + header - 3, LeaderboardWidth - 18, RowHeight);
            foreach (var snake in rows)
            {
                Color color = m_ui.row(spriteBatch, area, snake.id == playerId);
                string score = snake.get<Score>().score.ToString();
                int nameX = left + Padding + 54;
                int nameWidth = right - m_ui.width(score, Ui.Small) - nameX - 12;
                int y = area.Y + (RowHeight - Ui.height(Ui.Small)) / 2;

                m_ui.text(spriteBatch, (ranked.IndexOf(snake) + 1).ToString(), left + Padding, y, Palette.MutedText);
                m_ui.block(spriteBatch, new Rectangle(left + Padding + 27, y + 3, 15, 15), Palette.snake(snake.get<SnakeId>().id));
                m_ui.text(spriteBatch, shorten(snake.get<Name>().name, nameWidth), nameX, y, color);
                m_ui.text(spriteBatch, score, right, y, color, align: Align.Right);
                area.Y += RowHeight;
            }
        }

        public void drawResults(SpriteBatch spriteBatch, int score, int kills, int bestRank)
        {
            m_ui.rectangle(spriteBatch, new Rectangle(0, 0, Camera.Width, Camera.Height), Color.Black * 0.45f);
            var area = new Rectangle((Camera.Width - 540) / 2, (Camera.Height - 285) / 2, 540, 285);
            m_ui.panel(spriteBatch, area);
            m_ui.text(spriteBatch, "Game over", area.Center.X, area.Y + 33, Palette.Accent, Ui.Title, Align.Center);
            int y = area.Y + 129;
            drawStat(spriteBatch, "Score", score, area.Center.X - 150, y);
            drawStat(spriteBatch, "Kills", kills, area.Center.X, y);
            drawStat(spriteBatch, "Best rank", bestRank, area.Center.X + 150, y);
            m_ui.text(spriteBatch, "Press Enter to play again", area.Center.X, area.Bottom - 48, Palette.Text, align: Align.Center);
        }

        /// <param name="position">The middle of the top of the name</param>
        public void drawName(SpriteBatch spriteBatch, string name, Vector2 position)
        {
            int x = (int)position.X;
            int y = (int)position.Y;
            m_ui.text(spriteBatch, name, x + Ui.Small, y + Ui.Small, Palette.PanelShadow, align: Align.Center);
            m_ui.text(spriteBatch, name, x, y, Palette.Text, align: Align.Center);
        }

        private void drawStat(SpriteBatch spriteBatch, string label, int value, int x, int y)
        {
            m_ui.text(spriteBatch, label, x, y, Palette.MutedText, align: Align.Center);
            m_ui.text(spriteBatch, value.ToString(), x, y + 30, Palette.Text, Ui.Medium, Align.Center);
        }

        private string shorten(string name, int width)
        {
            if (m_ui.width(name, Ui.Small) <= width)
            {
                return name;
            }
            while (name.Length > 0 && m_ui.width(name + "...", Ui.Small) > width)
            {
                name = name[..^1];
            }
            return name + "...";
        }
    }
}
