using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace JetpackShooter
{
    public class FoundRoom
    {
        public RoomMessage Message;
        public string Address;
        public float LastSeen;
    }

    /// <summary>While enabled, asks the Wi-Fi every second who is hosting.</summary>
    public class RoomFinder : MonoBehaviour
    {
        [SerializeField] float askEverySeconds = 1f;
        [Tooltip("A room that has not answered for this long is gone.")]
        [SerializeField] float forgetSeconds = 3.5f;

        readonly List<FoundRoom> rooms = new List<FoundRoom>();
        UdpClient socket;
        float untilAsk;

        public event Action Changed;
        public IReadOnlyList<FoundRoom> Rooms => rooms;

        void OnEnable()
        {
            rooms.Clear();
            untilAsk = 0f;
            try
            {
                socket = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
            }
            catch (SocketException error)
            {
                Debug.LogWarning($"Could not look for rooms: {error.Message}");
            }
        }

        void OnDisable()
        {
            socket?.Close();
            socket = null;
        }

        void Update()
        {
            if (socket == null) return;
            untilAsk -= Time.unscaledDeltaTime;
            if (untilAsk <= 0f)
            {
                untilAsk = askEverySeconds;
                Ask();
            }
            Listen();
            if (rooms.RemoveAll(room => Time.unscaledTime - room.LastSeen > forgetSeconds) > 0) Changed?.Invoke();
        }

        void Ask()
        {
            byte[] question = RoomMessage.Ask();
            foreach (IPAddress target in LocalNetwork.FindBroadcastAddresses())
            {
                try
                {
                    socket.Send(question, question.Length, new IPEndPoint(target, RoomMessage.Port));
                }
                catch (SocketException)
                {
                    // This network cannot be reached now, for example with Wi-Fi off. It asks again in a second.
                }
            }
        }

        void Listen()
        {
            try
            {
                while (socket.Available > 0)
                {
                    IPEndPoint sender = null;
                    if (RoomMessage.TryReadAnswer(socket.Receive(ref sender), out RoomMessage message)) Remember(message, sender.Address.ToString());
                }
            }
            catch (SocketException) { }
        }

        void Remember(RoomMessage message, string address)
        {
            FoundRoom room = rooms.Find(known => known.Message.RoomId == message.RoomId);
            if (room == null)
            {
                rooms.Add(room = new FoundRoom { Address = address });
                Debug.Log($"Found \"{message.RoomName}\" at {address}, version {message.Version}");
            }
            room.Message = message;
            room.LastSeen = Time.unscaledTime;
            Changed?.Invoke();
        }
    }
}
