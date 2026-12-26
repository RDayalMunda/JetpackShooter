using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Lets a finger or the mouse drag one touch control around in the layout editor.</summary>
    public class TouchHandle : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        static readonly Color SelectedColor = new Color(0.93f, 0.45f, 0.12f, 0.95f);

        Graphic background;
        Color normalColor;
        Canvas canvas;

        public TouchPlacement Placement { get; private set; }

        public event Action<TouchHandle> Pressed, Moved, Released;

        public bool Selected { set => background.color = value ? SelectedColor : normalColor; }

        void Awake()
        {
            Placement = GetComponent<TouchPlacement>();
            background = GetComponent<Graphic>();
            background.raycastTarget = true; // the stick itself does not catch fingers during a match
            normalColor = background.color;
            canvas = GetComponentInParent<Canvas>(true).rootCanvas;
        }

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke(this);
        public void OnPointerUp(PointerEventData eventData) => Released?.Invoke(this);
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnDrag(PointerEventData eventData)
        {
            Placement.Shape.anchoredPosition += eventData.delta / canvas.scaleFactor;
            Moved?.Invoke(this);
        }
    }
}
