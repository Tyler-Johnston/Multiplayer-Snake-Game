using Client.Audio;
using Client.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Content;
using CS5410.Controls;
using System;

namespace CS5410
{
    public class InitialSetupView : GameStateView
    {
        private Ui m_ui;
        private int currentStep = 0;
        private bool m_finished = false;
        // Enter is usually still down from choosing New Game
        private bool m_waitForKeyRelease = true;
        public string playerName = "";
        public string controlScheme = "Keyboard";
        public bool IsSetupFinished
        {
            get { return m_finished; }
        }

        public override void loadContent(ContentManager contentManager)
        {
            m_ui = new Ui(contentManager, m_spriteBatch.GraphicsDevice);
        }

        public override GameStateEnum processInput(GameTime gameTime)
        {
            KeyboardState keyboardState = Keyboard.GetState();
            Keys[] pressedKeys = keyboardState.GetPressedKeys();

            if (!m_waitForKeyRelease)
            {
                if (currentStep == 0)
                {
                    foreach (var key in pressedKeys)
                    {
                        if (key == Keys.Back && playerName.Length > 0)
                        {
                            playerName = playerName[..^1];
                            Sounds.play(Sound.MenuType);
                            m_waitForKeyRelease = true;
                        }
                        else if (key >= Keys.A && key <= Keys.Z && playerName.Length < 6)
                        {
                            char keyChar = (keyboardState.IsKeyDown(Keys.LeftShift) || keyboardState.IsKeyDown(Keys.RightShift)) ? key.ToString()[0] : char.ToLower(key.ToString()[0]);
                            playerName += keyChar;
                            Sounds.play(Sound.MenuType);
                            m_waitForKeyRelease = true;
                        }
                    }
                }
                else if (currentStep == 1)
                {
                    if (keyboardState.IsKeyDown(Keys.M))
                    {
                        controlScheme = "Mouse";
                        currentStep++;
                        Sounds.play(Sound.MenuSelect);
                        m_waitForKeyRelease = true;
                    }
                    else if (keyboardState.IsKeyDown(Keys.K))
                    {
                        controlScheme = "Keyboard";
                        currentStep++;
                        Sounds.play(Sound.MenuSelect);
                        m_waitForKeyRelease = true;
                    }
                }

                if (keyboardState.IsKeyDown(Keys.Enter) && (currentStep > 1 || playerName.Length > 0))
                {
                    currentStep++;
                    Sounds.play(Sound.MenuSelect);
                    if (currentStep > 2)
                    {
                        m_finished = true;
                        return GameStateEnum.GamePlay;
                    }
                    m_waitForKeyRelease = true;
                }
                else if (keyboardState.IsKeyDown(Keys.Enter))
                {
                    // A name or control scheme is needed first
                    Sounds.play(Sound.MenuDenied);
                    m_waitForKeyRelease = true;
                }
                else if (keyboardState.IsKeyDown(Keys.Escape))
                {
                    m_waitForKeyRelease = true;
                    return GameStateEnum.MainMenu;
                }
            }

            if (m_waitForKeyRelease && pressedKeys.Length == 0)
            {
                m_waitForKeyRelease = false;
            }

            return GameStateEnum.InitialSetup;
        }

        public override void render(GameTime gameTime)
        {
            Ui.begin(m_spriteBatch);
            switch (currentStep)
            {
                case 0:
                    renderName(gameTime);
                    break;
                case 1:
                    renderControlSchemes();
                    break;
                default:
                    renderInstructions();
                    break;
            }
            m_spriteBatch.End();
        }

        private void renderName(GameTime gameTime)
        {
            var area = m_ui.page(m_spriteBatch, "Your name", 480, 108, "Up to 6 letters    Enter to continue");
            var field = new Rectangle(area.X + 24, area.Y + 24, area.Width - 48, area.Height - 48);
            m_ui.box(m_spriteBatch, field, Palette.Accent, Palette.Background);
            m_ui.text(m_spriteBatch, playerName, field.X + 18, field.Y + 15, Palette.Text, Ui.Medium);
            if (gameTime.TotalGameTime.Milliseconds < 500)
            {
                int end = playerName.Length > 0 ? m_ui.width(playerName, Ui.Medium) + 6 : 0;
                m_ui.rectangle(m_spriteBatch, new Rectangle(field.X + 18 + end, field.Y + 12, 6, 36), Palette.Accent);
            }
        }

        private void renderControlSchemes()
        {
            var area = m_ui.page(m_spriteBatch, "Steer with", 600, 156, "Press M or K to choose");
            renderControlScheme("M", "Mouse", area.Center.X - 144, area.Y + 27);
            renderControlScheme("K", "Keyboard", area.Center.X + 144, area.Y + 27);
        }

        private void renderControlScheme(string key, string name, int x, int y)
        {
            m_ui.key(m_spriteBatch, key, new Rectangle(x - 27, y, 54, 51), false);
            m_ui.text(m_spriteBatch, name, x, y + 72, Palette.Text, Ui.Medium, Align.Center);
        }

        private void renderInstructions()
        {
            var controls = ControlsManager.Controls;
            string steering = controlScheme == "Mouse"
                ? "Your snake follows the pointer"
                : $"Steer with {controls["TurnUp"]}, {controls["TurnLeft"]}, {controls["TurnDown"]} and {controls["TurnRight"]}";
            int width = Math.Max(600, m_ui.width(steering, Ui.Medium) + 72);
            var area = m_ui.page(m_spriteBatch, "Get ready", width, 165, "Enter to start");
            m_ui.text(m_spriteBatch, steering, area.Center.X, area.Y + 27, Palette.Text, Ui.Medium, Align.Center);
            m_ui.text(m_spriteBatch, "Eat orbs to grow", area.Center.X, area.Y + 69, Palette.Text, Ui.Medium, Align.Center);
            m_ui.text(m_spriteBatch, "Avoid walls and other snakes", area.Center.X, area.Y + 111, Palette.Text, Ui.Medium, Align.Center);
        }

        public override void update(GameTime gameTime)
        {
        }
    }
}
