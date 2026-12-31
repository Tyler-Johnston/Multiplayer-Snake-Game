using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using Client;
using System;

namespace CS5410
{
    public class GamePlayView : GameStateView
    {
        private bool m_loaded = false;
        public string m_name = "None";
        public string m_controlScheme = "None";
        private bool initialSetupCompleted = false;
        private GameModel m_gameModel = new GameModel();
        private bool m_joined = false;

        public bool InitialSetUpCompleted
        {
            get { return initialSetupCompleted; }
            set { initialSetupCompleted = value; }
        }

        public override void loadContent(ContentManager contentManager)
        {
            if (!m_loaded)
            {
                MessageQueueClient.instance.initialize("localhost", 3000);
                m_gameModel.initialize(contentManager, m_spriteBatch.GraphicsDevice);
                m_loaded = true;
            }
        }

        public override GameStateEnum processInput(GameTime gameTime)
        {

            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            {
                return GameStateEnum.MainMenu;
            }

            if (!initialSetupCompleted)
            {
                return GameStateEnum.InitialSetup;
            }

            foreach (var key in m_previouslyDown)
            {
                if (Keyboard.GetState().IsKeyUp(key))
                {
                    m_gameModel.signalKeyReleased(key);
                    m_previouslyDown.Remove(key);
                }
            }

            foreach (var key in Keyboard.GetState().GetPressedKeys())
            {
                if (!m_previouslyDown.Contains(key))
                {
                    m_gameModel.signalKeyPressed(key);
                    if (key == Keys.Enter && m_joined && !m_gameModel.isPlayerAlive)
                    {
                        m_gameModel.join(m_name);
                    }
                    m_previouslyDown.Add(key);
                }
            }
            return GameStateEnum.GamePlay;
        }

        public override void render(GameTime gameTime)
        {
            if (initialSetupCompleted)
            {
                m_gameModel.render(gameTime.ElapsedGameTime, m_spriteBatch);
            }
        }
        private HashSet<Keys> m_previouslyDown = new HashSet<Keys>();
        public override void update(GameTime gameTime)
        {
            m_gameModel.update(gameTime.ElapsedGameTime);
            if (!m_joined && initialSetupCompleted)
            {
                m_gameModel.join(m_name);
                m_joined = true;
                m_gameModel.controlScheme = m_controlScheme;
            }
        }
    }
}