using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>A list of name, kills and deaths, best first.</summary>
    public class Scoreboard : MonoBehaviour
    {
        [SerializeField] Match match;
        [Tooltip("A row with three texts: name, kills and deaths. Copied for every fighter.")]
        [SerializeField] GameObject rowTemplate;
        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color ownColor = new Color(1f, 0.8f, 0.2f);

        readonly List<Text[]> rows = new List<Text[]>();

        void Awake() => rowTemplate.SetActive(false);

        void OnEnable()
        {
            match.ScoreChanged += Refresh;
            Refresh();
        }

        void OnDisable() => match.ScoreChanged -= Refresh;

        void Refresh()
        {
            IReadOnlyList<Fighter> standings = match.Standings;
            while (rows.Count < standings.Count)
                rows.Add(Instantiate(rowTemplate, rowTemplate.transform.parent).GetComponentsInChildren<Text>(true));

            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < standings.Count;
                rows[i][0].transform.parent.gameObject.SetActive(used);
                if (!used) continue;

                Fighter fighter = standings[i];
                rows[i][0].text = fighter.DisplayName;
                rows[i][1].text = fighter.Kills.ToString();
                rows[i][2].text = fighter.Deaths.ToString();
                foreach (Text text in rows[i]) text.color = fighter == match.LocalPlayer ? ownColor : normalColor;
            }
        }
    }
}
