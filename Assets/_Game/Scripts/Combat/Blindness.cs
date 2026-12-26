using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// How much of a flash grenade a fighter still has in their eyes. Every device works this out
    /// for its own player, because only that device knows exactly where they look.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Blindness : MonoBehaviour
    {
        // The grenade usually lies on the floor, whose edge must not hide it.
        static readonly Vector3 Lift = Vector3.up * 0.2f;

        [Tooltip("Up to this distance the flash has its full strength.")]
        [SerializeField] float fullDistance = 8f;
        [SerializeField] float maxDistance = 30f;
        [Tooltip("Up to this angle from the middle of the view the flash has its full strength.")]
        [SerializeField] float fullAngle = 50f;
        [Tooltip("Whoever looks further away than this is not blinded at all.")]
        [SerializeField] float maxAngle = 110f;
        [Tooltip("How long the strongest flash takes to fade.")]
        [SerializeField] float seconds = 3f;

        PlayerMotor motor;
        float left;

        /// <summary>From 0, seeing normally, to 1, seeing only white. The strongest flash stays at 1 for a moment.</summary>
        public float Amount => Mathf.Clamp01(left * 1.5f);
        public bool CannotSee => Amount > 0.5f;

        void Awake() => motor = GetComponent<PlayerMotor>();

        void Update() => left = Mathf.MoveTowards(left, 0f, Time.deltaTime / seconds);

        public void Clear() => left = 0f;

        /// <summary>A flash grenade goes off here.</summary>
        public void Expose(Vector3 flash)
        {
            Vector3 eye = motor.EyePosition;
            Vector3 toFlash = flash + Lift - eye;
            if (toFlash.magnitude >= maxDistance || Physics.Linecast(eye, flash + Lift, Layers.Walls, QueryTriggerInteraction.Ignore)) return;

            float angle = Vector3.Angle(motor.AimRotation * Vector3.forward, toFlash);
            float strength = Mathf.InverseLerp(maxDistance, fullDistance, toFlash.magnitude) * Mathf.InverseLerp(maxAngle, fullAngle, angle);
            left = Mathf.Max(left, strength);
        }
    }
}
