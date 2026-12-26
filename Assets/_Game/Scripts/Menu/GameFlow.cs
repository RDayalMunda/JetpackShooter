using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JetpackShooter
{
    /// <summary>
    /// Shows the arena while this player takes part in a match, and the menu otherwise. The menu
    /// scene stays loaded underneath the whole time.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        [SerializeField] Room room;
        [SerializeField] NetworkSession session;
        [SerializeField] string arenaScene = "Arena";
        [Tooltip("The menu's camera, lights and screens, hidden during a match.")]
        [SerializeField] GameObject menu;

        Match match;
        Coroutine switching;

        /// <summary>Someone who is not ready stays in the lobby, and can still come in later.</summary>
        bool WantsArena => room.State == RoomState.Match && room.LocalMember.IsReady;

        void Awake()
        {
            // Phones default to 30 frames per second.
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
        }

        void OnEnable() => room.Changed += OnRoomChanged;
        void OnDisable() => room.Changed -= OnRoomChanged;

        void OnRoomChanged()
        {
            // The host's phone has to stay awake in the lobby too, or the others lose it.
            Debug.Log($"Room is {room.State} with {room.Members.Count} players");
            Screen.sleepTimeout = room.State != RoomState.Closed ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            if (switching == null && WantsArena != (match != null)) switching = StartCoroutine(Switch());
        }

        /// <summary>The room can change again while a scene loads, so it goes on until they agree.</summary>
        IEnumerator Switch()
        {
            while (WantsArena != (match != null))
            {
                if (WantsArena) yield return EnterArena();
                else yield return LeaveArena();
            }
            switching = null;
        }

        IEnumerator EnterArena()
        {
            yield return SceneManager.LoadSceneAsync(arenaScene, LoadSceneMode.Additive);
            Scene arena = SceneManager.GetSceneByName(arenaScene);
            SceneManager.SetActiveScene(arena); // the arena's sky and lighting apply
            menu.SetActive(false);
            foreach (GameObject root in arena.GetRootGameObjects())
                if (root.TryGetComponent(out match)) break;
            match.Closed += room.ReturnToLobby;
            match.Quit += session.Leave;

            NetworkMatch link = session.MatchLink;
            if (link == null || !WantsArena) yield break; // the room is gone already
            if (room.IsHost)
            {
                match.Begin(link, room.Minutes, room.ActiveBots, room.Difficulty, room.LocalMember.Name);
                link.Open(match);
            }
            else
            {
                link.Enter(match);
            }
        }

        IEnumerator LeaveArena()
        {
            match.Closed -= room.ReturnToLobby;
            match.Quit -= session.Leave;
            if (session.MatchLink != null) session.MatchLink.Close();
            menu.SetActive(true);
            SceneManager.SetActiveScene(gameObject.scene);
            yield return SceneManager.UnloadSceneAsync(match.gameObject.scene);
            match = null;
        }
    }
}
