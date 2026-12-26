using System;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>A value with a minus and a plus button.</summary>
    public class Stepper : MonoBehaviour
    {
        [SerializeField] Button minus, plus;
        [SerializeField] Text label;

        /// <summary>Raised with -1 or 1.</summary>
        public event Action<int> Stepped;

        void Awake()
        {
            minus.onClick.AddListener(() => Stepped?.Invoke(-1));
            plus.onClick.AddListener(() => Stepped?.Invoke(1));
        }

        public void Show(string text, bool canDecrease, bool canIncrease)
        {
            label.text = text;
            minus.interactable = canDecrease;
            plus.interactable = canIncrease;
        }
    }
}
