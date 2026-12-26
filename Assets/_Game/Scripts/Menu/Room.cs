using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    public enum RoomState { Closed, Lobby, Countdown, Match }

    public class RoomMember
    {
        public string Name;
        public bool IsHost;
        public bool IsReady;
    }

    /// <summary>
    /// The room players gather in: who is here, what the host chose, and the countdown to the
    /// match. It knows nothing about screens or scenes.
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

        /// <summary>Raised when anything about the room changes, except the running countdown.</summary>
        public event Action Changed;

        public RoomState State { get; private set; }
        public string RoomName { get; private set; }
        /// <summary>The address friends can type to join, or null without a network.</summary>
        public string Address { get; private set; }
        public IReadOnlyList<RoomMember> Members => members;
        public RoomMember LocalMember { get; private set; }
        public float CountdownLeft { get; private set; }

        // Settings can change until the match has begun.
        public int Minutes { get => minutes; set => Set(ref minutes, Mathf.Clamp(value, MinMinutes, MaxMinutes)); }
        public bool BotsEnabled { get => botsEnabled; set => Set(ref botsEnabled, value); }
        public int BotCount { get => Mathf.Min(botCount, MaxBots); set => Set(ref botCount, Mathf.Clamp(value, 1, MaxBots)); }
        public BotDifficulty Difficulty
        {
            get => difficulty;
            set => Set(ref difficulty, (BotDifficulty)Mathf.Clamp((int)value, (int)BotDifficulty.Easy, (int)BotDifficulty.Hard));
        }
        public int MaxBots => MaxPlayers - members.Count;
        /// <summary>How many bots the match gets.</summary>
        public int ActiveBots => BotsEnabled ? BotCount : 0;

        void Set<T>(ref T field, T value)
        {
            if (State == RoomState.Match) return;
            field = value;
            Changed?.Invoke();
        }

        public void Host(string playerName)
        {
            LocalMember = new RoomMember { Name = playerName, IsHost = true };
            members.Clear();
            members.Add(LocalMember);
            RoomName = $"{playerName}'s room";
            Address = LocalNetwork.FindAddress();
            minutes = DefaultMinutes;
            botCount = DefaultBots;
            botsEnabled = false;
            difficulty = BotDifficulty.Normal;
            Enter(RoomState.Lobby);
        }

        public void Close()
        {
            members.Clear();
            LocalMember = null;
            Enter(RoomState.Closed);
        }

        public void StartCountdown()
        {
            if (State != RoomState.Lobby) return;
            LocalMember.IsReady = true;
            CountdownLeft = countdownSeconds;
            Enter(RoomState.Countdown);
        }

        public void CancelCountdown()
        {
            if (State == RoomState.Countdown) ReturnToLobby();
        }

        /// <summary>After a match, or a cancelled countdown, everyone gets ready again.</summary>
        public void ReturnToLobby()
        {
            foreach (RoomMember member in members) member.IsReady = false;
            Enter(RoomState.Lobby);
        }

        void Update()
        {
            if (State != RoomState.Countdown) return;
            CountdownLeft -= Time.deltaTime;
            if (CountdownLeft <= 0f) Enter(RoomState.Match);
        }

        void Enter(RoomState state)
        {
            State = state;
            Changed?.Invoke();
        }
    }
}
