using Client.Audio;
using Client.Rendering;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CS5410.Controls
{
    public class CustomizeControlsView : GameStateView
    {
        private Ui m_ui;
        // Enter is usually still down from the main menu
        private bool m_waitForKeyRelease = true;
        private bool m_waitingForKeyPress = false;
        private enum MenuState
        {
            UpControl,
            LeftControl,
            RightControl,
            DownControl
        }
        // In the same order as the states
        private static readonly (string label, string control)[] Rows =
        {
            ("Turn up", "TurnUp"),
            ("Turn left", "TurnLeft"),
            ("Turn right", "TurnRight"),
            ("Turn down", "TurnDown"),
        };

        private MenuState m_currentSelection = MenuState.UpControl;

        public override void loadContent(ContentManager contentManager)
        {
            m_ui = new Ui(contentManager, m_spriteBatch.GraphicsDevice);
        }
        public override GameStateEnum processInput(GameTime gameTime)
        {
            KeyboardState keyboardState = Keyboard.GetState();
            Keys[] pressedKeys = keyboardState.GetPressedKeys();

            if (!m_waitForKeyRelease && !m_waitingForKeyPress)
            {
                if (keyboardState.IsKeyDown(Keys.Down))
                {
                    int maxValue = Enum.GetValues(typeof(MenuState)).Cast<int>().Max();
                    if ((int)m_currentSelection < maxValue)
                    {
                        m_currentSelection += 1;
                        Sounds.play(Sound.MenuMove);
                        m_waitForKeyRelease = true;
                    }
                }
                else if (keyboardState.IsKeyDown(Keys.Up))
                {
                    int minValue = 0;
                    if ((int)m_currentSelection > minValue)
                    {
                        m_currentSelection -= 1;
                        Sounds.play(Sound.MenuMove);
                        m_waitForKeyRelease = true;
                    }
                }
                else if (keyboardState.IsKeyDown(Keys.Enter))
                {
                    m_waitingForKeyPress = true;
                    Sounds.play(Sound.MenuType);
                    m_waitForKeyRelease = true;
                }
            }

            if (m_waitingForKeyPress && pressedKeys.Length > 0 && !keyboardState.IsKeyDown(Keys.Enter))
            {
                Keys newKey = pressedKeys.FirstOrDefault(k => k != Keys.Enter && k != Keys.Escape && k != Keys.Y);
                if (newKey != Keys.None)
                {
                    switch (m_currentSelection)
                    {
                        case MenuState.DownControl:
                            ControlsManager.SetControl("TurnDown", newKey);
                            break;
                        case MenuState.LeftControl:
                            ControlsManager.SetControl("TurnLeft", newKey);
                            break;
                        case MenuState.RightControl:
                            ControlsManager.SetControl("TurnRight", newKey);
                            break;
                        case MenuState.UpControl:
                            ControlsManager.SetControl("TurnUp", newKey);
                            break;
                    }
                    m_waitingForKeyPress = false;
                    Sounds.play(Sound.MenuSelect);
                    m_waitForKeyRelease = true;
                }
            }

            if (m_waitForKeyRelease && pressedKeys.Length == 0)
            {
                m_waitForKeyRelease = false;
            }

            if (keyboardState.IsKeyDown(Keys.Escape))
            {
                m_waitingForKeyPress = false;
                m_waitForKeyRelease = true;
                return GameStateEnum.MainMenu;
            }

            return GameStateEnum.CustomizeControls;
        }

        public override void render(GameTime gameTime)
        {
            const int rowHeight = 60;
            string hint = m_waitingForKeyPress ? "Press the new key" : "Enter to change    Esc to go back";
            Ui.begin(m_spriteBatch);
            var area = m_ui.page(m_spriteBatch, "Controls", 600, Rows.Length * rowHeight + 24, hint);
            var row = new Rectangle(area.X + 12, area.Y + 12, area.Width - 24, rowHeight);
            for (int i = 0; i < Rows.Length; i++)
            {
                bool selected = i == (int)m_currentSelection;
                bool waiting = selected && m_waitingForKeyPress;
                Color color = m_ui.row(m_spriteBatch, row, selected);
                m_ui.text(m_spriteBatch, Rows[i].label, row.X + 18, row.Y + 15, color, Ui.Medium);

                string key = waiting ? "..." : ControlsManager.Controls[Rows[i].control].ToString();
                int width = Math.Max(51, m_ui.width(key, Ui.Medium) + 36);
                m_ui.key(m_spriteBatch, key, new Rectangle(row.Right - 12 - width, row.Y + 6, width, 45), waiting);
                row.Y += rowHeight;
            }
            m_spriteBatch.End();
        }

        public override void update(GameTime gameTime)
        {
        }
    }
}
