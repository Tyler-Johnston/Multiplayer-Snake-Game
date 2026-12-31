using System.Buffers.Binary;

namespace Shared.Messages
{
    /// <summary>
    /// Reads and writes messages on a network stream. Each message is sent as
    /// its type (2 bytes), body size (4 bytes), then the body.
    /// </summary>
    public static class MessageStream
    {
        private const int HeaderSize = sizeof(UInt16) + sizeof(int);
        // Leaves room for the trail of a very long snake
        private const int MaxBodySize = 256 * 1024;

        public static void Write(Stream stream, Message message)
        {
            byte[] body = message.serialize();
            byte[] data = new byte[HeaderSize + body.Length];
            BinaryPrimitives.WriteUInt16BigEndian(data, (UInt16)message.type);
            BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(sizeof(UInt16)), body.Length);
            body.CopyTo(data, HeaderSize);
            stream.Write(data);
        }

        /// <summary>
        /// Blocks until a whole message has arrived. Throws if the connection
        /// ends or the data isn't one of the accepted messages.
        /// </summary>
        public static Message Read(Stream stream, IReadOnlyDictionary<Type, Func<Message>> accepted)
        {
            byte[] header = new byte[HeaderSize];
            stream.ReadExactly(header);
            var type = (Type)BinaryPrimitives.ReadUInt16BigEndian(header);
            int size = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(sizeof(UInt16)));

            if (!accepted.TryGetValue(type, out var create))
            {
                throw new InvalidDataException($"Unexpected message type {type}");
            }
            if (size < 0 || size > MaxBodySize)
            {
                throw new InvalidDataException($"Invalid message size {size}");
            }

            byte[] body = new byte[size];
            stream.ReadExactly(body);
            Message message = create();
            message.parse(body);
            return message;
        }
    }
}
