using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Lists the default character and all character mods, to choose which one is used.</summary>
    public class ModsScreen : MonoBehaviour
    {
        [Tooltip("A button with two texts: the name of the mod and whether it is in use. Copied for every mod.")]
        [SerializeField] Button rowTemplate;
        [SerializeField] Color inUseColor = Color.white;

        readonly List<Button> rows = new List<Button>();
        /// <summary>The first one is the default character.</summary>
        readonly List<string> mods = new List<string>();
        readonly List<string> problems = new List<string>();
        Color normalColor;

        void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            normalColor = rowTemplate.image.color;
        }

        void OnEnable()
        {
            // Mods may have been added or removed while the game was open.
            mods.Clear();
            problems.Clear();
            mods.Add(ModFolder.None);
            mods.AddRange(ModFolder.With(CharacterMod.FileName));
            foreach (string mod in mods) problems.Add(mod == ModFolder.None ? null : CharacterMod.FindProblem(mod));
            Refresh();
        }

        void Choose(int index)
        {
            CharacterMod.Use(mods[index]);
            if (mods[index] != ModFolder.None) problems[index] = CharacterMod.FindProblem(mods[index]);
            Refresh();
        }

        void Refresh()
        {
            while (rows.Count < mods.Count)
            {
                int index = rows.Count;
                Button row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.onClick.AddListener(() => Choose(index));
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < mods.Count);
                if (i < mods.Count) Show(rows[i], mods[i], problems[i]);
            }
        }

        void Show(Button row, string mod, string problem)
        {
            bool inUse = mod == (CharacterMod.Current?.name ?? ModFolder.None);
            string label = mod == ModFolder.None ? "Default character" : mod;
            Text[] texts = row.GetComponentsInChildren<Text>(true);
            texts[0].text = problem == null ? label : $"{label}\n<size=22>{problem}</size>";
            texts[1].text = problem != null ? "Cannot be used" : inUse ? "In use" : "";
            row.image.color = inUse ? inUseColor : normalColor;
            row.interactable = problem == null;
        }
    }
}
