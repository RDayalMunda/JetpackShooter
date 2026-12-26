using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>While this device hosts, answers everyone on the Wi-Fi who asks for rooms.</summary>
    public class RoomBeacon : MonoBehaviour
    {
        [SerializeField] Room room;

        UdpClient socket;
        int roomId;

        void OnEnable() => room.Changed += OnRoomChanged;

        void OnDisable()
        {
            room.Changed -= OnRoomChanged;
            Close();
        }

        void OnRoomChanged()
        {
            bool hosting = room.IsHost && room.State != RoomState.Closed;
            if (hosting && socket == null) Open();
            else if (!hosting && socket != null) Close();
        }

        void Open()
        {
            roomId = Random.Range(int.MinValue, int.MaxValue);
            try
            {
                socket = new UdpClient(new IPEndPoint(IPAddress.Any, RoomMessage.Port));
                WifiBroadcasts.Allow(true);
            }
            catch (SocketException error)
            {
                // Friends can still type the address.
                Debug.LogWarning($"The room will not appear in lists: {error.Message}");
            }
        }

        void Close()
        {
            if (socket == null) return;
            socket.Close();
            socket = null;
            WifiBroadcasts.Allow(false);
        }

        void Update()
        {
            if (socket == null) return;
            try
            {
                while (socket.Available > 0)
                {
                    IPEndPoint sender = null;
                    if (!RoomMessage.IsQuestion(socket.Receive(ref sender))) continue;
                    byte[] answer = new RoomMessage
                    {
                        RoomId = roomId, RoomName = room.RoomName, Version = Application.version,
                        Players = room.Members.Count, InMatch = room.State == RoomState.Match
                    }.ToAnswer();
                    socket.Send(answer, answer.Length, sender);
                }
            }
            catch (SocketException)
            {
                // Someone asked and went away before the answer. That is no problem for the others.
            }
        }
    }
}
