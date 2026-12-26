using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Restores full health to whoever passes through it, then stays away for a while.</summary>
    public class HealthPack : MonoBehaviour
    {
        [SerializeField] Match match;
        [Tooltip("Turns slowly, and is hidden while the pack is away.")]
        [SerializeField] Transform display;
        [SerializeField] float awaySeconds = 30f;
        [SerializeField] float reach = 1.1f;
        [SerializeField] float turnSpeed = 70f;

        /// <summary>Seconds until it is back.</summary>
        public float AwayLeft { get; private set; }
        public bool IsAvailable => AwayLeft <= 0f;

        void Update()
        {
            if (!match.IsPlaying) return;
            if (!IsAvailable)
            {
                StayAway(AwayLeft - Time.deltaTime);
                return;
            }

            display.Rotate(0f, turnSpeed * Time.deltaTime, 0f);
            if (!match.Decides) return;
            foreach (Fighter fighter in match.Fighters)
            {
                if (!fighter.IsInPlay || !fighter.IsHurt || !Touches(fighter.ChestPosition)) continue;
                match.ReportPackTaken(this, fighter);
                Heal(fighter);
                return;
            }
        }

        public void Heal(Fighter fighter)
        {
            fighter.Health.ResetToFull();
            StayAway(awaySeconds);
        }

        public void StayAway(float seconds)
        {
            AwayLeft = seconds;
            display.gameObject.SetActive(IsAvailable);
        }

        bool Touches(Vector3 chest)
        {
            Vector3 gap = chest - display.position;
            if (Mathf.Abs(gap.y) > 1.5f) return false;
            gap.y = 0f;
            return gap.sqrMagnitude <= reach * reach;
        }
    }
}
