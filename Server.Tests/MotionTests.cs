using Client.Components;
using Client.Systems;
using Microsoft.Xna.Framework;
using Server.Systems;
using Shared.Components;
using Shared.Entities;
using Shared.Systems;

namespace Server.Tests
{
    public class MotionTests
    {
        private static readonly TimeSpan Frame = TimeSpan.FromSeconds(1 / 60.0);

        [Fact]
        public void BodyHasNoGapsHoweverTheSnakeTurns()
        {
            var random = new Random(1);
            var snake = createSnake();
            snake.get<Score>().score = 40;
            for (int i = 0; i < 5000; i++)
            {
                if (random.Next(5) == 0)
                {
                    SnakeMotion.turn(snake, randomInput(random));
                }
                SnakeMotion.advance(snake, 16.67f);
                SnakeMotion.recordTrail(snake);

                Vector2 previous = snake.get<Position>().position;
                foreach (var (position, _) in SnakeMotion.pieces(snake))
                {
                    Assert.True(Vector2.Distance(previous, position) <= 50.1f);
                    previous = position;
                }
            }
        }

        [Fact]
        public void BodyIsEvenlySpacedOnAStraightLine()
        {
            var snake = createSnake();
            snake.get<Score>().score = 3;
            for (int i = 0; i < 200; i++)
            {
                SnakeMotion.advance(snake, 16.67f);
                SnakeMotion.recordTrail(snake);
            }

            var head = snake.get<Position>().position;
            var pieces = SnakeMotion.pieces(snake);
            Assert.Equal(4, pieces.Count);
            for (int i = 0; i < pieces.Count; i++)
            {
                Assert.Equal(head.X - 50 * (i + 1), pieces[i].position.X, 0.1f);
            }
            Assert.Equal(2, snake.get<Trail>().points.Count);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        [InlineData(30)]
        public void PredictionMatchesTheServerDespiteLag(int delayFrames)
        {
            var game = new LaggedGame(delayFrames);
            var random = new Random(2);
            // The server may move the snake itself until the first input gets there
            game.run(120, null);
            for (int i = 0; i < 1000; i++)
            {
                Vector2 before = game.client.get<Position>().position;
                game.run(1, random.Next(20) == 0 ? randomInput(random) : null);
                Assert.Equal(0.2f * 16.667f, Vector2.Distance(before, game.client.get<Position>().position), 0.1f);
            }
        }

        [Fact]
        public void PredictionRecoversAfterThePlayersConnectionFreezes()
        {
            var game = new LaggedGame(3);
            game.run(60, null);
            game.frozen = true;
            game.run(60, null);
            game.frozen = false;
            game.run(60, Shared.Components.Input.Type.TurnDown);
            game.run(60, null);

            Assert.Equal(game.server.get<Position>().orientation, game.client.get<Position>().orientation);
            // The client is ahead by the inputs still on their way
            float ahead = Vector2.Distance(game.server.get<Position>().position, game.client.get<Position>().position);
            Assert.InRange(ahead, 0, 0.2f * 16.667f * 5);
        }

        [Theory]
        [InlineData(1e9f)]
        [InlineData(float.PositiveInfinity)]
        [InlineData(float.NaN)]
        [InlineData(-1000f)]
        public void ClientsCannotMoveFasterThanTimeAllows(float reported)
        {
            var snake = createSnake();
            var movement = new PlayerMovement();
            movement.add(snake);
            float start = snake.get<Position>().position.X;
            for (int i = 0; i < 60; i++)
            {
                movement.move(snake, reported);
                movement.update(Frame);
            }
            float moved = snake.get<Position>().position.X - start;
            // One second, give or take the allowances
            Assert.InRange(moved, 0.2f * 700, 0.2f * 1110);
        }

        [Fact]
        public void OtherSnakesFollowTheReportedPathSmoothly()
        {
            var server = createSnake();
            var shown = createSnake();
            shown.remove<Shared.Components.Input>();
            var interpolation = new Interpolation();
            interpolation.add(shown);
            var waypoints = shown.get<Goal>().waypoints;
            var random = new Random(3);
            void report() => waypoints.Enqueue((server.get<Position>().position, server.get<Position>().orientation));

            var visited = new List<Vector2>();
            for (int i = 0; i < 600; i++)
            {
                if (random.Next(20) == 0 && SnakeMotion.turn(server, randomInput(random)))
                {
                    report();
                }
                SnakeMotion.advance(server, 16.667f);
                visited.Add(server.get<Position>().position);
                if (i % 3 == 0)
                {
                    report();
                }

                Vector2 before = shown.get<Position>().position;
                interpolation.update(Frame);
                Vector2 after = shown.get<Position>().position;
                if (i > 30)
                {
                    Assert.InRange(Vector2.Distance(before, after), 1f, 3.5f);
                }
                Assert.True(visited.Append(before).Min(place => Vector2.Distance(place, after)) < 3.5f, "Left the path");
            }
        }

        private static Entity createSnake()
        {
            return Snake.create(1, "Textures/head", "test", new Vector2(1000, 1000), 0, 50, 0.2f);
        }

        private static Shared.Components.Input.Type randomInput(Random random)
        {
            return (Shared.Components.Input.Type)random.Next(8);
        }

        /// <summary>
        /// A client and server moving the same snake, with messages taking a
        /// number of frames each way.
        /// </summary>
        private class LaggedGame
        {
            public readonly Entity client = createSnake();
            public readonly Entity server = createSnake();
            public bool frozen;
            private readonly int m_delay;
            private readonly Prediction m_prediction = new();
            private readonly PlayerMovement m_movement = new();
            private readonly Queue<(int due, Shared.Messages.Input message)> m_toServer = new();
            private readonly Queue<(int due, uint id, Vector2 position, float orientation)> m_toClient = new();
            private int m_frame;

            public LaggedGame(int delay)
            {
                m_delay = delay;
                m_movement.add(server);
            }

            public void run(int frames, Shared.Components.Input.Type? input)
            {
                for (int i = 0; i < frames; i++, m_frame++)
                {
                    while (m_toClient.Count > 0 && m_toClient.Peek().due <= m_frame)
                    {
                        var update = m_toClient.Dequeue();
                        m_prediction.reconcile(client, update.id, update.position, update.orientation);
                    }
                    var inputs = new List<Shared.Components.Input.Type>();
                    if (input.HasValue)
                    {
                        inputs.Add(input.Value);
                    }
                    m_toServer.Enqueue((m_frame + m_delay, m_prediction.step(client, inputs, Frame)));

                    uint? last = null;
                    while (!frozen && m_toServer.Count > 0 && m_toServer.Peek().due <= m_frame)
                    {
                        var message = m_toServer.Dequeue().message;
                        message.inputs.ForEach(turn => SnakeMotion.turn(server, turn));
                        m_movement.move(server, message.elapsedMs);
                        last = message.messageId;
                    }
                    m_movement.update(Frame);
                    if (last.HasValue)
                    {
                        var position = server.get<Position>();
                        m_toClient.Enqueue((m_frame + m_delay, last.Value, position.position, position.orientation));
                    }
                }
            }
        }
    }
}
