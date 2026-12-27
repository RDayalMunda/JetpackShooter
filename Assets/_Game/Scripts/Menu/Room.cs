using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    public enum RoomState : byte { Closed, Lobby, Countdown, Match }

    public class RoomMember
    {
        /// <summary>Given by the network. The same person gets another one when they come back.</summary>
        public ulong Id;
        public string Name;
        public bool IsHost;
        public bool IsReady;
    }

    /// <summary>
    /// The room players gather in: who is here, what the host chose, and the countdown to the
    /// match. The host's room decides, and the others show a copy. It knows nothing about
    /// screens, scenes or how the copies travel.
    /// </summary>
    public class Room : MonoBehaviour
    {
        public const int MaxPlayers = 8;
        public const int MinMinutes = 1, MaxMinutes = 10, DefaultMinutes = 5;
        const int DefaultBots = 3;

        [SerializeField] float countdownSeconds = 10f;

        readonly List<RoomMember> members = new List<RoomMember>();
        int minutes, botCount;
        bool botsEnabled;
        BotDifficulty difficulty;
        GameMap map;

        /// <summary>Raised when anything about the room changes, except the running countdown.</summary>
        public event Action Changed;

        public RoomState State { get; private set; }
        /// <summary>This device decides about the room.</summary>
        public bool IsHost { get; private set; }
        public string RoomName { get; private set; }
        /// <summary>The address friends can type to join. Null without a network, and for everyone but the host.</summary>
        public string Address { get; private set; }
        public IReadOnlyList<RoomMember> Members => members;
        public RoomMember LocalMember { get; private set; }
        public float CountdownLeft { get; private set; }

        // The host can change the settings until the match has begun.
        public int Minutes { get => minutes; set => Set(ref minutes, Mathf.Clamp(value, MinMinutes, MaxMinutes)); }
        public bool BotsEnabled { get => botsEnabled; set => Set(ref botsEnabled, value && MaxBots > 0); }
        public int BotCount { get => Mathf.Min(botCount, MaxBots); set => Set(ref botCount, Mathf.Clamp(value, 1, Mathf.Max(1, MaxBots))); }
        public BotDifficulty Difficulty
        {
            get => difficulty;
            set => Set(ref difficulty, (BotDifficulty)Mathf.Clamp((int)value, (int)BotDifficulty.Dummy, (int)BotDifficulty.Hard));
        }
        public GameMap Map { get => map; set => Set(ref map, value); }
        public int MaxBots => MaxPlayers - members.Count;
        /// <summary>How many bots the match gets.</summary>
        public int ActiveBots => BotsEnabled ? BotCount : 0;

        void Set<T>(ref T field, T value)
        {
            if (!IsHost || State == RoomState.Match) return;
            field = value;
            Changed?.Invoke();
        }

        /// <summary>Opens a room on this device.</summary>
        public void Open(ulong hostId, string hostName)
        {
            IsHost = true;
            LocalMember = new RoomMember { Id = hostId, Name = hostName, IsHost = true };
            members.Clear();
            members.Add(LocalMember);
            RoomName = $"{hostName}'s room";
            Address = LocalNetwork.FindAddress();
            minutes = DefaultMinutes;
            botCount = DefaultBots;
            botsEnabled = false;
            difficulty = BotDifficulty.Normal;
            map = GameMap.Arena;
            Enter(RoomState.Lobby);
        }

        public void Close()
        {
            members.Clear();
            LocalMember = null;
            IsHost = false;
            Address = null;
            Enter(RoomState.Closed);
        }

        public void Add(ulong id, string memberName)
        {
            members.Add(new RoomMember { Id = id, Name = UniqueName(memberName) });
            if (MaxBots == 0) botsEnabled = false;
            Changed?.Invoke();
        }

        public void Remove(ulong id)
        {
            if (members.RemoveAll(member => member.Id == id) > 0) Changed?.Invoke();
        }

        public RoomMember Find(ulong id) => members.Find(member => member.Id == id);

        public void SetReady(ulong id, bool ready)
        {
            RoomMember member = Find(id);
            // Whoever is in the match cannot take it back.
            if (member == null || member.IsReady == ready || (State == RoomState.Match && !ready)) return;
            member.IsReady = ready;
            Changed?.Invoke();
        }

        /// <summary>A second "Player" becomes "Player 2".</summary>
        string UniqueName(string wanted)
        {
            string name = wanted;
            for (int number = 2; members.Exists(member => member.Name == name); number++)
            {
                string ending = $" {number}";
                int room = PlayerProfile.MaxNameLength - ending.Length;
                name = (wanted.Length > room ? wanted.Substring(0, room) : wanted) + ending;
            }
            return name;
        }

        public void StartCountdown()
        {
            if (!IsHost || State != RoomState.Lobby) return;
            LocalMember.IsReady = true;
            CountdownLeft = countdownSeconds;
            Enter(RoomState.Countdown);
        }

        public void CancelCountdown()
        {
            if (!IsHost || State != RoomState.Countdown) return;
            // The others stay ready. They did not cancel anything.
            LocalMember.IsReady = false;
            Enter(RoomState.Lobby);
        }

        /// <summary>After a match, everyone gets ready again.</summary>
        public void ReturnToLobby()
        {
            foreach (RoomMember member in members) member.IsReady = false;
            Enter(RoomState.Lobby);
        }

        void Update()
        {
            if (State != RoomState.Countdown) return;
            CountdownLeft = Mathf.Max(0f, CountdownLeft - Time.deltaTime);
            if (IsHost && CountdownLeft <= 0f) Enter(RoomState.Match);
        }

        void Enter(RoomState state)
        {
            State = state;
            Changed?.Invoke();
        }

        public RoomSnapshot ToSnapshot()
        {
            var copies = new RoomSnapshot.Member[members.Count];
            for (int i = 0; i < copies.Length; i++)
            {
                RoomMember member = members[i];
                copies[i] = new RoomSnapshot.Member { Id = member.Id, Name = member.Name, IsHost = member.IsHost, IsReady = member.IsReady };
            }
            return new RoomSnapshot
            {
                State = State, RoomName = RoomName, Minutes = Minutes, BotsEnabled = BotsEnabled, BotCount = BotCount,
                Difficulty = Difficulty, Map = Map, CountdownLeft = CountdownLeft, Members = copies
            };
        }

        /// <summary>Makes this room a copy of the host's.</summary>
        public void Show(in RoomSnapshot snapshot, ulong localId)
        {
            IsHost = false;
            RoomName = snapshot.RoomName;
            minutes = snapshot.Minutes;
            botsEnabled = snapshot.BotsEnabled;
            botCount = snapshot.BotCount;
            difficulty = snapshot.Difficulty;
            map = snapshot.Map;
            CountdownLeft = snapshot.CountdownLeft;
            members.Clear();
            foreach (RoomSnapshot.Member copy in snapshot.Members)
                members.Add(new RoomMember { Id = copy.Id, Name = copy.Name, IsHost = copy.IsHost, IsReady = copy.IsReady });
            LocalMember = Find(localId);
            // Not on the host's list yet, so the next copy will be the first one to show.
            if (LocalMember != null) Enter(snapshot.State);
        }
    }
}
