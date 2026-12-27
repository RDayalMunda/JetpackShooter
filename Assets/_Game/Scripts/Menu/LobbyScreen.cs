using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Shows the room. The host chooses the settings and starts, and the others get ready.</summary>
    public class LobbyScreen : MonoBehaviour
    {
        [SerializeField] Room room;
        [SerializeField] NetworkSession session;
        [SerializeField] Text roomName, address, playersTitle, status;
        [Tooltip("A row with two texts: name and ready mark. Copied for every player.")]
        [SerializeField] GameObject rowTemplate;
        [SerializeField] Color readyColor = new Color(0.4f, 0.9f, 0.45f);
        [SerializeField] Color waitingColor = new Color(0.7f, 0.78f, 0.88f);

        [Header("Settings")]
        [SerializeField] Dropdown map;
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
            map.ClearOptions();
            map.AddOptions(new List<string>(GameMaps.Names));
            map.onValueChanged.AddListener(choice => room.Map = (GameMap)choice);
            minutes.Stepped += step => room.Minutes += step;
            bots.Stepped += step => room.BotCount += step;
            difficulty.Stepped += step => room.Difficulty += step;
            botsToggle.onClick.AddListener(() => room.BotsEnabled = !room.BotsEnabled);
            startButton.onClick.AddListener(PressMain);
            leaveButton.onClick.AddListener(session.Leave);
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
            if (room.IsHost && room.State == RoomState.Countdown) room.CancelCountdown();
            else if (CanLeave) session.Leave();
        }

        /// <summary>A host who has started a match waits for it. A guest can always go.</summary>
        bool CanLeave => !room.IsHost || room.State == RoomState.Lobby;

        void PressMain()
        {
            if (!room.IsHost) session.Link.SetReady(!room.LocalMember.IsReady);
            else if (room.State == RoomState.Countdown) room.CancelCountdown();
            else room.StartCountdown();
        }

        void Refresh()
        {
            if (room.State == RoomState.Closed) return;

            roomName.text = room.RoomName;
            address.text = !room.IsHost ? "The host chooses the settings"
                : room.Address != null ? $"Your IP address: {room.Address}"
                : "Not connected to Wi-Fi";
            playersTitle.text = $"Players {room.Members.Count}/{Room.MaxPlayers}";
            ShowMembers();

            bool canChange = room.IsHost && room.State == RoomState.Lobby;
            map.SetValueWithoutNotify((int)room.Map);
            map.interactable = canChange;
            if (!canChange) map.Hide();
            minutes.Show($"{room.Minutes} min", canChange && room.Minutes > Room.MinMinutes, canChange && room.Minutes < Room.MaxMinutes);
            bots.gameObject.SetActive(room.BotsEnabled);
            bots.Show(room.BotCount.ToString(), canChange && room.BotCount > 1, canChange && room.BotCount < room.MaxBots);
            difficulty.gameObject.SetActive(room.BotsEnabled);
            difficulty.Show(room.Difficulty.ToString(), canChange && room.Difficulty > BotDifficulty.Dummy, canChange && room.Difficulty < BotDifficulty.Hard);
            botsToggle.interactable = canChange && room.MaxBots > 0;
            botsToggleLabel.text = room.BotsEnabled ? "On" : "Off";

            bool isReady = room.LocalMember.IsReady;
            startButton.interactable = room.State != RoomState.Match || !isReady;
            startLabel.text = room.IsHost ? (room.State == RoomState.Lobby ? "Start" : "Cancel")
                : room.State == RoomState.Match ? "Enter match"
                : isReady ? "Not ready"
                : "Ready";
            leaveButton.interactable = CanLeave;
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
                RoomState.Match => room.LocalMember.IsReady ? "Loading the arena" : "The match is running",
                _ => !room.IsHost ? "Waiting for the host to start"
                    : room.Members.Count == 1 && !room.BotsEnabled ? "Turn on bots to play alone" : ""
            };
        }
    }
}
