using System;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>A button that says On or Off.</summary>
    [RequireComponent(typeof(Button))]
    public class OptionSwitch : MonoBehaviour
    {
        [SerializeField] Graphic background;
        [SerializeField] Text label;
        [SerializeField] Color onColor = Color.blue, offColor = Color.gray;

        bool isOn;

        /// <summary>Raised with the new value when the player presses it.</summary>
        public event Action<bool> Changed;

        void Awake() => GetComponent<Button>().onClick.AddListener(() =>
        {
            Show(!isOn);
            Changed?.Invoke(isOn);
        });

        public void Show(bool on)
        {
            isOn = on;
            label.text = on ? "On" : "Off";
            background.color = on ? onColor : offColor;
        }
    }
}
