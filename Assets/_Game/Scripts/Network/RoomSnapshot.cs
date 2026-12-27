using Unity.Netcode;

namespace JetpackShooter
{
    /// <summary>Everything about the room, as the host sends it to the others.</summary>
    public struct RoomSnapshot : INetworkSerializable
    {
        public struct Member : INetworkSerializable
        {
            public ulong Id;
            public string Name;
            public bool IsHost, IsReady;

            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            {
                serializer.SerializeValue(ref Id);
                serializer.SerializeValue(ref Name);
                serializer.SerializeValue(ref IsHost);
                serializer.SerializeValue(ref IsReady);
            }
        }

        public RoomState State;
        public string RoomName;
        public int Minutes, BotCount;
        public bool BotsEnabled;
        public BotDifficulty Difficulty;
        public GameMap Map;
        public float CountdownLeft;
        public Member[] Members;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref State);
            serializer.SerializeValue(ref RoomName);
            serializer.SerializeValue(ref Minutes);
            serializer.SerializeValue(ref BotCount);
            serializer.SerializeValue(ref BotsEnabled);
            serializer.SerializeValue(ref Difficulty);
            serializer.SerializeValue(ref Map);
            serializer.SerializeValue(ref CountdownLeft);
            serializer.SerializeValue(ref Members);
        }
    }
}
