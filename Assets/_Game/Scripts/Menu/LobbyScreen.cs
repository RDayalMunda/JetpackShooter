using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Shows the room, and lets the host choose the settings and start.</summary>
    public class LobbyScreen : MonoBehaviour
    {
        [SerializeField] Room room;
        [SerializeField] Text roomName, address, playersTitle, status;
        [Tooltip("A row with two texts: name and ready mark. Copied for every player.")]
        [SerializeField] GameObject rowTemplate;
        [SerializeField] Color readyColor = new Color(0.4f, 0.9f, 0.45f);
        [SerializeField] Color waitingColor = new Color(0.7f, 0.78f, 0.88f);

        [Header("Settings")]
        [SerializeField] Stepper minutes;
        [SerializeField] Stepper bots;
        [SerializeField] Stepper difficulty;
        [SerializeField] Button botsToggle;
        [SerializeField] Text botsToggleLabel;

        [Header("Buttons")]
        [SerializeField] Button startButton;
        [SerializeField] Text startLabel;
        [SerializeField] Button leaveButton;

        readonly List<Text[]> rows = new List<Text[]>();
        int shownSeconds;

        void Awake()
        {
            rowTemplate.SetActive(false);
            minutes.Stepped += step => room.Minutes += step;
            bots.Stepped += step => room.BotCount += step;
            difficulty.Stepped += step => room.Difficulty += step;
            botsToggle.onClick.AddListener(() => room.BotsEnabled = !room.BotsEnabled);
            startButton.onClick.AddListener(StartOrCancel);
            leaveButton.onClick.AddListener(room.Close);
        }

        void OnEnable()
        {
            room.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => room.Changed -= Refresh;

        void Update()
        {
            if (room.State == RoomState.Countdown && Mathf.CeilToInt(room.CountdownLeft) != shownSeconds) ShowStatus();
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (room.State == RoomState.Countdown) room.CancelCountdown();
            else if (room.State == RoomState.Lobby) room.Close();
        }

        void StartOrCancel()
        {
            if (room.State == RoomState.Countdown) room.CancelCountdown();
            else room.StartCountdown();
        }

        void Refresh()
        {
            if (room.State == RoomState.Closed) return;

            roomName.text = room.RoomName;
            address.text = room.Address != null ? $"Your IP address: {room.Address}" : "Not connected to Wi-Fi";
            playersTitle.text = $"Players {room.Members.Count}/{Room.MaxPlayers}";
            ShowMembers();

            bool canChange = room.State == RoomState.Lobby;
            minutes.Show($"{room.Minutes} min", canChange && room.Minutes > Room.MinMinutes, canChange && room.Minutes < Room.MaxMinutes);
            bots.gameObject.SetActive(room.BotsEnabled);
            bots.Show(room.BotCount.ToString(), canChange && room.BotCount > 1, canChange && room.BotCount < room.MaxBots);
            difficulty.gameObject.SetActive(room.BotsEnabled);
            difficulty.Show(room.Difficulty.ToString(), canChange && room.Difficulty > BotDifficulty.Easy, canChange && room.Difficulty < BotDifficulty.Hard);
            botsToggle.interactable = canChange;
            botsToggleLabel.text = room.BotsEnabled ? "On" : "Off";

            startButton.interactable = room.State != RoomState.Match;
            startLabel.text = room.State == RoomState.Lobby ? "Start" : "Cancel";
            leaveButton.interactable = canChange;
            ShowStatus();
        }

        void ShowMembers()
        {
            while (rows.Count < room.Members.Count)
                rows.Add(Instantiate(rowTemplate, rowTemplate.transform.parent).GetComponentsInChildren<Text>(true));
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < room.Members.Count;
                rows[i][0].transform.parent.gameObject.SetActive(used);
                if (!used) continue;
                RoomMember member = room.Members[i];
                rows[i][0].text = member.IsHost ? $"{member.Name} (host)" : member.Name;
                rows[i][1].text = member.IsReady ? "Ready" : "Not ready";
                rows[i][1].color = member.IsReady ? readyColor : waitingColor;
            }
        }

        void ShowStatus()
        {
            shownSeconds = Mathf.CeilToInt(room.CountdownLeft);
            status.text = room.State switch
            {
                RoomState.Countdown => $"Match starts in {shownSeconds}",
                RoomState.Match => "Loading the arena",
                _ => room.Members.Count == 1 && !room.BotsEnabled ? "Turn on bots to play alone" : ""
            };
        }
    }
}
