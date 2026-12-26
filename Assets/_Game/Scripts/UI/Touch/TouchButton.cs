using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>An on-screen button that can be held. Optionally, dragging on it also turns the view.</summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        [SerializeField] Graphic background;
        [SerializeField] Color pressedTint = new Color(0.6f, 0.6f, 0.6f, 1f);
        [Tooltip("Set this to let the player aim while holding the button.")]
        [SerializeField] TouchLookArea lookArea;

        Color normalColor;
        bool ready, tapped, highlighted;

        public bool IsHeld { get; private set; }

        /// <summary>Keeps the pressed look, for buttons that switch something on.</summary>
        public bool Highlighted
        {
            set
            {
                highlighted = value;
                Refresh();
            }
        }

        void Awake()
        {
            normalColor = background.color;
            ready = true;
            Refresh();
        }

        void OnDisable()
        {
            IsHeld = tapped = false;
            Refresh();
        }

        /// <summary>True once for every press, even one that has already ended.</summary>
        public bool ConsumeTap()
        {
            bool result = tapped;
            tapped = false;
            return result;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsHeld = tapped = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsHeld = false;
            Refresh();
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnDrag(PointerEventData eventData)
        {
            if (lookArea != null) lookArea.OnDrag(eventData);
        }

        void Refresh()
        {
            // The highlight can be set while the button is still hidden, before Awake has run.
            if (ready) background.color = IsHeld || highlighted ? normalColor * pressedTint : normalColor;
        }
    }
}
