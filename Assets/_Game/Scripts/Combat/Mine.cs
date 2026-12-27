using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Sticks to the first surface it meets. Once armed, it goes off when anyone comes near, even
    /// its owner. Any bullet sets it off too. It lies there until then, even after its owner has died.
    /// </summary>
    public class Mine : Grenade
    {
        const float LowestHeight = -30f;

        [Header("Mine")]
        [Tooltip("Seconds on the surface before it notices anyone.")]
        [SerializeField] float armSeconds = 3f;
        [SerializeField] float triggerDistance = 2f;
        [Tooltip("How far its middle is from the surface.")]
        [SerializeField] float stickHeight = 0.05f;
        [Tooltip("Blinks slowly while it arms, then fast.")]
        [SerializeField] GameObject lamp;
        [SerializeField] float armingBlinkSeconds = 1f, armedBlinkSeconds = 0.25f;

        float stuckFor;

        public bool IsStuck { get; private set; }
        public bool IsArmed => IsStuck && stuckFor >= armSeconds;
        // Its upward direction points away from the surface, which may be a wall or a ceiling.
        protected override Vector3 BlastCenter => transform.position + (IsStuck ? transform.up : Vector3.up) * 0.2f;

        public override void Launch(Fighter thrower, PrefabPool prefabPool, byte number, Vector3 velocity)
        {
            base.Launch(thrower, prefabPool, number, velocity);
            IsStuck = false;
            stuckFor = 0f;
            lamp.SetActive(true);
        }

        protected override void OnCollisionEnter(Collision collision)
        {
            if (IsStuck) return;
            ContactPoint contact = collision.GetContact(0);
            StickAt(contact.point + contact.normal * stickHeight, Quaternion.FromToRotation(Vector3.up, contact.normal));
            if (Decides) Owner.Combat.Match.ReportStuck(this);
        }

        /// <summary>The host's place counts, so the others move their mine there.</summary>
        public void StickAt(Vector3 position, Quaternion rotation)
        {
            IsStuck = true;
            Body.isKinematic = true;
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        protected override void Wait()
        {
            if (!IsStuck)
            {
                if (transform.position.y < LowestHeight) Vanish();
                return;
            }

            stuckFor += Time.deltaTime;
            float blink = IsArmed ? armedBlinkSeconds : armingBlinkSeconds;
            lamp.SetActive(Mathf.Repeat(stuckFor, blink) < blink * 0.5f);
            if (IsArmed && Decides && NoticesSomeone()) Explode();
        }

        bool NoticesSomeone()
        {
            Match match = Owner.Combat.Match;
            if (!match.IsPlaying) return false;
            foreach (Fighter fighter in match.Fighters)
            {
                if (!fighter.IsInPlay || fighter.IsProtected) continue;
                if (Vector3.Distance(transform.position, fighter.ClosestPoint(transform.position)) <= triggerDistance && Reaches(fighter)) return true;
            }
            return false;
        }

        /// <summary>Only walls protect from it, not other fighters. Whoever sets it off is always reached.</summary>
        protected override bool Reaches(Fighter fighter) =>
            !Physics.Linecast(BlastCenter, fighter.ChestPosition, Layers.Walls, QueryTriggerInteraction.Ignore);
    }
}
