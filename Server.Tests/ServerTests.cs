using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using Microsoft.Xna.Framework;
using Shared;
using Shared.Components;
using Shared.Entities;
using Shared.Messages;
using Shared.Systems;
using Input = Shared.Messages.Input;
using MessageType = Shared.Messages.Type;

namespace Server.Tests
{
    /// <summary>
    /// Runs the real server over local sockets. The game is updated from the test
    /// itself, so anything that would crash the server fails the test.
    /// </summary>
    public class ServerTests : IDisposable
    {
        private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(16);

        private readonly GameModel m_model = new GameModel();
        private readonly List<Player> m_players = new List<Player>();

        static ServerTests()
        {
            MessageQueueServer.instance.initialize(0);
        }

        public ServerTests()
        {
            m_model.initialize();
        }

        public void Dispose()
        {
            m_players.ForEach(p => p.Dispose());
        }

        [Fact]
        public void QuittingBeforeJoiningIsHarmless()
        {
            connect().send(new Disconnect());
            runFor(200);
            joinNewPlayer("after");
        }

        [Fact]
        public void InputForMissingEntityIsIgnored()
        {
            var player = joinNewPlayer("late");
            player.send(turn(999999));
            runFor(200);
            joinNewPlayer("after");
        }

        [Fact]
        public void PlayersCannotSteerOtherSnakes()
        {
            var victim = joinNewPlayer("victim");
            var attacker = joinNewPlayer("attack");
            var head = m_model.entities[victim.headId];
            float before = head.get<Position>().orientation;

            attacker.send(turn(victim.headId));
            runFor(200);
            Assert.Equal(before, head.get<Position>().orientation);

            victim.send(turn(victim.headId));
            runUntil(() => head.get<Position>().orientation != before);
        }

        [Theory]
        [InlineData(new byte[] { 0, 99, 0, 0, 0, 1, 0 })]                  // unknown type
        [InlineData(new byte[] { 0, 5, 0x7f, 0xff, 0xff, 0xff })]          // enormous size
        [InlineData(new byte[] { 0, 5, 0xff, 0xff, 0xff, 0xff })]          // negative size
        [InlineData(new byte[] { 0, 4, 0, 0, 0, 5, 0, 0xff, 0xff, 0, 0 })] // name longer than the message
        public void InvalidDataOnlyDropsItsSender(byte[] data)
        {
            var bad = connect();
            bad.stream.Write(data);
            runUntil(() => bad.closed);
            joinNewPlayer("after");
        }

        [Fact]
        public void StalledClientDoesNotBlockOthers()
        {
            connect().stream.Write(new byte[] { 0 });
            runFor(100);
            joinNewPlayer("after");
        }

