using UnityEngine;
using UnityEngine.EventSystems;

namespace JetpackShooter
{
    /// <summary>Dragging anywhere on this area turns the view.</summary>
    public class TouchLookArea : MonoBehaviour, IInitializePotentialDragHandler, IDragHandler
    {
        Vector2 dragged;

        void OnDisable() => dragged = Vector2.zero;

        /// <summary>The drag since the last call, as a fraction of the screen height, so it feels the same on every phone.</summary>
        public Vector2 ConsumeDrag()
        {
            Vector2 result = dragged / Screen.height;
            dragged = Vector2.zero;
            return result;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnDrag(PointerEventData eventData) => dragged += eventData.delta;
    }
}
