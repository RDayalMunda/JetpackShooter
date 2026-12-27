using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>The menu's screen for how the game reacts to the player's input. Options that this device cannot use are hidden.</summary>
    public class GameOptionsScreen : MonoBehaviour
    {
        const float MinLook = 0.2f, MaxLook = 3f, LookStep = 0.1f;

        // In the order of the buttons.
        static readonly EmptyMagazine[] EmptyChoices = { EmptyMagazine.Reload, EmptyMagazine.SwitchGun, EmptyMagazine.Nothing };

        [SerializeField] OptionSwitch doubleTapDash, dashButton, holdToFire, switchWhenOut, gyroscope;
        [SerializeField] OptionChoice whenEmpty;
        [SerializeField] Stepper gyroscopeLook;
        [SerializeField] Button resetButton;
        [Tooltip("Hidden without a touchscreen.")]
        [SerializeField] GameObject dashButtonRow;
        [Tooltip("Hidden when the device has no gyroscope.")]
        [SerializeField] GameObject gyroscopeRow;
        [Tooltip("Also hidden while the gyroscope is off.")]
        [SerializeField] GameObject gyroscopeLookRow;

        static bool HasGyroscope => UnityEngine.InputSystem.Gyroscope.current != null;
        static bool HasTouchscreen => UnityEngine.Device.Application.isMobilePlatform || Touchscreen.current != null;

        void Awake()
        {
            doubleTapDash.Changed += on => GameOptions.DoubleTapDash = on;
            dashButton.Changed += on => GameOptions.DashButton = on;
            holdToFire.Changed += on => GameOptions.HoldToFire = on;
            whenEmpty.Changed += number => GameOptions.WhenEmpty = EmptyChoices[number];
            switchWhenOut.Changed += on => GameOptions.SwitchWhenOut = on;
            gyroscope.Changed += on =>
            {
                GameOptions.Gyroscope = on;
                Show();
            };
            gyroscopeLook.Stepped += step =>
            {
                float value = Mathf.Round((GameOptions.GyroscopeLook + step * LookStep) * 10f) / 10f;
                GameOptions.GyroscopeLook = Mathf.Clamp(value, MinLook, MaxLook);
                Show();
            };
            resetButton.onClick.AddListener(() =>
            {
                GameOptions.Reset();
                Show();
            });
        }

        void OnEnable() => Show();
        void OnDisable() => GameOptions.Save();

        void Show()
        {
            doubleTapDash.Show(GameOptions.DoubleTapDash);
            dashButton.Show(GameOptions.DashButton);
            holdToFire.Show(GameOptions.HoldToFire);
            whenEmpty.Show(System.Array.IndexOf(EmptyChoices, GameOptions.WhenEmpty));
            switchWhenOut.Show(GameOptions.SwitchWhenOut);
            gyroscope.Show(GameOptions.Gyroscope);
            dashButtonRow.SetActive(HasTouchscreen);
            gyroscopeRow.SetActive(HasGyroscope);
            gyroscopeLookRow.SetActive(HasGyroscope && GameOptions.Gyroscope);
            float look = GameOptions.GyroscopeLook;
            gyroscopeLook.Show($"{Mathf.RoundToInt(look * 100f)}%", look > MinLook + 0.01f, look < MaxLook - 0.01f);
        }
    }
}
