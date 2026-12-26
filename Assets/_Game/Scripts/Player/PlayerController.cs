using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Runs the motor at a fixed tick rate, smooths the camera between ticks, and kills a
    /// player who falls out of the arena.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerController : MonoBehaviour
    {
        public const float TickInterval = 1f / 60f;
        const int MaxTicksPerFrame = 8;

        [Tooltip("Leave empty for characters nobody looks through, such as bots.")]
        [SerializeField] Transform cameraPivot;
        [SerializeField] float fallLimit = -30f;

        PlayerMotor motor;
        PlayerCombat combat;
        PlayerInteraction interaction;
        Health health;
        LocalPlayerInput localInput;
        PlayerState previous;
        float accumulator;

        /// <summary>Where commands come from. Defaults to local input; a bot or the network can replace it.</summary>
        public IPlayerCommandSource CommandSource { get; set; }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            combat = GetComponent<PlayerCombat>();
            interaction = GetComponent<PlayerInteraction>();
            health = GetComponent<Health>();
            localInput = GetComponent<LocalPlayerInput>();
            CommandSource = localInput;
        }

        void Start() => previous = motor.State;

        void Update()
        {
            accumulator = Mathf.Min(accumulator + Time.deltaTime, TickInterval * MaxTicksPerFrame);
            // Dying switches this component off in the middle of a frame.
            while (accumulator >= TickInterval && CommandSource != null && enabled)
            {
                accumulator -= TickInterval;
                previous = motor.State;
                PlayerCommand command = CommandSource.NextCommand();
                if (combat != null) command.Aim &= combat.CanAim;
                motor.Simulate(command, TickInterval);
                if (combat != null) combat.Simulate(command, TickInterval);
                if (interaction != null) interaction.Simulate(command, TickInterval);
                if (motor.State.Position.y < fallLimit) health.Kill();
            }
        }

        void LateUpdate()
        {
            if (cameraPivot == null) return;

            PlayerState current = motor.State;
            float t = Mathf.Clamp01(accumulator / TickInterval);
            Vector3 feet = Vector3.Lerp(previous.Position, current.Position, t);
            float height = Mathf.Lerp(previous.Height, current.Height, t);

            // Looking around uses the newest input, so aiming never waits for a tick.
            bool isLocal = localInput != null && ReferenceEquals(CommandSource, localInput);
            float yaw = isLocal ? localInput.Yaw : current.Yaw;
            float pitch = isLocal ? localInput.Pitch : current.Pitch;

            cameraPivot.SetPositionAndRotation(
                feet + Vector3.up * (height - motor.EyeOffset),
                Quaternion.Euler(pitch, yaw, 0f));
        }

        /// <summary>Moves the player somewhere else at once, looking the way the place faces.</summary>
        public void PlaceAt(Transform place)
        {
            motor.Teleport(place.position, place.eulerAngles.y);
            previous = motor.State;
            accumulator = 0f;
            if (localInput != null) localInput.StartFacing(place.eulerAngles.y);
        }
    }
}
