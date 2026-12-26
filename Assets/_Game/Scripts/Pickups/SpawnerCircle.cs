using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Offers a gun or grenades for a while. When it is empty, the ring around it fills up
    /// until the next item appears.
    /// </summary>
    public class SpawnerCircle : MonoBehaviour
    {
        const int RingPoints = 49;

        [SerializeField] Match match;
        [SerializeField] PickupField field;
        [SerializeField] LineRenderer ring;
        [SerializeField] float ringRadius = 1.1f;
        [SerializeField] Color readyColor = new Color(0.2f, 0.85f, 1f);
        [SerializeField] Color waitingColor = new Color(1f, 0.6f, 0.15f);
        [SerializeField] float itemSeconds = 60f;
        [SerializeField] float emptySeconds = 15f;

        Pickup item;
        float emptyLeft;
        int shownPoints = -1;

        void Awake()
        {
            ring.useWorldSpace = false;
            ShowRing(1f, readyColor);
        }

        void Update()
        {
            if (!match.IsPlaying || item != null) return;

            emptyLeft -= Time.deltaTime;
            ShowRing(1f - emptyLeft / emptySeconds, waitingColor);
            if (emptyLeft > 0f) return;

            item = field.PlaceMissing(transform.position, itemSeconds);
            item.Removed += OnItemRemoved;
            shownPoints = -1;
            ShowRing(1f, readyColor);
        }

        void OnItemRemoved()
        {
            item = null;
            emptyLeft = emptySeconds;
        }

        void ShowRing(float fraction, Color color)
        {
            int points = Mathf.Clamp(Mathf.CeilToInt(fraction * RingPoints), 0, RingPoints);
            if (points == shownPoints) return;
            shownPoints = points;
            ring.startColor = ring.endColor = color;
            ring.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float angle = i * 2f * Mathf.PI / (RingPoints - 1);
                ring.SetPosition(i, new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * ringRadius);
            }
        }
    }
}
