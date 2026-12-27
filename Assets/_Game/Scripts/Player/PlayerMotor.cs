using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Moves one player. Holds no input and no camera code: call <see cref="Simulate"/> with a
    /// command and a fixed time step.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Ground")]
        [SerializeField] float walkSpeed = 2.94f;
        [SerializeField] float crouchSpeed = 1.47f;
        [Tooltip("Part of the speed left while aiming, on the ground and in the air.")]
        [SerializeField, Range(0f, 1f)] float aimSpeedFactor = 0.55f;
        [SerializeField] float groundAcceleration = 80f;

        [Header("Air")]
        [SerializeField] float gravity = 22f;
        [SerializeField] float jumpSpeed = 8f;
        [SerializeField] float airSpeed = 3.78f;
        [SerializeField] float airAcceleration = 12f;
        [SerializeField] float maxFallSpeed = 30f;

        [Header("Jetpack (hold jump in the air)")]
        [SerializeField] float jetpackAcceleration = 40f;
        [SerializeField] float jetpackMaxRiseSpeed = 8f;
        [Tooltip("Seconds of thrust in a full tank.")]
        [SerializeField] float maxFuel = 2.5f;
        [Tooltip("Seconds of thrust regained per second on the ground.")]
        [SerializeField] float groundRefuelRate = 0.83f;
        [Tooltip("Seconds of thrust regained per second in the air.")]
        [SerializeField] float airRefuelRate = 0.17f;
        [Tooltip("Seconds after flying or dashing before the tank fills again.")]
        [SerializeField] float refuelDelay = 3f;
        [Tooltip("How long jump must stay held after a jump before the jetpack fires.")]
        [SerializeField] float jetpackDelayAfterJump = 0.2f;

        [Header("Dash")]
        [SerializeField] float dashSpeed = 18f;
        [SerializeField] float dashSeconds = 0.2f;
        [Tooltip("Part of a full tank that one dash uses.")]
        [SerializeField, Range(0f, 1f)] float dashFuelCost = 0.25f;
        [Tooltip("Seconds after a dash before the next one can start.")]
        [SerializeField] float dashCooldown = 0.5f;

        [Header("Body")]
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float crouchTransitionSpeed = 6f;
        [Tooltip("Distance from the top of the body down to the eyes.")]
        [SerializeField] float eyeOffset = 0.15f;

        const float GroundStickSpeed = 6f;

        CharacterController controller;
        PlayerState state;

        public PlayerState State => state;
        public float EyeOffset => eyeOffset;
        /// <summary>How much lower than standing the head is, in meters.</summary>
        public float CrouchDrop => standHeight - state.Height;
        public Vector3 EyePosition => state.Position + Vector3.up * (state.Height - eyeOffset);
        public Quaternion AimRotation => Quaternion.Euler(state.Pitch, state.Yaw, 0f);
        /// <summary>The tank stays full, except after a jet blocker. For testing.</summary>
        public bool UnlimitedFuel { get; set; }
        public float FuelFraction => maxFuel > 0f ? state.Fuel / maxFuel : 0f;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Teleport(transform.position, transform.eulerAngles.y);
        }

        /// <summary>Puts the player at a place with a full tank and no speed.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            Restore(new PlayerState
            {
                Position = position,
                Yaw = yaw,
                Height = standHeight,
                Fuel = maxFuel
            });
        }

        /// <summary>Overwrites the movement state, for example with one sent by a server.</summary>
        public void Restore(PlayerState newState)
        {
            state = newState;
            // A CharacterController ignores transform changes while it is enabled.
            controller.enabled = false;
            transform.SetPositionAndRotation(state.Position, Quaternion.Euler(0f, state.Yaw, 0f));
            ApplyHeight();
            controller.enabled = true;
        }

        /// <summary>Empties the tank and keeps it empty. Another hit starts the time again. Zero seconds end it with a full tank.</summary>
        public void BlockJet(float seconds)
        {
            state.Fuel = seconds > 0f ? 0f : maxFuel;
            state.JetBlockLeft = seconds;
            state.RefuelDelay = 0f; // it fills again as soon as the time is over
        }

        public void Simulate(in PlayerCommand command, float dt)
        {
            state.Yaw = command.Yaw;
            state.Pitch = command.Pitch;
            transform.rotation = Quaternion.Euler(0f, state.Yaw, 0f);

            UpdateCrouch(command.Crouch, dt);
            state.JetBlockLeft = Mathf.Max(0f, state.JetBlockLeft - dt);
            if (UnlimitedFuel && state.JetBlockLeft <= 0f) state.Fuel = maxFuel;
            state.DashCooldown = Mathf.Max(0f, state.DashCooldown - dt);
            if (command.DashUp) TryDash(Vector3.up);
            else if (command.Dash) TryDash(DashDirection(command.Move));

            if (state.DashLeft > 0f)
            {
                Dash(command, dt);
            }
            else
            {
                UpdateHorizontal(command.Move, command.Aim, dt);
                UpdateVertical(command.Jump, dt);
                Move(dt);
            }

            state.JumpHeld = command.Jump;
        }

        void UpdateCrouch(bool wantsCrouch, float dt)
        {
            state.Crouching = wantsCrouch || (state.Crouching && !HasRoomToStand());
            float target = state.Crouching ? crouchHeight : standHeight;
            state.Height = Mathf.MoveTowards(state.Height, target, crouchTransitionSpeed * dt);
            ApplyHeight();
        }

        /// <summary>Where the player moves, tilted by where they look. Without moving, where they look.</summary>
        Vector3 DashDirection(Vector2 move)
        {
            Vector3 input = move.sqrMagnitude > 0.01f ? new Vector3(move.x, 0f, move.y).normalized : Vector3.forward;
            Vector3 direction = AimRotation * input;
            if (!state.Grounded || direction.y > 0f) return direction;
            // Looking down must not waste the dash on the floor.
            return transform.rotation * input;
        }

        void TryDash(Vector3 direction)
        {
            float cost = maxFuel * dashFuelCost;
            if (state.DashLeft > 0f || state.DashCooldown > 0f || state.Fuel < cost) return;
            state.Fuel -= cost;
            state.DashVelocity = direction * dashSpeed;
            state.DashLeft = dashSeconds;
            state.DashCooldown = dashSeconds + dashCooldown;
        }

        /// <summary>A dash sets the speed by itself. Nothing adds to it, and nothing of it is left afterwards.</summary>
        void Dash(in PlayerCommand command, float dt)
        {
            state.JetpackActive = state.JetSputters = false;
            state.RefuelDelay = refuelDelay;
            state.Velocity = state.DashVelocity;
            // Follows the ground down a ramp.
            if (state.Grounded && state.DashVelocity.y <= 0f) state.Velocity.y = -GroundStickSpeed;
            Move(dt);

            state.DashLeft -= dt;
            if (state.DashLeft > 0.5f * dt) return;
            state.DashLeft = 0f;
            state.Velocity = WantedVelocity(command.Move, command.Aim);
        }

        /// <summary>The horizontal speed that the movement keys ask for.</summary>
        Vector3 WantedVelocity(Vector2 move, bool aiming)
        {
            Vector2 input = Vector2.ClampMagnitude(move, 1f);
            float speed = !state.Grounded ? airSpeed : state.Crouching ? crouchSpeed : walkSpeed;
            if (aiming) speed *= aimSpeedFactor;
            return transform.rotation * new Vector3(input.x, 0f, input.y) * speed;
        }

        void UpdateHorizontal(Vector2 move, bool aiming, float dt)
        {
            float acceleration = state.Grounded ? groundAcceleration : airAcceleration;

            Vector3 target = WantedVelocity(move, aiming);
            Vector3 current = new Vector3(state.Velocity.x, 0f, state.Velocity.z);
            // In the air, letting go of the keys keeps most of the momentum.
            if (!state.Grounded && move == Vector2.zero) acceleration *= 0.25f;

            Vector3 next = Vector3.MoveTowards(current, target, acceleration * dt);
            state.Velocity.x = next.x;
            state.Velocity.z = next.z;
        }

        void UpdateVertical(bool jump, float dt)
        {
            bool jumpPressed = jump && !state.JumpHeld;
            state.JetpackDelay = Mathf.Max(0f, state.JetpackDelay - dt);

            if (state.Grounded && jumpPressed)
            {
                state.Velocity.y = jumpSpeed;
                state.Grounded = false;
                state.JetpackDelay = jetpackDelayAfterJump;
            }
            else if (state.Grounded)
            {
                // Keeps the player pressed to ramps when walking down them.
                state.Velocity.y = -GroundStickSpeed;
            }

            // Starting needs a little fuel, so an empty tank does not flicker on and off.
            bool canFire = state.JetpackActive ? state.Fuel > 0f : state.Fuel >= maxFuel * 0.1f;
            state.JetpackActive = !state.Grounded && jump && state.JetpackDelay <= 0f && canFire;
            state.JetSputters = !state.Grounded && jump && state.JetpackDelay <= 0f && state.JetBlockLeft > 0f;

            if (state.JetpackActive)
            {
                state.Fuel = Mathf.Max(0f, state.Fuel - dt);
                state.RefuelDelay = refuelDelay;
                if (state.Velocity.y < jetpackMaxRiseSpeed)
                {
                    float rise = state.Velocity.y + (jetpackAcceleration - gravity) * dt;
                    state.Velocity.y = Mathf.Min(rise, jetpackMaxRiseSpeed);
                }
                return;
            }

            Refuel(dt);

            if (!state.Grounded) state.Velocity.y = Mathf.Max(state.Velocity.y - gravity * dt, -maxFallSpeed);
        }

        void Refuel(float dt)
        {
            if (state.JetBlockLeft > 0f) return;
            if (state.RefuelDelay > 0f) state.RefuelDelay -= dt;
            else state.Fuel = Mathf.Min(maxFuel, state.Fuel + (state.Grounded ? groundRefuelRate : airRefuelRate) * dt);
        }

        void Move(float dt)
        {
            bool wasGrounded = state.Grounded;
            CollisionFlags hit = controller.Move(state.Velocity * dt);

            state.Grounded = (hit & CollisionFlags.Below) != 0 && state.Velocity.y <= 0f;
            if (wasGrounded && !state.Grounded && state.Velocity.y < 0f) state.Velocity.y = 0f; // walked off a ledge
            if ((hit & CollisionFlags.Above) != 0 && state.Velocity.y > 0f) state.Velocity.y = 0f;
            state.Position = transform.position;
        }

        void ApplyHeight()
        {
            controller.height = state.Height;
            controller.center = new Vector3(0f, state.Height * 0.5f, 0f);
        }

        bool HasRoomToStand()
        {
            float radius = controller.radius * 0.95f;
            Vector3 top = transform.position + Vector3.up * (state.Height - controller.radius);
            float distance = standHeight - state.Height + 0.05f;
            return !Sight.SphereCast(top, radius, Vector3.up, distance, transform, out _);
        }
    }
}
