using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>The first screens: the player's name, and the ways into a room and out of the game.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] Room room;
        [SerializeField] NetworkSession session;
        [SerializeField] GameObject homePanel, localGamePanel, joinPanel, lobbyPanel, settingsPanel, gameOptionsPanel, modsPanel;
        [SerializeField] ControlsScreen controls;
        [SerializeField] InputField nameField;
        [SerializeField] Button localGameButton, settingsButton, exitButton, hostButton, joinButton, backButton, joinBackButton;
        [SerializeField] Button controlsButton, gameOptionsButton, settingsBackButton, controlsBackButton, gameOptionsBackButton;
        [Tooltip("Takes the place of the character button when there are mods.")]
        [SerializeField] Button modsButton;
        [SerializeField] Button modsBackButton;
        [SerializeField] GameObject characterButton;
        [Tooltip("Why the last room ended, or could not be opened.")]
        [SerializeField] Text homeNotice, localGameNotice;
        [Tooltip("The character mod in use, or why it could not be loaded.")]
        [SerializeField] Text characterNotice;

        void Awake()
        {
            nameField.characterLimit = PlayerProfile.MaxNameLength;
            nameField.onEndEdit.AddListener(SaveName);
            localGameButton.onClick.AddListener(() => Open(localGamePanel));
            controlsButton.onClick.AddListener(() => Open(controls.gameObject));
            controlsBackButton.onClick.AddListener(() => Open(settingsPanel));
            settingsButton.onClick.AddListener(() => Open(settingsPanel));
            settingsBackButton.onClick.AddListener(() => Open(homePanel));
            gameOptionsButton.onClick.AddListener(() => Open(gameOptionsPanel));
            gameOptionsBackButton.onClick.AddListener(() => Open(settingsPanel));
            modsButton.onClick.AddListener(() => Open(modsPanel));
            modsBackButton.onClick.AddListener(() => Open(homePanel));
            exitButton.onClick.AddListener(Exit);
            hostButton.onClick.AddListener(() => session.Host(PlayerProfile.Name));
            joinButton.onClick.AddListener(() => Open(joinPanel));
            backButton.onClick.AddListener(() => Open(homePanel));
            joinBackButton.onClick.AddListener(LeaveJoin);
        }

        void OnEnable()
        {
            room.Changed += OnRoomChanged;
            session.Changed += ShowNotice;
            nameField.text = PlayerProfile.Name;
            OnRoomChanged();
            ShowNotice();
        }

        void OnDisable()
        {
            room.Changed -= OnRoomChanged;
            session.Changed -= ShowNotice;
        }

        void Update()
        {
            // The Back button of an Android phone arrives as Escape.
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (joinPanel.activeSelf) LeaveJoin();
            else if (controls.gameObject.activeSelf)
            {
                if (!controls.GoBack()) Open(settingsPanel);
            }
            else if (gameOptionsPanel.activeSelf) Open(settingsPanel);
            else if (localGamePanel.activeSelf || settingsPanel.activeSelf || modsPanel.activeSelf) Open(homePanel);
        }

        void SaveName(string typed)
        {
            PlayerProfile.Name = typed;
            nameField.text = PlayerProfile.Name;
        }

        void OnRoomChanged()
        {
            if (room.State != RoomState.Closed) Show(lobbyPanel);
            else if (lobbyPanel.activeSelf || !IsBeforeLobby) Show(homePanel);
        }

        /// <summary>One of the screens that a player can be on without a room, besides the first one.</summary>
        bool IsBeforeLobby => localGamePanel.activeSelf || joinPanel.activeSelf || settingsPanel.activeSelf
            || gameOptionsPanel.activeSelf || modsPanel.activeSelf || controls.gameObject.activeSelf;

        void ShowNotice()
        {
            homeNotice.text = localGameNotice.text = session.Notice;
        }

        void LeaveJoin()
        {
            if (session.IsConnecting) session.Leave();
            Open(localGamePanel);
        }

        /// <summary>Going somewhere else means the last notice has been read.</summary>
        void Open(GameObject panel)
        {
            session.ClearNotice();
            Show(panel);
        }

        void Show(GameObject panel)
        {
            if (panel == homePanel) ShowMods();
            homePanel.SetActive(panel == homePanel);
            localGamePanel.SetActive(panel == localGamePanel);
            joinPanel.SetActive(panel == joinPanel);
            lobbyPanel.SetActive(panel == lobbyPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            gameOptionsPanel.SetActive(panel == gameOptionsPanel);
            modsPanel.SetActive(panel == modsPanel);
            controls.gameObject.SetActive(panel == controls.gameObject);
        }

        void ShowMods()
        {
            bool any = ModFolder.With(CharacterMod.FileName).Count > 0;
            modsButton.gameObject.SetActive(any);
            characterButton.SetActive(!any);
            characterNotice.text = CharacterMod.Notice;
        }

        static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}
