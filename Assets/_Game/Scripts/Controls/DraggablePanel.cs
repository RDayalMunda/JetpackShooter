using UnityEngine;
using UnityEngine.EventSystems;

namespace JetpackShooter
{
    /// <summary>A panel that can be dragged by its background and always stays on the screen.</summary>
    public class DraggablePanel : MonoBehaviour, IDragHandler
    {
        RectTransform shape, area;
        Canvas canvas;
        Vector2 normalPosition;

        void Awake()
        {
            shape = (RectTransform)transform;
            area = (RectTransform)shape.parent;
            canvas = GetComponentInParent<Canvas>(true).rootCanvas;
            normalPosition = shape.anchoredPosition;
        }

        void OnDisable() => shape.anchoredPosition = normalPosition;

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 position = (Vector2)shape.localPosition + eventData.delta / canvas.scaleFactor;
            Rect limits = area.rect;
            Vector2 half = shape.rect.size * 0.5f;
            position.x = Mathf.Clamp(position.x, limits.xMin + half.x, limits.xMax - half.x);
            position.y = Mathf.Clamp(position.y, limits.yMin + half.y, limits.yMax - half.y);
            shape.localPosition = position;
        }
    }
}
