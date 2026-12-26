using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Moves something one step for a tap, and keeps moving it while held.</summary>
    [RequireComponent(typeof(Button))]
    public class ArrowButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        const float SecondsBeforeRepeat = 0.4f, SecondsBetweenRepeats = 0.04f;

        [SerializeField] Vector2 direction = Vector2.up;

        Button button;
        bool held;
        float repeatLeft;

        public event Action<Vector2> Stepped;

        public bool Interactable { set => button.interactable = value; }

        void Awake() => button = GetComponent<Button>();
        void OnDisable() => held = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!button.interactable) return;
            held = true;
            repeatLeft = SecondsBeforeRepeat;
            Stepped?.Invoke(direction);
        }

        public void OnPointerUp(PointerEventData eventData) => held = false;

        void Update()
        {
            if (!held) return;
            repeatLeft -= Time.unscaledDeltaTime;
            if (repeatLeft > 0f) return;
            repeatLeft = SecondsBetweenRepeats;
            Stepped?.Invoke(direction);
        }
    }
}
