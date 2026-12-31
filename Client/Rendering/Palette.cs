using Microsoft.Xna.Framework;

namespace Client.Rendering
{
    public static class Palette
    {
        public static readonly Color Background = new Color(11, 15, 28);
        public static readonly Color Grid = new Color(34, 50, 88);
        public static readonly Color Wall = new Color(255, 82, 96);
        public static readonly Color Panel = new Color(20, 28, 52);
        public static readonly Color PanelBorder = new Color(70, 92, 146);
        public static readonly Color PanelShadow = new Color(4, 6, 13);
        public static readonly Color PanelHighlight = new Color(42, 56, 96);
        public static readonly Color Text = new Color(236, 241, 250);
        public static readonly Color MutedText = new Color(142, 156, 186);
        public static readonly Color Accent = new Color(255, 206, 84);

        // Neighbours are easy to tell apart, as players who join together get consecutive ids
        private static readonly Color[] Snakes =
        {
            new Color(38, 201, 148),
            new Color(255, 138, 51),
            new Color(88, 152, 255),
            new Color(255, 105, 180),
            new Color(250, 208, 62),
            new Color(168, 116, 255),
            new Color(66, 214, 232),
            new Color(236, 88, 84),
            new Color(158, 218, 74),
            new Color(214, 170, 130),
        };

        private static readonly Color[] Orbs =
        {
            new Color(94, 234, 212),
            new Color(253, 186, 116),
            new Color(147, 197, 253),
            new Color(249, 168, 212),
            new Color(253, 224, 71),
            new Color(196, 181, 253),
        };

        public static Color snake(int snakeId) => Snakes[snakeId % Snakes.Length];

        public static Color orb(uint entityId) => Orbs[entityId % Orbs.Length];
    }
}
