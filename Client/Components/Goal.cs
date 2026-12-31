using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Client.Components
{
    /// <summary>
    /// Places the server has reported for another player's snake that it
    /// hasn't been shown reaching yet.
    /// </summary>
    public class Goal : Shared.Components.Component
    {
        public Queue<(Vector2 position, float orientation)> waypoints { get; } = new();
        public bool waiting { get; set; } = true;
    }
}
