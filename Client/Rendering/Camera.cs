using Microsoft.Xna.Framework;
using Shared;

namespace Client.Rendering
{
    /// <summary>
    /// Which part of the arena is on screen.
    /// </summary>
    public static class Camera
    {
        public const int Width = 1300;
        public const int Height = 750;
        // How far past the walls can be seen
        private const int Margin = 70;

        /// <summary>
        /// The top left corner of the view that follows a snake's head.
        /// </summary>
        public static Vector2 follow(Vector2 head)
        {
            return new Vector2(
                MathHelper.Clamp(head.X - Width / 2, -Margin, Arena.Size + Margin - Width),
                MathHelper.Clamp(head.Y - Height / 2, -Margin, Arena.Size + Margin - Height));
        }
    }
}
