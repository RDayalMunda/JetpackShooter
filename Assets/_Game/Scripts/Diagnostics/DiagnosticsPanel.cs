using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>
    /// Development builds only: one line about the connection, and a button to share the log. The
    /// button is hidden during a match, where it would be in the way.
    /// </summary>
    public class DiagnosticsPanel : MonoBehaviour
    {
        [SerializeField] NetworkSession session;
        [SerializeField] GameObject panel;
        [SerializeField] Text status;
        [SerializeField] Button shareButton;
        [SerializeField] float refreshSeconds = 0.5f;

        string message = "";
        float untilRefresh, messageLeft;
        int frames;

        void Awake()
        {
            bool wanted = LogFile.Path != null;
            panel.SetActive(wanted);
            enabled = wanted;
            shareButton.onClick.AddListener(Share);
        }

        void Share()
        {
            message = LogSharing.Share();
            messageLeft = 5f;
        }

        void Update()
        {
            frames++;
            messageLeft -= Time.unscaledDeltaTime;
            untilRefresh -= Time.unscaledDeltaTime;
            if (untilRefresh > 0f) return;

            float framesPerSecond = frames / (refreshSeconds - untilRefresh);
            untilRefresh = refreshSeconds;
            frames = 0;
            Room room = session.Room;
            bool playing = room.State == RoomState.Match && room.LocalMember.IsReady;
            shareButton.gameObject.SetActive(!playing);
            status.text = messageLeft > 0f ? message : $"{Describe(room)}   {framesPerSecond:0} fps";
        }

        string Describe(Room room)
        {
            if (session.IsConnecting) return "Connecting";
            if (room.State == RoomState.Closed) return "Not connected";
            if (room.IsHost) return $"Host   {room.Members.Count} in room";
            float silent = session.Link != null ? session.Link.SilentSeconds : 0f;
            return $"Joined   {session.RoundTripMilliseconds} ms   last heard {silent:0.0} s ago";
        }
    }
}
