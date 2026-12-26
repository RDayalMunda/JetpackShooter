using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Shows the touch controls of the match, so that the player can move and resize them.</summary>
    public class TouchLayoutEditor : MonoBehaviour
    {
        const float SizeStep = 0.1f;

        [Tooltip("The same prefab that the match uses.")]
        [SerializeField] RectTransform layout;
        [Tooltip("Nothing can be put under it, because it could not be reached any more.")]
        [SerializeField] RectTransform toolbar;
        [SerializeField] Text selectedName;
        [SerializeField] Stepper size;
        [SerializeField] Button resetButton, doneButton;

        readonly List<TouchHandle> handles = new List<TouchHandle>();
        TouchHandle selected;

        void Awake()
        {
            // Here they are only things to drag.
            foreach (TouchButton button in layout.GetComponentsInChildren<TouchButton>(true)) button.enabled = false;
            foreach (TouchStick stick in layout.GetComponentsInChildren<TouchStick>(true)) SwitchOff(stick);
            foreach (TouchLookArea area in layout.GetComponentsInChildren<TouchLookArea>(true)) SwitchOff(area);
            foreach (TouchPlacement placement in layout.GetComponentsInChildren<TouchPlacement>(true))
            {
                TouchHandle handle = placement.gameObject.AddComponent<TouchHandle>();
                handle.Pressed += Select;
                handle.Moved += KeepReachable;
                handle.Released += moved => moved.Placement.Remember();
                handles.Add(handle);
            }
            size.Stepped += Resize;
            resetButton.onClick.AddListener(ResetAll);
            doneButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        static void SwitchOff(MonoBehaviour area)
        {
            area.enabled = false;
            area.GetComponent<Graphic>().raycastTarget = false;
        }

        void OnEnable() => Select(null);
        void OnDisable() => ControlSettings.Save();

        void Select(TouchHandle handle)
        {
            if (selected != null) selected.Selected = false;
            selected = handle;
            if (selected != null) selected.Selected = true;
            ShowSelected();
        }

        void ShowSelected()
        {
            if (selected == null)
            {
                selectedName.text = "Drag a button to move it. Tap one to change its size.";
                size.Show("Size", false, false);
                return;
            }
            float value = selected.Placement.Size;
            selectedName.text = selected.name;
            size.Show($"{Mathf.RoundToInt(value * 100f)}%", value > TouchPlacement.MinSize + 0.01f, value < TouchPlacement.MaxSize - 0.01f);
        }

        void Resize(int step)
        {
            TouchPlacement placement = selected.Placement;
            placement.Size = Mathf.Clamp(placement.Size + step * SizeStep, TouchPlacement.MinSize, TouchPlacement.MaxSize);
            KeepReachable(selected);
            placement.Remember();
            ShowSelected();
        }

        void ResetAll()
        {
            foreach (TouchHandle handle in handles) handle.Placement.ResetToNormal();
            Select(null);
        }

        /// <summary>Keeps a control on the screen and out from under the toolbar.</summary>
        void KeepReachable(TouchHandle handle)
        {
            RectTransform shape = handle.Placement.Shape;
            var parent = (RectTransform)shape.parent;
            Rect area = parent.rect;
            Vector2 half = shape.rect.size * (handle.Placement.Size * 0.5f);
            Vector2 position = shape.localPosition;

            Vector2 middle = parent.InverseTransformPoint(toolbar.position);
            Vector2 gap = toolbar.rect.size * 0.5f + half;
            Vector2 offset = position - middle;
            if (Mathf.Abs(offset.x) < gap.x && Mathf.Abs(offset.y) < gap.y) position.x = middle.x + (offset.x < 0f ? -gap.x : gap.x);

            position.x = Mathf.Clamp(position.x, area.xMin + half.x, area.xMax - half.x);
            position.y = Mathf.Clamp(position.y, area.yMin + half.y, area.yMax - half.y);
            shape.localPosition = position;
        }
    }
}
