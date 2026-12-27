using UnityEngine;
using UnityEngine.InputSystem;

namespace JetpackShooter
{
    /// <summary>
    /// The on-screen controls. They are always shown on phones. On a computer they appear when its
    /// touchscreen is touched, and hide when the keyboard or mouse is used.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [SerializeField] GameObject layout;
        [SerializeField] TouchStick moveStick;
        [SerializeField] TouchLookArea lookArea;
        [SerializeField] TouchButton fire, leftFire, jump, dash, crouch, reload, grenade, switchGrenade, swapWeapon, aim, interact, pause;

        bool crouching, aiming;

        public bool IsActive { get; private set; }
        public Vector2 Move => moveStick.Value;
        public bool FireHeld => fire.IsHeld || leftFire.IsHeld;
        public bool JumpHeld => jump.IsHeld;
        public bool Crouching => crouching;
        public bool Aiming => aiming;
        public bool InteractHeld => interact.IsHeld;

        // The Device class also answers "yes" in the Editor's Simulator view.
        static bool IsPhone => UnityEngine.Device.Application.isMobilePlatform;

        void Awake()
        {
            dash.gameObject.SetActive(GameOptions.DashButton);
            SetActive(IsPhone);
        }

        void Update()
        {
            if (!IsPhone)
            {
                if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) SetActive(true);
                else if (UsedKeyboardOrMouse()) SetActive(false);
            }

            if (IsActive && crouch.ConsumeTap()) SetCrouching(!crouching);
            if (IsActive && aim.ConsumeTap()) SetAiming(!aiming);
        }

        public Vector2 ConsumeLook() => lookArea.ConsumeDrag();
        public bool ConsumeFireTap() => fire.ConsumeTap() | leftFire.ConsumeTap(); // both are always asked
        public bool ConsumeJumpTap() => jump.ConsumeTap();
        public bool ConsumeDashTap() => dash.ConsumeTap();
        public bool ConsumeReloadTap() => reload.ConsumeTap();
        public bool ConsumeGrenadeTap() => grenade.ConsumeTap();
        public bool ConsumeSwitchGrenadeTap() => switchGrenade.ConsumeTap();
        public bool ConsumeSwapTap() => swapWeapon.ConsumeTap();
        public bool ConsumePauseTap() => pause.ConsumeTap();
        public bool ConsumeInteractTap() => interact.ConsumeTap();

        static bool UsedKeyboardOrMouse()
        {
            return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }

        void SetActive(bool active)
        {
            IsActive = active;
            layout.SetActive(active);
            if (active) return;
            SetCrouching(false);
            SetAiming(false);
        }

        public void StopAiming() => SetAiming(false);

        void SetAiming(bool value)
        {
            aiming = value;
            aim.Highlighted = value;
        }

        void SetCrouching(bool value)
        {
            crouching = value;
            crouch.Highlighted = value;
        }
    }
}
