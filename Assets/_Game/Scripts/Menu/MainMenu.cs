using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>The first screen: the player's name, and the way to a local game.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] Room room;
        [SerializeField] GameObject homePanel, localGamePanel, lobbyPanel;
        [SerializeField] InputField nameField;
        [SerializeField] Button localGameButton, hostButton, backButton;

        void Awake()
        {
            nameField.characterLimit = PlayerProfile.MaxNameLength;
            nameField.onEndEdit.AddListener(SaveName);
            localGameButton.onClick.AddListener(() => Show(localGamePanel));
            backButton.onClick.AddListener(() => Show(homePanel));
            hostButton.onClick.AddListener(() => room.Host(PlayerProfile.Name));
        }

        void OnEnable()
        {
            room.Changed += OnRoomChanged;
            nameField.text = PlayerProfile.Name;
            OnRoomChanged();
        }

        void OnDisable() => room.Changed -= OnRoomChanged;

        void Update()
        {
            // The Back button of an Android phone arrives as Escape.
            bool back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (back && localGamePanel.activeSelf) Show(homePanel);
        }

        void SaveName(string typed)
        {
            PlayerProfile.Name = typed;
            nameField.text = PlayerProfile.Name;
        }

        void OnRoomChanged()
        {
            if (room.State != RoomState.Closed) Show(lobbyPanel);
            else if (lobbyPanel.activeSelf || !localGamePanel.activeSelf) Show(homePanel);
        }

        void Show(GameObject panel)
        {
            homePanel.SetActive(panel == homePanel);
            localGamePanel.SetActive(panel == localGamePanel);
            lobbyPanel.SetActive(panel == lobbyPanel);
        }
    }
}
