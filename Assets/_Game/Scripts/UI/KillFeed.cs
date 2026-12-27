using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>
    /// The latest deaths of everyone, in a corner of the screen. There are only a few lines, and
    /// each fades after a moment, so they never fill the screen.
    /// </summary>
    public class KillFeed : MonoBehaviour
    {
        struct Line
        {
            public string Text;
            public Color Color;
            public float Left;
        }

        [SerializeField] Match match;
        [Tooltip("From top to bottom. The newest message is the lowest.")]
        [SerializeField] Text[] rows;
        [SerializeField] float showSeconds = 5f, fadeSeconds = 1f;
        [SerializeField] Color ownDeathColor = new Color(1f, 0.32f, 0.27f);
        [SerializeField] Color ownKillColor = new Color(0.4f, 0.95f, 0.45f);
        [SerializeField] Color otherColor = new Color(0.86f, 0.88f, 0.9f);

        readonly List<Line> lines = new List<Line>();

        void OnEnable()
        {
            match.FighterDied += Add;
            lines.Clear();
            ShowTexts();
        }

        void OnDisable() => match.FighterDied -= Add;

        void Add(Fighter victim, Fighter killer)
        {
            Fighter player = match.LocalPlayer;
            if (lines.Count == rows.Length) lines.RemoveAt(0);
            lines.Add(new Line
            {
                Text = KillMessage.ForAll(victim),
                Color = victim == player ? ownDeathColor : killer == player ? ownKillColor : otherColor,
                Left = showSeconds
            });
            ShowTexts();
        }

        void Update()
        {
            if (lines.Count == 0) return;
            for (int i = 0; i < lines.Count; i++)
            {
                Line line = lines[i];
                line.Left -= Time.deltaTime;
                lines[i] = line;
            }
            if (lines.RemoveAll(line => line.Left <= 0f) > 0) ShowTexts();
            else ShowColors();
        }

        void ShowTexts()
        {
            for (int i = 0; i < rows.Length; i++) rows[i].text = i < lines.Count ? lines[i].Text : "";
            ShowColors();
        }

        void ShowColors()
        {
            for (int i = 0; i < lines.Count; i++)
            {
                Color color = lines[i].Color;
                color.a = Mathf.Clamp01(lines[i].Left / fadeSeconds);
                rows[i].color = color;
            }
        }
    }
}
