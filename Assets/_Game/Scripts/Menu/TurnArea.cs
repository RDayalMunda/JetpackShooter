using UnityEngine;
using UnityEngine.EventSystems;

namespace JetpackShooter
{
    /// <summary>
    /// The empty space behind the menu screens. Dragging it left or right with the mouse or a finger
    /// turns the character. Buttons and lists lie in front of it and keep their own touches.
    /// </summary>
    public class TurnArea : MonoBehaviour, IInitializePotentialDragHandler, IDragHandler
    {
        [SerializeField] Transform character;
        [Tooltip("Degrees for a drag across the whole width of the screen.")]
        [SerializeField] float degreesPerScreen = 540f;

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        // The side facing the camera follows the finger.
        public void OnDrag(PointerEventData eventData)
            => character.Rotate(0f, -eventData.delta.x / Screen.width * degreesPerScreen, 0f, Space.World);
    }
}
