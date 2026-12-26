using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>
    /// The menu's screen for adjusting the controls: how fast the view turns, where the touch
    /// buttons are, and on a computer, which key does what.
    /// </summary>
    public class ControlsScreen : MonoBehaviour
    {
        const float MinLook = 0.2f, MaxLook = 3f, LookStep = 0.1f;
        const string KeyboardGroup = "Keyboard&Mouse";

        /// <summary>The label, the action, and for moving, which of its four directions.</summary>
        readonly (string Label, string Action, string Part)[] keys =
        {
            ("Move forward", "Move", "up"), ("Move back", "Move", "down"), ("Move left", "Move", "left"), ("Move right", "Move", "right"),
            ("Jump and jetpack", "Jump", null), ("Dash", "Dash", null), ("Crouch", "Crouch", null), ("Fire", "Attack", null), ("Aim", "Aim", null),
            ("Reload", "Reload", null), ("Throw grenade", "Grenade", null), ("Switch grenade", "SwitchGrenade", null),
            ("Interact", "Interact", null), ("First gun", "Previous", null), ("Second gun", "Next", null)
        };

        [SerializeField] InputActionAsset actions;
        [SerializeField] Stepper touchLook, mouseLook;
        [SerializeField] Button arrangeButton, resetButton;
        [SerializeField] TouchLayoutEditor layoutEditor;
        [Tooltip("Hidden on phones: the mouse and the keys.")]
        [SerializeField] GameObject[] computerOnly;
        [Tooltip("Moves to the middle on phones, where nothing is beside it.")]
        [SerializeField] RectTransform mainColumn;
        [SerializeField] KeyRow rowTemplate;
        [Tooltip("Covers the screen while it waits for a key.")]
        [SerializeField] GameObject waitingPanel;
        [SerializeField] Text waitingText;

        readonly List<KeyRow> rows = new List<KeyRow>();
        InputActionMap map;
        InputActionRebindingExtensions.RebindingOperation listening;
        int stoppedFrame = -1;

        void Awake()
        {
            map = actions.FindActionMap("Player", true);
            touchLook.Stepped += step => ControlSettings.TouchLook = Step(ControlSettings.TouchLook, step);
            mouseLook.Stepped += step => ControlSettings.MouseLook = Step(ControlSettings.MouseLook, step);
            touchLook.Stepped += _ => ShowLook();
            mouseLook.Stepped += _ => ShowLook();
            arrangeButton.onClick.AddListener(() => layoutEditor.gameObject.SetActive(true));
            resetButton.onClick.AddListener(ResetAll);
            bool isPhone = UnityEngine.Device.Application.isMobilePlatform;
            foreach (GameObject part in computerOnly) part.SetActive(!isPhone);
            if (isPhone) mainColumn.anchoredPosition = Vector2.zero;

            foreach ((string label, string action, string part) in keys)
            {
                KeyRow row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                InputAction found = map.FindAction(action, true);
                row.Show(label, found, BindingOf(found, part));
                row.Chosen += Listen;
                rows.Add(row);
            }
            rowTemplate.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            layoutEditor.gameObject.SetActive(false);
            waitingPanel.SetActive(false);
            ControlSettings.LoadKeys(actions);
            ShowKeys();
            ShowLook();
        }

        void OnDisable()
        {
            listening?.Cancel();
            ControlSettings.Save();
        }

        /// <summary>Closes whatever is open on this screen. False when there was nothing to close.</summary>
        public bool GoBack()
        {
            // The press that stops waiting for a key must not leave the screen as well.
            if (listening != null || stoppedFrame == Time.frameCount) return true;
            if (!layoutEditor.gameObject.activeSelf) return false;
            layoutEditor.gameObject.SetActive(false);
            return true;
        }

        static float Step(float value, int step) => Mathf.Clamp(Mathf.Round((value + step * LookStep) * 10f) / 10f, MinLook, MaxLook);

        void ShowLook()
        {
            Show(touchLook, ControlSettings.TouchLook);
            Show(mouseLook, ControlSettings.MouseLook);
        }

        static void Show(Stepper stepper, float value) =>
            stepper.Show($"{Mathf.RoundToInt(value * 100f)}%", value > MinLook + 0.01f, value < MaxLook - 0.01f);

        void ShowKeys()
        {
            foreach (KeyRow row in rows) row.Refresh();
        }

        static int BindingOf(InputAction action, string part)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || !IsForKeyboard(binding)) continue;
                if (part == null ? !binding.isPartOfComposite : binding.isPartOfComposite && binding.name == part) return i;
            }
            throw new InvalidOperationException($"{action.name} has no key");
        }

        static bool IsForKeyboard(InputBinding binding) => binding.groups != null && binding.groups.Contains(KeyboardGroup);

        void Listen(KeyRow row)
        {
            string oldPath = row.Action.bindings[row.Binding].effectivePath;
            waitingText.text = $"Press a key or mouse button for\n<b>{row.Title}</b>\n\n<size=30>Esc to cancel</size>";
            waitingPanel.SetActive(true);
            map.Disable(); // keys can only be changed while nothing listens to them
            listening = row.Action.PerformInteractiveRebinding(row.Binding)
                .WithExpectedControlType("Button")
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsHavingToMatchPath("<Mouse>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnCancel(_ => StopListening())
                .OnComplete(_ =>
                {
                    GiveUpKey(row, oldPath);
                    ControlSettings.SaveKeys(actions);
                    StopListening();
                })
                .Start();
        }

        void StopListening()
        {
            listening.Dispose();
            listening = null;
            stoppedFrame = Time.frameCount;
            waitingPanel.SetActive(false);
            ShowKeys();
        }

        /// <summary>One key does one thing, so whatever used the new key gets the old one.</summary>
        void GiveUpKey(KeyRow changed, string oldPath)
        {
            string newPath = changed.Action.bindings[changed.Binding].effectivePath;
            foreach (InputAction action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    bool same = action == changed.Action && i == changed.Binding;
                    if (same || !IsForKeyboard(action.bindings[i]) || action.bindings[i].effectivePath != newPath) continue;
                    // A second key for the same thing, such as the arrows, is not in the list and just stops working.
                    bool listed = rows.Exists(row => row.Action == action && row.Binding == i);
                    action.ApplyBindingOverride(i, listed ? oldPath : "");
                }
            }
        }

        void ResetAll()
        {
            ControlSettings.ResetLookAndKeys();
            ControlSettings.LoadKeys(actions);
            ShowKeys();
            ShowLook();
        }
    }
}
