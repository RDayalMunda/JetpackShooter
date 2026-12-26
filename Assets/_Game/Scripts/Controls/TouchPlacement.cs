using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// A touch control that the player can move and resize. The choice is remembered under the
    /// object's name, so renaming the object forgets it.
    /// </summary>
    public class TouchPlacement : MonoBehaviour
    {
        public const float MinSize = 0.6f, MaxSize = 1.6f;

        Vector2 normalPosition;

        public RectTransform Shape { get; private set; }

        public float Size
        {
            get => Shape.localScale.x;
            set => Shape.localScale = new Vector3(value, value, 1f);
        }

        void Awake()
        {
            Shape = (RectTransform)transform;
            normalPosition = Shape.anchoredPosition;
            if (!ControlSettings.TryGetPlacement(name, out Vector3 placement)) return;
            Shape.anchoredPosition = placement;
            Size = placement.z;
        }

        public void Remember()
        {
            Vector2 position = Shape.anchoredPosition;
            ControlSettings.SetPlacement(name, new Vector3(position.x, position.y, Size));
        }

        public void ResetToNormal()
        {
            ControlSettings.ForgetPlacement(name);
            Shape.anchoredPosition = normalPosition;
            Size = 1f;
        }
    }
}