        [Fact]
        public void MessageSplitAcrossPacketsIsRead()
        {
            var buffer = new MemoryStream();
            MessageStream.Write(buffer, new Join("split"));
            var player = connect();
            foreach (byte b in buffer.ToArray())
            {
                player.stream.WriteByte(b);
                runFor(5);
            }
            runUntil(() => player.joined);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DroppedPlayersSnakeIsRemoved(bool reset)
        {
            var player = joinNewPlayer("gone");
            int snakeId = m_model.entities[player.headId].get<SnakeId>().id;
            if (reset)
            {
                player.socket.LingerState = new LingerOption(true, 0);
            }
            player.Dispose();
            runUntil(() => !m_model.entities.Values.Any(e => e.contains<SnakeId>() && e.get<SnakeId>().id == snakeId));
        }

        [Fact]
        public void JoiningTwiceCreatesOneSnake()
        {
            var player = joinNewPlayer("twice");
            player.send(new Join("twice"));
            runFor(200);
            Assert.Equal(1, m_model.entities.Values.Count(e => e.contains<Score>()));
        }

        [Theory]
        [InlineData("Tyler", "Tyler")]
        [InlineData("\u00e9\u86c7", "Player")]
        [InlineData("a\nbcdefghijklmnop", "abcdefghijkl")]
        public void NamesAreLimitedToWhatClientsCanDraw(string sent, string expected)
        {
            var player = joinNewPlayer(sent);
            Assert.Equal(expected, m_model.entities[player.headId].get<Name>().name);
        }

        [Fact]
        public void PlayerCanRejoinAfterDying()
        {
            var player = joinNewPlayer("again");
            uint first = player.headId;
            m_model.entities[first].get<Position>().position = new Vector2(1, 1000);
            runUntil(() => !m_model.entities.ContainsKey(first));

            player.send(new Join("again"));
            runUntil(() => player.headId != first && m_model.entities.ContainsKey(player.headId));
            runUntil(() => player.removed.Contains(first));
        }

        [Fact]
        public void HittingTwoSegmentsIsOneDeathAndOneKill()
        {
            var model = new GameModel();
            var victim = addSnake(model, 1, 0, new Vector2(1000, 900), new Vector2(1000, 1000));
            // Its two pieces are at x = 975 and 1025, both touching the victim's head
            var killer = addSnake(model, 2, 1, new Vector2(1100, 1000), new Vector2(925, 1000));

            model.update(Tick);

            Assert.False(model.entities.ContainsKey(victim.id));
            Assert.Equal(1, killer.get<KillCount>().killCount);
        }

        [Fact]
        public void SnakesCanKillEachOtherInTheSameTick()
        {
            var model = new GameModel();
            var first = addSnake(model, 1, 0, new Vector2(600, 500), new Vector2(500, 500));
            var second = addSnake(model, 2, 0, new Vector2(450, 540), new Vector2(550, 540));

            model.update(Tick);

            Assert.False(model.entities.ContainsKey(first.id));
            Assert.False(model.entities.ContainsKey(second.id));
        }

        [Fact]
        public void EatingMakesTheSnakeLonger()
        {
            var model = new GameModel();
            var snake = addSnake(model, 1, 0, new Vector2(400, 500), new Vector2(500, 500));
            int before = SnakeMotion.pieces(snake).Count;
            model.addFood(new Vector2(500, 500), 30);

            model.update(Tick);

            Assert.Equal(1, snake.get<Score>().score);
            Assert.Equal(before + 1, SnakeMotion.pieces(snake).Count);
        }

        [Fact]
        public void SnakesSpawnWithRoomToMove()
        {
            var model = new GameModel();
            var other = addSnake(model, 1, 30, new Vector2(500, 1125), new Vector2(1900, 1125));
            for (int i = 0; i < 200; i++)
            {
                var (position, orientation) = model.findSpawn();
                float toWall = orientation == 0 ? Arena.Size - position.X : position.X;
                Assert.True(toWall >= Arena.Size / 2 - 1, $"Facing a wall {toWall} away");
                Assert.InRange(position.Y, 400, Arena.Size - 400);
                Assert.All(SnakeMotion.pieces(other), piece => Assert.True(Vector2.Distance(piece.position, position) > 100));
            }
        }

        private static Entity addSnake(GameModel model, int snakeId, int score, params Vector2[] trail)
        {
            var snake = Snake.create(snakeId, "Textures/head", "test", trail[^1], 0, 50, 0);
            snake.get<Score>().score = score;
            snake.remove<Trail>();
            snake.add(new Trail(trail));
            model.addEntity(snake);
            return snake;
        }

        private static Input turn(uint entityId)
        {
            return new Input(entityId, new List<Shared.Components.Input.Type> { Shared.Components.Input.Type.TurnUp }, 16);
        }

        private Player connect()
        {
            var player = new Player(MessageQueueServer.instance.port);
            m_players.Add(player);
            return player;
        }

        private Player joinNewPlayer(string name)
        {
            var player = connect();
            player.send(new Join(name));
            runUntil(() => player.joined);
            // Keep snakes still, so none reaches a wall while a test is running
            foreach (var entity in m_model.entities.Values.Where(e => e.contains<Movement>()).ToList())
            {
                entity.remove<Movement>();
                entity.add(new Movement(0f));
            }
            return player;
        }

        private void runFor(int milliseconds)
        {
            var timer = Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < milliseconds)
            {
                m_model.update(Tick);
                Thread.Sleep(1);
            }
        }

        private void runUntil(Func<bool> condition)
        {
            var timer = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.True(timer.ElapsedMilliseconds < 5000, "Timed out");
                m_model.update(Tick);
                Thread.Sleep(1);
            }
        }

        /// <summary>
        /// A minimal client that remembers the snake the server gave it.
        /// </summary>
        private class Player : IDisposable
        {
            private static readonly Dictionary<MessageType, Func<Message>> Accepted = new()
            {
                [MessageType.ConnectAck] = () => new ConnectAck(),
                [MessageType.NewEntity] = () => new NewEntity(),
                [MessageType.UpdateEntity] = () => new UpdateEntity(),
                [MessageType.RemoveEntity] = () => new RemoveEntity(),
            };

            private readonly TcpClient m_client;
            public volatile bool joined;
            public volatile bool closed;
            public volatile uint headId;
            public readonly ConcurrentBag<uint> removed = new();

            public Player(int port)
            {
                m_client = new TcpClient("localhost", port);
                stream = m_client.GetStream();
                new Thread(receive) { IsBackground = true }.Start();
            }

            public NetworkStream stream { get; }
            public Socket socket => m_client.Client;

            public void send(Message message) => MessageStream.Write(stream, message);

            private void receive()
            {
                try
                {
                    while (true)
                    {
                        // Only the player's own snake is sent with an input component
                        switch (MessageStream.Read(stream, Accepted))
                        {
                            case NewEntity { hasInput: true } head:
                                headId = head.id;
                                joined = true;
                                break;
                            case RemoveEntity remove:
                                removed.Add(remove.id);
                                break;
                        }
                    }
                }
                catch (Exception e) when (e is IOException or ObjectDisposedException)
                {
                    closed = true;
                }
            }

            public void Dispose() => m_client.Dispose();
        }
    }
}
