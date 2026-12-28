using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Lists the rooms on this Wi-Fi, and also takes a typed address.</summary>
    public class JoinScreen : MonoBehaviour
    {
        [SerializeField] NetworkSession session;
        [SerializeField] RoomFinder finder;
        [Tooltip("A button with three texts: room name, players and status. Copied for every room.")]
        [SerializeField] Button rowTemplate;
        [SerializeField] GameObject emptyHint;
        [SerializeField] InputField addressField;
        [SerializeField] Button joinButton;
        [SerializeField] Text joinLabel;
        [SerializeField] Text notice;

        readonly List<Button> rows = new List<Button>();

        void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            joinButton.onClick.AddListener(() => Join(addressField.text));
        }

        void OnEnable()
        {
            finder.enabled = true;
            finder.Changed += Refresh;
            session.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            finder.Changed -= Refresh;
            session.Changed -= Refresh;
            finder.enabled = false;
        }

        void Join(string address) => session.Join(address, PlayerProfile.Name);

        void Refresh()
        {
            while (rows.Count < finder.Rooms.Count)
            {
                int index = rows.Count;
                Button row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.onClick.AddListener(() => Join(finder.Rooms[index].Address));
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < finder.Rooms.Count;
                rows[i].gameObject.SetActive(used);
                if (used) Show(rows[i], finder.Rooms[i].Message);
            }
            emptyHint.SetActive(finder.Rooms.Count == 0);

            joinButton.interactable = !session.IsConnecting;
            joinLabel.text = session.IsConnecting ? "Joining" : "Join by IP";
            notice.text = session.Notice;
        }

        void Show(Button row, in RoomMessage room)
        {
            bool sameVersion = NetworkVersion.CanPlayWith(room.Version);
            bool full = room.Players >= Room.MaxPlayers;
            Text[] texts = row.GetComponentsInChildren<Text>(true);
            texts[0].text = room.RoomName;
            texts[1].text = $"{room.Players}/{Room.MaxPlayers}";
            texts[2].text = !sameVersion ? "Different version"
                : full ? "Full"
                : room.InMatch ? "Match in progress"
                : "In lobby";
            row.interactable = sameVersion && !full && !session.IsConnecting;
        }
    }
}
