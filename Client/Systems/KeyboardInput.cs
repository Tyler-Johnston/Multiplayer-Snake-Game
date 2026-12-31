using CS5410.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Shared;
using Shared.Components;
using Shared.Entities;
using System;
using System.Collections.Generic;

namespace Client.Systems
{
    /// <summary>
    /// Steers the player's snake with the keyboard or mouse.
    /// </summary>
    public class KeyboardInput : Shared.Systems.System
    {
        private const int VPW = 1300;
        private const int VPH = 750;
        // The mouse has to be this far off an axis for the snake to go diagonally
        private const int MouseAxisWidth = 100;

        private readonly Prediction m_prediction;
        private readonly HashSet<Keys> m_keysPressed = new HashSet<Keys>();
        private Point m_mouse;
        public string controlScheme = "None";

        public KeyboardInput(Prediction prediction) : base(typeof(Input))
        {
            m_prediction = prediction;
        }

        public override void update(TimeSpan elapsedTime)
        {
            foreach (var snake in m_entities.Values)
            {
                var (x, y) = controlScheme == "Mouse" ? mouseDirection(snake) : keyboardDirection();
                var inputs = new List<Input.Type>();
                if (toInput(x, y) is Input.Type input)
                {
                    inputs.Add(input);
                }
                // Sent every frame, as it also tells the server how far the snake moved
                MessageQueueClient.instance.sendMessage(m_prediction.step(snake, inputs, elapsedTime));
            }
        }

        private (int x, int y) keyboardDirection()
        {
            int pressed(string control) => m_keysPressed.Contains(ControlsManager.Controls[control]) ? 1 : 0;
            return (pressed("TurnRight") - pressed("TurnLeft"), pressed("TurnDown") - pressed("TurnUp"));
        }

        private (int x, int y) mouseDirection(Entity snake)
        {
            // Keep the last position while the mouse is outside the window
            var mouse = Mouse.GetState().Position;
            if (new Rectangle(0, 0, VPW, VPH).Contains(mouse))
            {
                m_mouse = mouse;
            }

            var head = snake.get<Position>().position;
            float viewportX = Math.Clamp(head.X - VPW / 2, 0, Arena.Size - VPW);
            float viewportY = Math.Clamp(head.Y - VPH / 2, 0, Arena.Size - VPH);
            float x = m_mouse.X + viewportX - head.X;
            float y = m_mouse.Y + viewportY - head.Y;

            if (Math.Abs(x) < MouseAxisWidth || Math.Abs(y) < MouseAxisWidth)
            {
                return Math.Abs(x) > Math.Abs(y) ? (Math.Sign(x), 0) : (0, Math.Sign(y));
            }
            return (Math.Sign(x), Math.Sign(y));
        }

        private static Input.Type? toInput(int x, int y) => (x, y) switch
        {
            (1, 0) => Input.Type.TurnRight,
            (-1, 0) => Input.Type.TurnLeft,
            (0, 1) => Input.Type.TurnDown,
            (0, -1) => Input.Type.TurnUp,
            (1, 1) => Input.Type.TurnDownRight,
            (1, -1) => Input.Type.TurnUpRight,
            (-1, 1) => Input.Type.TurnDownLeft,
            (-1, -1) => Input.Type.TurnUpLeft,
            _ => null,
        };

        public void keyPressed(Keys key)
        {
            m_keysPressed.Add(key);
        }

        public void keyReleased(Keys key)
        {
            m_keysPressed.Remove(key);
        }
    }
}
