using UnityEngine;
using UnityEngine.EventSystems;

namespace JetpackShooter
{
    /// <summary>A joystick that appears wherever the thumb lands inside this area.</summary>
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        [SerializeField] RectTransform stick;
        [SerializeField] RectTransform knob;
        [SerializeField, Range(0f, 0.5f)] float deadZone = 0.12f;

        RectTransform area;
        Vector2 restPosition;
        int finger;
        bool held;

        public Vector2 Value { get; private set; }

        void Awake()
        {
            area = (RectTransform)transform;
        }

        void OnDisable() => Release();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (held || !ToLocal(eventData, out Vector2 point)) return;
            restPosition = stick.localPosition;
            held = true;
            finger = eventData.pointerId;
            stick.localPosition = point;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnDrag(PointerEventData eventData)
        {
            if (!held || eventData.pointerId != finger || !ToLocal(eventData, out Vector2 point)) return;
            float radius = stick.rect.width * 0.5f;
            // The player may have resized the stick.
            Vector2 offset = Vector2.ClampMagnitude((point - (Vector2)stick.localPosition) / (radius * stick.localScale.x), 1f);
            knob.anchoredPosition = offset * radius;
            Value = offset.magnitude < deadZone ? Vector2.zero : offset;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == finger) Release();
        }

        void Release()
        {
            if (!held) return;
            held = false;
            Value = Vector2.zero;
            knob.anchoredPosition = Vector2.zero;
            stick.localPosition = restPosition;
        }

        bool ToLocal(PointerEventData eventData, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out point);
    }
}
