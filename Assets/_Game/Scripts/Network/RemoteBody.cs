using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Moves a fighter who is controlled on another device. It shows them a moment in the past,
    /// between two known positions, so uneven Wi-Fi does not make them jump around.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class RemoteBody : MonoBehaviour
    {
        const int Capacity = 32;

        [Tooltip("How far in the past the fighter is shown. More is smoother, less is fairer.")]
        [SerializeField] float delay = 0.1f;
        [Tooltip("How long it keeps moving straight on when no message arrives.")]
        [SerializeField] float maxGuess = 0.1f;

        readonly Motion[] known = new Motion[Capacity];
        PlayerMotor motor;
        int count;
        float shownTime;

        /// <summary>The newest message, to pass on to others unchanged.</summary>
        public Motion Latest => known[count - 1];
        public bool HasMotion => count > 0;

        void Awake() => motor = GetComponent<PlayerMotor>();

        /// <summary>Begins a new life, wherever the fighter was put.</summary>
        public void Restart()
        {
            count = 0;
            enabled = true;
        }

        public void Add(in Motion motion)
        {
            // Messages can arrive twice or in the wrong order.
            if (count > 0 && motion.Time <= Latest.Time) return;
            if (count == 0) shownTime = motion.Time - delay;
            if (count == Capacity)
            {
                System.Array.Copy(known, 1, known, 0, Capacity - 1);
                count--;
            }
            known[count++] = motion;
        }

        void Update()
        {
            if (count == 0) return;

            float wanted = Latest.Time - delay;
            shownTime += Time.deltaTime;
            float behind = wanted - shownTime;
            shownTime = Mathf.Abs(behind) > 0.4f ? wanted : shownTime + behind * Mathf.Min(1f, 4f * Time.deltaTime);
            motor.Restore(StateAt(shownTime));
        }

        PlayerState StateAt(float time)
        {
            if (time <= known[0].Time) return known[0].ToState();
            for (int i = count - 1; i > 0; i--)
                if (known[i - 1].Time <= time && time < known[i].Time) return Between(known[i - 1], known[i], time);

            PlayerState state = Latest.ToState();
            state.Position += state.Velocity * Mathf.Min(time - Latest.Time, maxGuess);
            return state;
        }

        static PlayerState Between(in Motion from, in Motion to, float time)
        {
            PlayerState a = from.ToState(), b = to.ToState();
            float t = Mathf.InverseLerp(from.Time, to.Time, time);
            b.Position = Vector3.Lerp(a.Position, b.Position, t);
            b.Velocity = Vector3.Lerp(a.Velocity, b.Velocity, t);
            b.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
            b.Pitch = Mathf.LerpAngle(a.Pitch, b.Pitch, t);
            b.Height = Mathf.Lerp(a.Height, b.Height, t);
            return b;
        }
    }
}
