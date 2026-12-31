using Shared.Messages;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;

namespace Client
{
    public class MessageQueueClient
    {
        private static MessageQueueClient m_instance;
        private Socket m_socketServer;
        private NetworkStream m_stream;

        private readonly BlockingCollection<Message> m_sendMessages = new BlockingCollection<Message>();

        private Queue<Message> m_receivedMessages = new Queue<Message>();
        private readonly object m_receivedLock = new object();

        private static readonly Dictionary<Shared.Messages.Type, Func<Message>> m_messageCommand = new Dictionary<Shared.Messages.Type, Func<Message>>
        {
            [Shared.Messages.Type.ConnectAck] = () => new ConnectAck(),
            [Shared.Messages.Type.NewEntity] = () => new NewEntity(),
            [Shared.Messages.Type.UpdateEntity] = () => new UpdateEntity(),
            [Shared.Messages.Type.RemoveEntity] = () => new RemoveEntity(),
        };

        public static MessageQueueClient instance
        {
            get
            {
                if (m_instance == null)
                {
                    m_instance = new MessageQueueClient();
                }
                return m_instance;
            }
        }

        /// <summary>
        /// Connect, then create two threads for the message queue:
        ///  1. Listen for incoming messages
        ///  2. Sending messages
        /// </summary>
        public bool initialize(string address, ushort port)
        {
            m_socketServer = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

            try
            {
                m_socketServer.Connect(address, port);
                m_stream = new NetworkStream(m_socketServer, ownsSocket: true);
                initializeSender();
                initializeReceiver();
            }
            catch (SocketException)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Gracefully shutdown the network connection and related activities
        /// </summary>
        public void shutdown()
        {
            // Closing the connection also ends the receiver thread
            m_sendMessages.CompleteAdding();
            m_socketServer?.Close();
            m_instance = null;
        }

        /// <summary>
        /// Queue a message for the sender thread.
        /// </summary>
        public void sendMessage(Message message)
        {
            m_sendMessages.Add(message);
        }

        /// <summary>
        /// Returns the queue of all messages received since the last time
        /// this method was called.
        /// </summary>
        public Queue<Message> getMessages()
        {
            lock (m_receivedLock)
            {
                Queue<Message> previous = m_receivedMessages;
                m_receivedMessages = new Queue<Message>();
                return previous;
            }
        }

        /// <summary>
        /// Prepares the message queue for sending of messages.  As messages
        /// are added to the queue of messages to send, the thread created
        /// in this method sends them as soon as it can.
        /// </summary>
        private void initializeSender()
        {
            startThread(() =>
            {
                foreach (var message in m_sendMessages.GetConsumingEnumerable())
                {
                    MessageStream.Write(m_stream, message);
                }
            });
        }

        /// <summary>
        /// Sets up a thread that reads messages from the server and adds them
        /// to the queue of received messages.
        /// </summary>
        private void initializeReceiver()
        {
            startThread(() =>
            {
                while (true)
                {
                    Message message = MessageStream.Read(m_stream, m_messageCommand);
                    lock (m_receivedLock)
                    {
                        m_receivedMessages.Enqueue(message);
                    }
                }
            });
        }

        /// <summary>
        /// Runs the action on a background thread until the connection ends.
        /// </summary>
        private static void startThread(Action action)
        {
            new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception e) when (e is IOException || e is ObjectDisposedException)
                {
                    Console.WriteLine("Connection to the server ended: {0}", e.Message);
                }
            })
            { IsBackground = true }.Start();
        }
    }
}
