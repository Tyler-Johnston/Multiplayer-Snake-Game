using Client.Audio;
using Client.Rendering;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CS5410
{
    public class MainMenuView : GameStateView
    {
        private Ui m_ui;

        private enum MenuState
        {
            NewGame,
            HighScores,
            CustomizeControls,
            Credits,
            Quit
        }

        // In the same order as the states
        private static readonly string[] Labels = { "New game", "High scores", "Controls", "Credits", "Quit" };

        private MenuState m_currentSelection = MenuState.NewGame;
        private bool m_waitForKeyRelease = false;

        public override void loadContent(ContentManager contentManager)
        {
            m_ui = new Ui(contentManager, m_spriteBatch.GraphicsDevice);
        }
        public override GameStateEnum processInput(GameTime gameTime)
        {
            if (!m_waitForKeyRelease)
            {
                // Arrow keys to navigate the menu
                if (Keyboard.GetState().IsKeyDown(Keys.Down))
                {
                    int maxValue = Enum.GetValues(typeof(MenuState)).Cast<int>().Max();
                    if ((int)(m_currentSelection + 1) <= maxValue)
                    {
                        m_currentSelection = m_currentSelection + 1;
                        Sounds.play(Sound.MenuMove);
                        m_waitForKeyRelease = true;
                    }
                }
                if (Keyboard.GetState().IsKeyDown(Keys.Up))
                {
                    int lowestValue = 0;
                    if ((int)(m_currentSelection - 1) >= lowestValue)
                    {
                        m_currentSelection = m_currentSelection - 1;
                        Sounds.play(Sound.MenuMove);
                        m_waitForKeyRelease = true;
                    }
                }
                
                // If enter is pressed, return the appropriate new state
                if (Keyboard.GetState().IsKeyDown(Keys.Enter) && m_currentSelection == MenuState.NewGame)
                {
                    return GameStateEnum.GamePlay;
                }
                if (Keyboard.GetState().IsKeyDown(Keys.Enter) && m_currentSelection == MenuState.HighScores)
                {
                    return GameStateEnum.HighScores;
                }
                if (Keyboard.GetState().IsKeyDown(Keys.Enter) && m_currentSelection == MenuState.CustomizeControls)
                {
                    return GameStateEnum.CustomizeControls;
                }
                if (Keyboard.GetState().IsKeyDown(Keys.Enter) && m_currentSelection == MenuState.Credits)
                {
                    return GameStateEnum.Credits;
                }
                if (Keyboard.GetState().IsKeyDown(Keys.Enter) && m_currentSelection == MenuState.Quit)
                {
                    return GameStateEnum.Exit;
                }
            }
            else if (Keyboard.GetState().IsKeyUp(Keys.Down) && Keyboard.GetState().IsKeyUp(Keys.Up))
            {
                m_waitForKeyRelease = false;
            }

            return GameStateEnum.MainMenu;
        }
        public override void render(GameTime gameTime)
        {
            const int rowHeight = 54;
            Ui.begin(m_spriteBatch);
            var area = m_ui.page(m_spriteBatch, "Multiplayer Snake", 480, Labels.Length * rowHeight + 24, "Up and Down to move    Enter to select");
            var row = new Rectangle(area.X + 12, area.Y + 12, area.Width - 24, rowHeight);
            for (int i = 0; i < Labels.Length; i++)
            {
                Color color = m_ui.row(m_spriteBatch, row, i == (int)m_currentSelection);
                m_ui.text(m_spriteBatch, Labels[i], row.Center.X, row.Y + 12, color, Ui.Medium, Align.Center);
                row.Y += rowHeight;
            }
            m_spriteBatch.End();
        }

        public override void update(GameTime gameTime)
        {
        }
    }
}
