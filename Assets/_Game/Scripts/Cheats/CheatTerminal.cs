#if UNITY_EDITOR || CHEATS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>
    /// The window where cheats are typed, for testing. It puts itself into every match and builds
    /// its own screen, so nothing in the scenes mentions it and a production build has no trace of
    /// it. Dev builds have it because their build profile defines CHEATS.
    /// </summary>
    public class CheatTerminal : MonoBehaviour
    {
        const char OpenKey = '`';
        const int MaxLines = 200;

        readonly List<string> lines = new List<string>();
        readonly List<string> history = new List<string>();
        CheatCommands commands;
        Match match;
        LocalPlayerInput player;
        GameObject panel, openButton;
        InputField field;
        Text output;
        int recalled;

        bool IsOpen => panel.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WatchForMatches()
        {
            SceneManager.sceneLoaded -= AddTo;
            SceneManager.sceneLoaded += AddTo;
        }

        static void AddTo(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent(out Match match)) continue;
                var terminal = new GameObject("Cheat Terminal");
                SceneManager.MoveGameObjectToScene(terminal, scene);
                terminal.AddComponent<CheatTerminal>().Begin(match);
            }
        }

        void Begin(Match newMatch)
        {
            match = newMatch;
            player = match.LocalPlayer.GetComponent<LocalPlayerInput>();
            commands = new CheatCommands(match);
            Build();
            Print("Cheat terminal. Type help for the list of commands.");
            panel.SetActive(false);
            match.Finished += OnFinished;
        }

        void OnDestroy()
        {
            if (match != null) match.Finished -= OnFinished;
        }

        // The end of the match blocks the player by itself.
        void OnFinished()
        {
            panel.SetActive(false);
            openButton.SetActive(false);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.backquoteKey.wasPressedThisFrame)
            {
                if (IsOpen) Close();
                else Open();
            }
            if (!IsOpen) return;

            // Escape also opens the pause menu, which goes on blocking the player.
            if (keyboard.escapeKey.wasPressedThisFrame) panel.SetActive(false);
            else if (keyboard.upArrowKey.wasPressedThisFrame) Recall(recalled - 1);
            else if (keyboard.downArrowKey.wasPressedThisFrame) Recall(recalled + 1);
        }

        void Open()
        {
            // Another menu is open, or the match is over.
            if (player.Blocked || !match.IsPlaying) return;
            panel.SetActive(true);
            player.Blocked = true;
            field.text = "";
            field.ActivateInputField();
        }

        void Close()
        {
            panel.SetActive(false);
            player.Blocked = false;
        }

        void Submit()
        {
            string line = field.text.Trim();
            field.text = "";
            if (line.Length > 0)
            {
                history.Remove(line);
                history.Add(line);
                recalled = history.Count;
                Print($"> {line}\n{commands.Run(line)}");
            }
            // A phone's keyboard would cover the answer.
            if (IsOpen && !Application.isMobilePlatform) field.ActivateInputField();
        }

        /// <summary>Brings back an earlier command.</summary>
        void Recall(int index)
        {
            if (history.Count == 0) return;
            recalled = Mathf.Clamp(index, 0, history.Count);
            field.text = recalled < history.Count ? history[recalled] : "";
            field.MoveTextEnd(false);
        }

        void Print(string text)
        {
            lines.AddRange(text.Split('\n'));
            if (lines.Count > MaxLines) lines.RemoveRange(0, lines.Count - MaxLines);
            output.text = string.Join("\n", lines);
        }

        // ---- The screen ----

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();

            openButton = AddButton("Open", transform, ">_", new Vector2(0.5f, 1f), new Vector2(330f, -16f), new Vector2(84f, 64f), Open).gameObject;
            openButton.SetActive(UnityEngine.Device.Application.isMobilePlatform);

            // Covers the whole screen, so that no touch reaches the controls below it.
            panel = AddImage("Panel", transform, new Color(0f, 0f, 0f, 0.35f)).gameObject;
            Stretch(panel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image window = AddImage("Window", panel.transform, new Color(0.03f, 0.05f, 0.08f, 0.98f));
            Stretch(window.transform, new Vector2(0f, 0.42f), Vector2.one, new Vector2(40f, 0f), new Vector2(-40f, -20f));

            // Long answers are cut at the top, because the newest line is at the bottom.
            var view = new GameObject("View", typeof(RectTransform), typeof(RectMask2D));
            view.transform.SetParent(window.transform, false);
            Stretch(view.transform, Vector2.zero, Vector2.one, new Vector2(24f, 92f), new Vector2(-110f, -16f));
            output = AddText("Output", view.transform, "", 26, TextAnchor.LowerLeft);
            output.verticalOverflow = VerticalWrapMode.Overflow;
            output.supportRichText = false;

            Image line = AddImage("Line", window.transform, new Color(1f, 1f, 1f, 0.12f));
            Stretch(line.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(24f, 16f), new Vector2(-150f, 80f));
            Text typed = AddText("Text", line.transform, "", 30, TextAnchor.MiddleLeft);
            Stretch(typed.transform, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));
            typed.supportRichText = false;
            field = line.gameObject.AddComponent<InputField>();
            field.textComponent = typed;
            field.customCaretColor = true;
            field.caretColor = Color.white;
            field.onValidateInput = (text, index, added) => added == OpenKey ? '\0' : added;
            field.onSubmit.AddListener(_ => Submit());

            AddButton("Run", window.transform, "Run", new Vector2(1f, 0f), new Vector2(-24f, 16f), new Vector2(110f, 64f), Submit);
            AddButton("Close", window.transform, "X", Vector2.one, new Vector2(-16f, -16f), new Vector2(72f, 72f), Close);
        }

        static Button AddButton(string name, Transform parent, string label, Vector2 corner, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            Image image = AddImage(name, parent, new Color(0.16f, 0.4f, 0.65f, 0.95f));
            var rect = (RectTransform)image.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            AddText("Label", rect, label, 30, TextAnchor.MiddleCenter);
            var button = image.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            return button;
        }

        static Image AddImage(string name, Transform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        static Text AddText(string name, Transform parent, string content, int size, TextAnchor anchor)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            Stretch(text.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        static void Stretch(Transform item, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = (RectTransform)item;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
#endif
