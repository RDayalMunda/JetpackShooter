using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Electricity over the body of a fighter whose jetpack is blocked, and sparks under their feet
    /// when they try to fly. It only looks at the movement state, as <see cref="MovementEffects"/> does.
    /// </summary>
    [RequireComponent(typeof(Fighter), typeof(PlayerMotor))]
    public class JetDrainEffect : MonoBehaviour
    {
        const int Points = 7;

        [Tooltip("Lightning over the body. Empty for the player looking through these eyes.")]
        [SerializeField] LineRenderer[] bolts;
        [Tooltip("Sparks from the body.")]
        [SerializeField] ParticleSystem bodySparks;
        [Tooltip("Sparks where the fire would be.")]
        [SerializeField] ParticleSystem jetSparks;
        [SerializeField] float bodyRadius = 0.36f;
        [Tooltip("How long a bolt keeps its shape.")]
        [SerializeField] float boltSeconds = 0.06f;
        [Tooltip("Part of the time that each bolt is visible.")]
        [SerializeField, Range(0f, 1f)] float visiblePart = 0.65f;

        Fighter fighter;
        PlayerMotor motor;
        float untilNext;

        void Awake()
        {
            fighter = GetComponent<Fighter>();
            motor = GetComponent<PlayerMotor>();
            HideBolts();
        }

        void LateUpdate()
        {
            bool drained = fighter.IsInPlay && fighter.Combat.Match.IsPlaying && motor.State.JetBlockLeft > 0f;
            if (bodySparks != null) Emit(bodySparks, drained);
            Emit(jetSparks, drained && motor.State.JetSputters);

            untilNext -= Time.deltaTime;
            if (!drained) HideBolts();
            else if (untilNext <= 0f)
            {
                untilNext = boltSeconds;
                foreach (LineRenderer bolt in bolts) Strike(bolt);
            }
        }

        static void Emit(ParticleSystem sparks, bool on)
        {
            if (sparks.isEmitting == on) return;
            if (on) sparks.Play(false);
            else sparks.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        void HideBolts()
        {
            foreach (LineRenderer bolt in bolts) bolt.enabled = false;
        }

        /// <summary>Draws a new jagged line around the body.</summary>
        void Strike(LineRenderer bolt)
        {
            bolt.enabled = Random.value < visiblePart;
            if (!bolt.enabled) return;
            float height = motor.State.Height;
            float angle = Random.Range(0f, 360f), turn = Random.Range(-28f, 28f);
            float up = Random.Range(0.1f, height), climb = Random.Range(-0.16f, 0.16f);
            for (int i = 0; i < Points; i++)
            {
                Vector3 outwards = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                bolt.SetPosition(i, outwards * (bodyRadius * Random.Range(0.75f, 1.2f)) + Vector3.up * up);
                angle += turn + Random.Range(-12f, 12f);
                up = Mathf.Clamp(up + climb + Random.Range(-0.09f, 0.09f), 0.05f, height);
            }
        }
    }
}
