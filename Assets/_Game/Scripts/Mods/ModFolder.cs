using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The Mods folder next to the game. Every mod is a folder of its own, with one file for each
    /// thing it replaces. When several mods have the same file, the player chooses one of them.
    /// </summary>
    public static class ModFolder
    {
        /// <summary>The choice that no mod is used, although there are some.</summary>
        public const string None = "";

        /// <summary>Next to the game's exe file, or in the project folder in the Editor.</summary>
        static string Root => Path.Combine(Application.dataPath, "..", "Mods");

        /// <summary>The names of the mods that have this file, in the order of the alphabet.</summary>
        public static List<string> With(string file)
        {
            var names = new List<string>();
#if UNITY_STANDALONE || UNITY_EDITOR
            try
            {
                if (Directory.Exists(Root))
                    foreach (string folder in Directory.GetDirectories(Root))
                        if (File.Exists(Path.Combine(folder, file))) names.Add(Path.GetFileName(folder));
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The Mods folder could not be read. {problem.Message}");
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
#endif
            return names;
        }

        public static string PathOf(string mod, string file) => Path.Combine(Root, mod, file);

        /// <summary>The mod the player chose for this file, None, or null if there was no choice yet.</summary>
        public static string GetChoice(string file) => PlayerPrefs.HasKey(Key(file)) ? PlayerPrefs.GetString(Key(file)) : null;

        public static void SetChoice(string file, string mod)
        {
            PlayerPrefs.SetString(Key(file), mod);
            PlayerPrefs.Save();
        }

        static string Key(string file) => "mods." + file;
    }
}
