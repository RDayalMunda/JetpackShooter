using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Fire under the feet while the jetpack runs, and a glowing streak behind a dash. It only
    /// looks at the movement state, so bots and players on other devices get the same effects.
    /// </summary>
    [RequireComponent(typeof(Fighter), typeof(PlayerMotor))]
    public class MovementEffects : MonoBehaviour
    {
        [Tooltip("The fire under each foot, and the smoke.")]
        [SerializeField] ParticleSystem[] jet;
        [SerializeField] TrailRenderer[] dashStreaks;

        Fighter fighter;
        PlayerMotor motor;

        void Awake()
        {
            fighter = GetComponent<Fighter>();
            motor = GetComponent<PlayerMotor>();
        }

        void OnEnable() => fighter.Spawned += ClearStreaks;
        void OnDisable() => fighter.Spawned -= ClearStreaks;

        /// <summary>Without this, a streak would reach from the last place to the spawn point.</summary>
        void ClearStreaks()
        {
            foreach (TrailRenderer streak in dashStreaks)
            {
                streak.emitting = false;
                streak.Clear();
            }
        }

        void LateUpdate()
        {
            bool active = fighter.IsInPlay && fighter.Combat.Match.IsPlaying;
            bool flying = active && motor.State.JetpackActive;
            foreach (ParticleSystem part in jet)
            {
                if (part.isEmitting == flying) continue;
                if (flying) part.Play(false);
                else part.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }

            bool dashing = active && motor.State.DashLeft > 0f;
            foreach (TrailRenderer streak in dashStreaks) streak.emitting = dashing;
        }
    }
}
