using Shared.Messages;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace Server
{
    public class MessageQueueServer
    {
        private class Client
        {
            public Client(Socket socket)
            {
                this.socket = socket;
                this.stream = new NetworkStream(socket, ownsSocket: true);
            }

            public readonly Socket socket;
            public readonly NetworkStream stream;
        }

        // A client that can't accept data for this long is dropped
        private const int SendTimeoutMs = 1000;

        private static readonly Dictionary<Shared.Messages.Type, Func<Message>> m_messageCommand = new()
        {
            [Shared.Messages.Type.Join] = () => new Join(),
            [Shared.Messages.Type.Input] = () => new Input(),
            [Shared.Messages.Type.Disconnect] = () => new Disconnect(),
        };

        private volatile bool m_keepRunning = true;
        private Socket? m_listener;
        private int m_nextClientId = 0;
        private readonly ConcurrentDictionary<int, Client> m_clients = new();
        private readonly BlockingCollection<(int clientId, Message message)> m_sendMessages = new();
        private readonly object m_receivedLock = new();
        private Queue<Tuple<int, Message>> m_receivedMessages = new();

        public delegate void ConnectHandler(int clientId);
        private ConnectHandler? m_connectHandler;

        public static MessageQueueServer instance { get; } = new MessageQueueServer();

        /// <summary>
        /// The port being listened on. Useful when initialized with port 0,
        /// which picks any free port.
        /// </summary>
        public int port => ((IPEndPoint)m_listener!.LocalEndPoint!).Port;

        /// <summary>
        /// Starts a thread that accepts connections and one that sends
        /// messages. Each client also gets its own thread for receiving, so one
        /// slow or broken client can't hold up the others.
        /// </summary>
        public bool initialize(ushort port)
        {
            // Accept both IPv6 and IPv4 clients
            m_listener = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = true };
            m_listener.Bind(new IPEndPoint(IPAddress.IPv6Any, port));
            m_listener.Listen(10);

            startThread(acceptClients);
            startThread(sendMessages);

            return true;
        }

        /// <summary>
        /// Gracefully shut things down
        /// </summary>
        public void shutdown()
        {
            m_keepRunning = false;
            m_sendMessages.CompleteAdding();
            m_listener?.Close();
            foreach (var client in m_clients.Values)
            {
                client.stream.Dispose();
            }
        }

        /// <summary>
        /// Queue a message for the sender thread.
        /// </summary>
        public void sendMessage(int clientId, Message message)
        {
            m_sendMessages.Add((clientId, message));
        }

        /// <summary>
        /// Send the message to all connected clients, optionally leaving one out.
        /// </summary>
        public void broadcastMessage(Message message, int? exceptClientId = null)
        {
            foreach (var clientId in m_clients.Keys)
            {
                if (clientId != exceptClientId)
                {
                    sendMessage(clientId, message);
                }
            }
        }

        /// <summary>
        /// Returns the queue of all messages received since the last time
        /// this method was called. A lost connection shows up here as a
        /// Disconnect message.
        /// </summary>
        public Queue<Tuple<int, Message>> getMessages()
        {
            lock (m_receivedLock)
            {
                var previous = m_receivedMessages;
                m_receivedMessages = new Queue<Tuple<int, Message>>();
                return previous;
            }
        }

        /// <summary>
        /// The handler runs on the listener thread, not the game thread.
        /// </summary>
        public void registerConnectHandler(ConnectHandler handler)
        {
            m_connectHandler = handler;
        }

        private static void startThread(Action action)
        {
            new Thread(() => action()) { IsBackground = true }.Start();
        }

        private void acceptClients()
        {
            while (m_keepRunning)
            {
                try
                {
                    Socket socket = m_listener!.Accept();
                    socket.NoDelay = true;
                    socket.SendTimeout = SendTimeoutMs;
                    var client = new Client(socket);
                    int clientId = ++m_nextClientId;
                    m_clients[clientId] = client;
                    Console.WriteLine("Client {0} connected from {1}", clientId, socket.RemoteEndPoint);

                    m_connectHandler?.Invoke(clientId);
                    startThread(() => receiveMessages(clientId, client));
                }
                catch (SocketException e)
                {
                    // One failed connection shouldn't stop the server from accepting others
                    if (m_keepRunning)
                    {
                        Console.WriteLine("Failed to accept a client: {0}", e.Message);
                    }
                }
                catch (ObjectDisposedException)
                {
                    // The listener was closed by shutdown, or the client already left
                }
            }
        }

        private void sendMessages()
        {
            foreach (var (clientId, message) in m_sendMessages.GetConsumingEnumerable())
            {
                if (!m_clients.TryGetValue(clientId, out var client))
                {
                    continue;
                }
                try
                {
                    MessageStream.Write(client.stream, message);
                }
                catch (Exception e) when (e is IOException or ObjectDisposedException)
                {
                    // Closing the stream ends the client's receive thread, which does the cleanup
                    m_clients.TryRemove(clientId, out _);
                    client.stream.Dispose();
                }
            }
        }

        private void receiveMessages(int clientId, Client client)
        {
            try
            {
                Message message;
                do
                {
                    message = MessageStream.Read(client.stream, m_messageCommand);
                    if (message is not Disconnect)
                    {
                        enqueueReceived(clientId, message);
                    }
                } while (message is not Disconnect);
            }
            catch (Exception e)
            {
                // The connection ended or the client sent something invalid. Either
                // way only this client is affected.
                Console.WriteLine("Client {0} dropped: {1}", clientId, e.Message);
            }

            m_clients.TryRemove(clientId, out _);
            client.stream.Dispose();
            // Let the game thread remove the player
            enqueueReceived(clientId, new Disconnect());
        }

        private void enqueueReceived(int clientId, Message message)
        {
            lock (m_receivedLock)
            {
                m_receivedMessages.Enqueue(Tuple.Create(clientId, message));
            }
        }
    }
}
