using System.IO;
using System.Text;

namespace JetpackShooter
{
    /// <summary>What devices say to each other on the Wi-Fi before they are connected.</summary>
    public struct RoomMessage
    {
        public const int Port = 47777;
        const uint Signature = 0x4A505348; // so that other programs' messages are not mistaken for ours
        const byte Question = 1, Answer = 2;

        /// <summary>Different for every opened room, because one host can answer from several addresses.</summary>
        public int RoomId;
        public string RoomName, Version;
        public int Players;
        public bool InMatch;

        public static byte[] Ask()
        {
            return Write(writer => writer.Write(Question));
        }

        public byte[] ToAnswer()
        {
            RoomMessage self = this;
            return Write(writer =>
            {
                writer.Write(Answer);
                writer.Write(self.RoomId);
                writer.Write(self.RoomName);
                writer.Write(self.Version);
                writer.Write((byte)self.Players);
                writer.Write(self.InMatch);
            });
        }

        static byte[] Write(System.Action<BinaryWriter> content)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(Signature);
            content(writer);
            writer.Flush();
            return stream.ToArray();
        }

        public static bool IsQuestion(byte[] data) => TryRead(data, Question, out _);
        public static bool TryReadAnswer(byte[] data, out RoomMessage message) => TryRead(data, Answer, out message);

        static bool TryRead(byte[] data, byte kind, out RoomMessage message)
        {
            message = default;
            try
            {
                using var reader = new BinaryReader(new MemoryStream(data), Encoding.UTF8);
                if (reader.ReadUInt32() != Signature || reader.ReadByte() != kind) return false;
                if (kind == Question) return true;
                message.RoomId = reader.ReadInt32();
                message.RoomName = PlayerProfile.CleanLine(reader.ReadString(), 40);
                message.Version = reader.ReadString();
                message.Players = reader.ReadByte();
                message.InMatch = reader.ReadBoolean();
                return true;
            }
            catch (IOException)
            {
                return false; // cut short
            }
        }
    }
}
