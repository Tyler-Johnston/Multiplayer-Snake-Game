using System.Text;

namespace Shared.Messages
{
    public class Join : Message
    {
        public String name = "";
        public Join() : base(Type.Join)
        {

        }

        public Join(String playerName) : base(Type.Join)
        {
            this.name = playerName;
        }

        /// <summary>
        /// In this case, the message type is all we need, so just sending a single
        /// byte of empty data as the message body.
        /// </summary>
        public override byte[] serialize()
        {
            List<byte> data = new List<byte>();
            data.AddRange(base.serialize());
            byte[] nameBytes = Encoding.UTF8.GetBytes(name);
            data.AddRange(BitConverter.GetBytes(nameBytes.Length));
            data.AddRange(nameBytes);
            return data.ToArray();
        }

        public override int parse(byte[] data)
        {
            int offset = base.parse(data);
            int nameSize = BitConverter.ToInt32(data, offset);
            offset += sizeof(Int32);
            name = Encoding.UTF8.GetString(data, offset, nameSize);
            offset += nameSize;
            return offset;
        }
    }
}
