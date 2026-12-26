using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Tells a guest that the host has gone quiet. It goes away when the host is back.</summary>
    public class ConnectionNotice : MonoBehaviour
    {
        [SerializeField] NetworkSession session;
        [SerializeField] GameObject panel;
        [SerializeField] float quietSeconds = 2f;

        void Update()
        {
            bool quiet = session.Room.State != RoomState.Closed && session.Link != null && session.Link.SilentSeconds > quietSeconds;
            if (panel.activeSelf != quiet) panel.SetActive(quiet);
        }
    }
}
