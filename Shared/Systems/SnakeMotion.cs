using Microsoft.Xna.Framework;
using Shared.Components;
using Shared.Entities;

namespace Shared.Systems
{
    /// <summary>
    /// How snakes move. The client and server both use this, so the client can
    /// predict exactly what the server will do.
    /// </summary>
    public static class SnakeMotion
    {
        private static readonly Dictionary<Input.Type, float> Directions = new Dictionary<Input.Type, float>
        {
            { Input.Type.TurnRight, 0f },
            { Input.Type.TurnDownRight, MathF.PI / 4 },
            { Input.Type.TurnDown, MathF.PI / 2 },
            { Input.Type.TurnDownLeft, MathF.PI * 3 / 4 },
            { Input.Type.TurnLeft, MathF.PI },
            { Input.Type.TurnUpLeft, MathF.PI * 5 / 4 },
            { Input.Type.TurnUp, MathF.PI * 3 / 2 },
            { Input.Type.TurnUpRight, MathF.PI * 7 / 4 },
        };

        /// <summary>
        /// Faces the snake in a new direction. Returns false if it already faces
        /// that way, or would have to reverse over itself.
        /// </summary>
        public static bool turn(Entity snake, Input.Type input)
        {
            var position = snake.get<Position>();
            if (!Directions.TryGetValue(input, out float direction)
                || MathF.Abs(MathF.Cos(direction - position.orientation)) > 0.999f)
            {
                return false;
            }
            position.orientation = direction;
            return true;
        }

        public static void advance(Entity snake, float milliseconds)
        {
            var position = snake.get<Position>();
            float distance = snake.get<Movement>().moveRate * milliseconds;
            position.position += distance * new Vector2(MathF.Cos(position.orientation), MathF.Sin(position.orientation));
        }

        public static void recordTrail(Entity snake)
        {
            // A little extra, so there is somewhere to grow into
            float maxLength = bodyLength(snake) + snake.get<Size>().size.X;
            snake.get<Trail>().record(snake.get<Position>().position, maxLength);
        }

        /// <summary>
        /// Everything behind the head, ending with the tail.
        /// </summary>
        public static List<(Vector2 position, float orientation)> pieces(Entity snake)
        {
            return snake.get<Trail>().sample(snake.get<Size>().size.X, pieceCount(snake));
        }

        /// <summary>
        /// The distance from the head to the tail.
        /// </summary>
        public static float bodyLength(Entity snake) => pieceCount(snake) * snake.get<Size>().size.X;

        // A tail, plus one segment for each food eaten
        private static int pieceCount(Entity snake) => snake.get<Score>().score + 1;
    }
}
