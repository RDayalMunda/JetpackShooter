using UnityEngine;
using UnityEngine.InputSystem;

namespace JetpackShooter
{
    /// <summary>Turns this computer's keyboard, mouse, gamepad or touchscreen into player commands.</summary>
    public class LocalPlayerInput : MonoBehaviour, IPlayerCommandSource
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] TouchControls touch;
        [Tooltip("Degrees turned per mouse count.")]
        [SerializeField] float mouseSensitivity = 0.1f;
        [Tooltip("Degrees turned per second at full stick.")]
        [SerializeField] float stickSensitivity = 180f;
        [Tooltip("Degrees turned by a drag as long as the screen is high.")]
        [SerializeField] float touchSensitivity = 160f;
        [Tooltip("Part of the recoil left on a touchscreen, where it is harder to correct.")]
        [SerializeField] float touchRecoil = 0.6f;

        // Two presses of jump this close together are a dash. Slower ones are a jump, then the jetpack.
        const float DoublePressSeconds = 0.25f;
        // A stick has to travel further than a key.
        const float DoubleFlickSeconds = 0.4f;

        PlayerCombat combat;
        readonly Kick recoil = new Kick();
        InputActionMap map;
        InputAction move, look, jump, dash, crouch, fire, aim, reload, grenade, switchGrenade, interact, slot1, slot2;
        bool jumpTapped, dashTapped, dashUpTapped, fireTapped, reloadTapped, grenadeTapped, switchGrenadeTapped, interactTapped;
        bool ignoreFireUntilReleased;
        bool swapTapped, usingTouch, blocked;
        int selectedSlot;
        float mouseLook, touchLook;
        float lastJumpPress = float.NegativeInfinity;
        readonly DoubleTap doubleTap = new DoubleTap();
        readonly GyroscopeLook gyroscope = new GyroscopeLook();
        bool dashOnDoubleTap, holdToFire, switchWhenOut;
        EmptyMagazine whenEmpty;
        /// <summary>Where a double tap dashes to. Without one, a dash follows the movement.</summary>
        Vector2? dashDirection;

        public float Yaw { get; set; }
        public float Pitch { get; set; }
        /// <summary>Where the player really looks: the recoil turns the view up for a moment, and the shots with it.</summary>
        public float AimPitch => Mathf.Clamp(Pitch - recoil.Value, -89f, 89f);
        /// <summary>Slows looking around while the view is zoomed in.</summary>
        public float LookScale { get; set; } = 1f;

        /// <summary>
        /// While a menu is open, the player keeps looking the same way but presses nothing, and
        /// the cursor is free.
        /// </summary>
        public bool Blocked
        {
            get => blocked;
            set
            {
                blocked = value;
                ForgetPresses();
                doubleTap.Forget();
                ignoreFireUntilReleased = true; // the click that closes a menu must not fire
                UpdateCursorLock();
            }
        }

        /// <summary>The key or button that interacts, as shown to the player.</summary>
        public string InteractKeyName
        {
            get
            {
                if (usingTouch) return "Tap";
                string group = Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame ? "Gamepad" : "Keyboard&Mouse";
                return interact.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions, group);
            }
        }

        void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            dash = map.FindAction("Dash", true);
            crouch = map.FindAction("Crouch", true);
            fire = map.FindAction("Attack", true);
            aim = map.FindAction("Aim", true);
            reload = map.FindAction("Reload", true);
            grenade = map.FindAction("Grenade", true);
            switchGrenade = map.FindAction("SwitchGrenade", true);
            interact = map.FindAction("Interact", true);
            slot1 = map.FindAction("Previous", true);
            slot2 = map.FindAction("Next", true);
            Yaw = transform.eulerAngles.y;

            ControlSettings.LoadKeys(actions);
            mouseLook = mouseSensitivity * ControlSettings.MouseLook;
            touchLook = touchSensitivity * ControlSettings.TouchLook;
            dashOnDoubleTap = GameOptions.DoubleTapDash;
            holdToFire = GameOptions.HoldToFire;
            whenEmpty = GameOptions.WhenEmpty;
            switchWhenOut = GameOptions.SwitchWhenOut;
        }

        void OnEnable()
        {
            combat.Fired += OnFired;
            map.Enable();
            gyroscope.SwitchOn();
            UpdateCursorLock();
        }

        void OnDisable()
        {
            combat.Fired -= OnFired;
            map.Disable();
            gyroscope.SwitchOff();
            SetCursorLocked(false);
        }

        void OnFired()
        {
            WeaponDefinition weapon = combat.CurrentWeapon;
            // Less while zoomed in, so that the target stays in the scope.
            float strength = (1f + LookScale) * 0.5f * (usingTouch ? touchRecoil : 1f);
            recoil.Add(weapon.viewKick * strength, weapon.RecoilSeconds);
        }

        void Update()
        {
            recoil.Update(Time.deltaTime);
            if (usingTouch != touch.IsActive)
            {
                usingTouch = touch.IsActive;
                UpdateCursorLock();
            }
            if (blocked) return;
            ReadButtons();
            ReadLook();
        }

        void ReadButtons()
        {
            // Remembered so that a tap shorter than one tick still counts.
            if (usingTouch) ReadTouchButtons();
            else UpdateCursor();

            if (jump.WasPressedThisFrame()) PressJump();
            dashTapped |= dash.WasPressedThisFrame();
            if (dashOnDoubleTap) ReadDoubleTap();
            fireTapped |= fire.WasPressedThisFrame() && CanFireWithDevice;
            reloadTapped |= reload.WasPressedThisFrame();
            grenadeTapped |= grenade.WasPressedThisFrame();
            switchGrenadeTapped |= switchGrenade.WasPressedThisFrame();
            interactTapped |= interact.WasPressedThisFrame();
            if (slot1.WasPressedThisFrame()) selectedSlot = 1;
            if (slot2.WasPressedThisFrame()) selectedSlot = 2;
        }

        void ReadDoubleTap()
        {
            Vector2 wanted = MoveInput;
            bool usingStick = (usingTouch && touch.Move != Vector2.zero) || move.activeControl?.device is Gamepad;
            float seconds = usingStick ? DoubleFlickSeconds : DoublePressSeconds;
            if (!doubleTap.Update(wanted, Time.unscaledTime, seconds, out Vector2 direction)) return;
            dashTapped = true;
            // A stick can point anywhere. Among keys, only the one that was tapped counts.
            dashDirection = usingStick ? wanted : direction;
        }

        void ReadTouchButtons()
        {
            if (touch.ConsumeJumpTap()) PressJump();
            dashTapped |= touch.ConsumeDashTap();
            fireTapped |= touch.ConsumeFireTap();
            reloadTapped |= touch.ConsumeReloadTap();
            grenadeTapped |= touch.ConsumeGrenadeTap();
            switchGrenadeTapped |= touch.ConsumeSwitchGrenadeTap();
            interactTapped |= touch.ConsumeInteractTap();
            swapTapped |= touch.ConsumeSwapTap();
        }

        void PressJump()
        {
            jumpTapped = true;
            bool isSecond = Time.unscaledTime - lastJumpPress <= DoublePressSeconds;
            dashUpTapped |= isSecond;
            lastJumpPress = isSecond ? float.NegativeInfinity : Time.unscaledTime;
        }

        void UpdateCursor()
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                SetCursorLocked(true);
                ignoreFireUntilReleased = true; // this click only takes the cursor back
            }
            if (!fire.IsPressed()) ignoreFireUntilReleased = false;
        }

        // On a touchscreen, a finger is also a pointer, so pointer clicks must not fire there.
        bool CanFireWithDevice => !ignoreFireUntilReleased && !(usingTouch && fire.activeControl?.device is Pointer);

        Vector2 MoveInput => usingTouch && touch.Move != Vector2.zero ? touch.Move : move.ReadValue<Vector2>();

        void ReadLook()
        {
            Turn(gyroscope.Read(Time.unscaledDeltaTime));
            if (usingTouch)
            {
                Turn(touch.ConsumeLook() * touchLook);
                return;
            }

            bool usingStick = look.activeControl != null && look.activeControl.device is Gamepad;
            if (!usingStick && Cursor.lockState != CursorLockMode.Locked) return;

            Turn(look.ReadValue<Vector2>() * (usingStick ? stickSensitivity * Time.deltaTime : mouseLook));
        }

        void Turn(Vector2 delta)
        {
            delta *= LookScale;
            Yaw = Mathf.Repeat(Yaw + delta.x, 360f);
            Pitch = Mathf.Clamp(Pitch - delta.y, -89f, 89f);
        }

        public PlayerCommand NextCommand()
        {
            if (blocked) return new PlayerCommand { Yaw = Yaw, Pitch = AimPitch };

            var command = new PlayerCommand
            {
                Move = dashDirection ?? MoveInput,
                Yaw = Yaw,
                Pitch = AimPitch,
                Jump = jump.IsPressed() || jumpTapped || (usingTouch && touch.JumpHeld),
                Dash = dashTapped,
                DashUp = dashUpTapped,
                Crouch = crouch.IsPressed() || (usingTouch && touch.Crouching),
                Fire = (fire.IsPressed() && CanFireWithDevice) || fireTapped || (usingTouch && touch.FireHeld),
                RepeatFire = holdToFire,
                WhenEmpty = whenEmpty,
                SwitchWhenOut = switchWhenOut,
                Reload = reloadTapped,
                ThrowGrenade = grenadeTapped,
                SwitchGrenade = switchGrenadeTapped,
                Interact = interactTapped,
                InteractHeld = interact.IsPressed() || interactTapped || (usingTouch && touch.InteractHeld),
                Aim = aim.IsPressed() || (usingTouch && touch.Aiming),
                SelectSlot = selectedSlot,
                SwapWeapon = swapTapped
            };
            ForgetPresses();
            return command;
        }

        /// <summary>Begins a new life looking this way, without presses left over from the last one.</summary>
        public void StartFacing(float yaw)
        {
            Yaw = yaw;
            Pitch = 0f;
            recoil.Stop();
            ForgetPresses();
            doubleTap.Forget();
            touch.StopAiming();
        }

        void ForgetPresses()
        {
            jumpTapped = dashTapped = dashUpTapped = fireTapped = reloadTapped = grenadeTapped = switchGrenadeTapped = interactTapped = swapTapped = false;
            selectedSlot = 0;
            dashDirection = null;
        }

        void UpdateCursorLock() => SetCursorLocked(!usingTouch && !blocked);

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
