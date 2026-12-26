using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Connects this device to others on the same Wi-Fi, as the host of a room or as a guest in
    /// one, and says why when that fails or ends. Playing alone also works like hosting.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public class NetworkSession : MonoBehaviour
    {
        const ushort Port = 7777;
        const string ClosedByHost = "The host closed the room";
        const string RoomFull = "The room is full";
        const string OtherVersion = "The host has a different version of the game";

        [SerializeField] Room room;
        [Tooltip("Carries the shared room and match. The host creates one for everyone.")]
        [SerializeField] NetworkObject linkPrefab;

        readonly Dictionary<ulong, string> arriving = new Dictionary<ulong, string>();
        NetworkManager manager;
        UnityTransport transport;
        Coroutine starting;
        bool leaving, wasInRoom;

        /// <summary>Raised when connecting starts or ends, and when there is a new notice.</summary>
        public event Action Changed;

        public Room Room => room;
        /// <summary>The connection to the others, or null outside a room.</summary>
        public NetworkRoom Link { get; set; }
        public NetworkMatch MatchLink => Link != null ? Link.GetComponent<NetworkMatch>() : null;
        public bool IsConnecting { get; private set; }
        /// <summary>How long a message to the host and back takes.</summary>
        public ulong RoundTripMilliseconds => manager.IsConnectedClient ? transport.GetCurrentRtt(NetworkManager.ServerClientId) : 0;
        /// <summary>Why the last room could not be entered, or ended. Empty when there is nothing to say.</summary>
        public string Notice { get; private set; } = "";

        void Awake()
        {
            manager = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
        }

        void OnDestroy()
        {
            manager.OnClientConnectedCallback -= OnConnected;
            manager.OnClientDisconnectCallback -= OnDisconnected;
        }

        public void ClearNotice() => Say("", IsConnecting);

        public void Host(string playerName) => Begin(StartHosting(playerName));

        /// <summary>Asks the host at this address to let the player in.</summary>
        public void Join(string address, string playerName)
        {
            if (!IPAddress.TryParse(address.Trim(), out IPAddress parsed) || parsed.AddressFamily != AddressFamily.InterNetwork || address.Split('.').Length != 4)
            {
                Say("That is not an IP address. It looks like 192.168.1.5", false);
                return;
            }
            Begin(StartJoining(parsed.ToString(), playerName));
        }

        /// <summary>Leaves the room, or gives up connecting. For the host, this closes the room for everyone.</summary>
        public void Leave()
        {
            if (starting != null) StopCoroutine(starting);
            starting = null;
            leaving = true;
            Debug.Log("Leaving the room");
            if (manager.IsServer)
            {
                foreach (ulong id in new List<ulong>(manager.ConnectedClientsIds))
                    if (id != NetworkManager.ServerClientId) manager.DisconnectClient(id, ClosedByHost);
            }
            if (manager.IsListening) manager.Shutdown();
            Say("", false);
            End();
        }

        void Begin(IEnumerator routine)
        {
            if (IsConnecting || room.State != RoomState.Closed) return;
            Say("", true);
            starting = StartCoroutine(routine);
        }

        /// <summary>The last session may still be shutting down.</summary>
        IEnumerator WaitUntilIdle()
        {
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            leaving = wasInRoom = false;
            arriving.Clear();
        }

        IEnumerator StartHosting(string playerName)
        {
            yield return WaitUntilIdle();
            transport.SetConnectionData("127.0.0.1", Port, "0.0.0.0");
            manager.NetworkConfig.ConnectionData = Greeting(playerName);
            starting = null;
            if (!manager.StartHost())
            {
                Say("Could not open a room. Another game may be hosting on this device", false);
                yield break;
            }
            room.Open(NetworkManager.ServerClientId, playerName);
            Instantiate(linkPrefab).Spawn();
            Debug.Log($"Hosting \"{room.RoomName}\" at {room.Address}");
            Say("", false);
        }

        IEnumerator StartJoining(string address, string playerName)
        {
            yield return WaitUntilIdle();
            Debug.Log($"Joining {address}");
            transport.SetConnectionData(address, Port);
            manager.NetworkConfig.ConnectionData = Greeting(playerName);
            starting = null;
            if (!manager.StartClient()) Say("Could not connect", false);
        }

        static byte[] Greeting(string playerName) => Encoding.UTF8.GetBytes($"{Application.version}\n{playerName}");

        /// <summary>Runs on the host for everyone who wants to come in, the host included.</summary>
        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Approved = request.ClientNetworkId == NetworkManager.ServerClientId;
            if (response.Approved) return;

            string[] greeting = Encoding.UTF8.GetString(request.Payload).Split('\n');
            if (greeting.Length != 2 || greeting[0] != Application.version) response.Reason = OtherVersion;
            else if (room.Members.Count + arriving.Count >= Room.MaxPlayers) response.Reason = RoomFull;
            else
            {
                response.Approved = true;
                arriving[request.ClientNetworkId] = PlayerProfile.Clean(greeting[1]);
            }
            Debug.Log($"Player {request.ClientNetworkId} asks to join: {(response.Approved ? "let in" : response.Reason)}");
        }

        void OnConnected(ulong id)
        {
            if (manager.IsServer)
            {
                if (arriving.Remove(id, out string guest)) room.Add(id, guest);
                return;
            }
            wasInRoom = true;
            Debug.Log($"Joined as player {id}");
            Say("", false);
        }

        void OnDisconnected(ulong id)
        {
            if (manager.IsServer)
            {
                arriving.Remove(id);
                if (leaving || id == NetworkManager.ServerClientId) return;
                Debug.Log($"Player {id} left");
                if (MatchLink != null) MatchLink.RemovePlayer(id);
                room.Remove(id);
                return;
            }
            if (leaving) return;
            Debug.Log($"Disconnected: {manager.DisconnectReason}");
            Say(ReasonForGuest(), false);
            End();
        }

        string ReasonForGuest()
        {
            foreach (string known in new[] { ClosedByHost, RoomFull, OtherVersion })
                if (manager.DisconnectReason != null && manager.DisconnectReason.Contains(known)) return known;
            return wasInRoom ? "Lost connection to the host" : "Could not reach the host. Check that both devices are on the same Wi-Fi";
        }

        void End()
        {
            wasInRoom = false;
            if (room.State != RoomState.Closed) room.Close();
        }

        void Say(string notice, bool connecting)
        {
            Notice = notice;
            IsConnecting = connecting;
            Changed?.Invoke();
        }
    }
}
