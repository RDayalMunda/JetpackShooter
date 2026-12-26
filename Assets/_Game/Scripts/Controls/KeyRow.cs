using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>One line of the key list: what it does, and a button with its key.</summary>
    public class KeyRow : MonoBehaviour
    {
        [SerializeField] Text title, key;
        [SerializeField] Button change;

        /// <summary>Raised when the player wants another key.</summary>
        public event Action<KeyRow> Chosen;

        public string Title => title.text;
        public InputAction Action { get; private set; }
        public int Binding { get; private set; }

        void Awake() => change.onClick.AddListener(() => Chosen?.Invoke(this));

        public void Show(string label, InputAction action, int binding)
        {
            title.text = label;
            Action = action;
            Binding = binding;
            Refresh();
        }

        public void Refresh() => key.text = Action.GetBindingDisplayString(Binding,
            InputBinding.DisplayStringOptions.DontUseShortDisplayNames | InputBinding.DisplayStringOptions.DontIncludeInteractions);
    }
}
