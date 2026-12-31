using System.Diagnostics;
using System.Net.Sockets;
using Microsoft.Xna.Framework;
using Shared.Components;
using Shared.Entities;
using Shared.Messages;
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
        public void HittingTwoSegmentsIsOneDeathAndOneKill()
        {
            var model = new GameModel();
            var victim = addHead(model, 1, 1000, 1000);
            var killer = addHead(model, 2, 1500, 1500);
            model.addEntity(Shared.Entities.Segment.createSegment(2, "Textures/body", new Vector2(980, 1000), 50, 0f));
            model.addEntity(Shared.Entities.Segment.createSegment(2, "Textures/body", new Vector2(1020, 1000), 50, 0f));

            model.update(Tick);

            Assert.False(model.entities.ContainsKey(victim.id));
            Assert.Equal(1, killer.get<KillCount>().killCount);
        }

        [Fact]
        public void SnakesCanKillEachOtherInTheSameTick()
        {
            var model = new GameModel();
            var first = addHead(model, 1, 500, 500);
            var second = addHead(model, 2, 1500, 1500);
            model.addEntity(Shared.Entities.Segment.createSegment(1, "Textures/body", new Vector2(1500, 1500), 50, 0f));
            model.addEntity(Shared.Entities.Segment.createSegment(2, "Textures/body", new Vector2(500, 500), 50, 0f));

            model.update(Tick);

            Assert.False(model.entities.ContainsKey(first.id));
            Assert.False(model.entities.ContainsKey(second.id));
        }

        private static Entity addHead(GameModel model, int snakeId, float x, float y)
        {
            var head = Snake.createHead(snakeId, "Textures/head", "test", new Vector2(x, y), 50, 0f, 0, 0);
            model.addEntity(head);
            return head;
        }

        private static Input turn(uint entityId)
        {
            return new Input(entityId, new List<Shared.Components.Input.Type> { Shared.Components.Input.Type.TurnUp }, Tick);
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
            public uint headId;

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
                        if (MessageStream.Read(stream, Accepted) is NewEntity { hasInput: true } head)
                        {
                            headId = head.id;
                            joined = true;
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
