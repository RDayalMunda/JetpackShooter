using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JetpackShooter
{
    /// <summary>
    /// Loads the arena when the room starts a match, and brings the menu back afterwards. The menu
    /// scene stays loaded underneath the whole time.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        [SerializeField] Room room;
        [SerializeField] string arenaScene = "Arena";
        [Tooltip("The menu's camera, lights and screens, hidden during a match.")]
        [SerializeField] GameObject menu;

        Match match;
        Coroutine loading;

        void Awake()
        {
            // Phones default to 30 frames per second.
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
        }

        void OnEnable() => room.Changed += OnRoomChanged;
        void OnDisable() => room.Changed -= OnRoomChanged;

        void OnRoomChanged()
        {
            if (room.State == RoomState.Match && loading == null && match == null) loading = StartCoroutine(PlayMatch());
        }

        IEnumerator PlayMatch()
        {
            yield return SceneManager.LoadSceneAsync(arenaScene, LoadSceneMode.Additive);
            Scene arena = SceneManager.GetSceneByName(arenaScene);
            SceneManager.SetActiveScene(arena); // the arena's sky and lighting apply
            menu.SetActive(false);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            foreach (GameObject root in arena.GetRootGameObjects())
                if (root.TryGetComponent(out match)) break;
            match.Closed += OnMatchClosed;
            match.Quit += OnMatchQuit;
            match.Begin(room.Minutes, room.ActiveBots, room.Difficulty, room.LocalMember.Name);
            loading = null;
        }

        void OnMatchClosed() => StartCoroutine(LeaveArena(false));
        void OnMatchQuit() => StartCoroutine(LeaveArena(true));

        IEnumerator LeaveArena(bool closeRoom)
        {
            match.Closed -= OnMatchClosed;
            match.Quit -= OnMatchQuit;
            menu.SetActive(true);
            SceneManager.SetActiveScene(gameObject.scene);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            yield return SceneManager.UnloadSceneAsync(match.gameObject.scene);
            match = null;

            if (closeRoom) room.Close();
            else room.ReturnToLobby();
        }
    }
}
