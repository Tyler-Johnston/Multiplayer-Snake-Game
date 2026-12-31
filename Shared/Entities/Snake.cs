using Microsoft.Xna.Framework;
using Shared.Components;

namespace Shared.Entities
{
    public class Snake
    {
        public static Entity create(int snakeId, string texture, string name, Vector2 position, float orientation, float size, float moveRate)
        {
            Entity entity = new Entity();

            entity.add(new Name(name));
            entity.add(new SnakeId(snakeId));
            entity.add(new Appearance(texture));
            entity.add(new Score(0));
            entity.add(new KillCount(0));
            entity.add(new Shared.Components.Collision());

            entity.add(new Position(position, orientation));
            entity.add(new Size(new Vector2(size, size)));
            entity.add(new Movement(moveRate));

            // Start stretched out, with the tail right behind the head
            Vector2 facing = new Vector2(MathF.Cos(orientation), MathF.Sin(orientation));
            entity.add(new Trail(new[] { position - facing * size, position }));

            entity.add(new Input(new List<Input.Type>(Enum.GetValues<Input.Type>())));

            return entity;
        }
    }
}
