using UnityEngine;

namespace JetpackShooter
{
    /// <summary>What this device remembers about its player.</summary>
    public static class PlayerProfile
    {
        public const int MaxNameLength = 16;
        const string DefaultName = "Player";
        const string NameKey = "PlayerName";

        public static string Name
        {
            get => Clean(PlayerPrefs.GetString(NameKey, DefaultName));
            set
            {
                PlayerPrefs.SetString(NameKey, Clean(value));
                PlayerPrefs.Save();
            }
        }

        /// <summary>A name that is safe to show: never empty, not too long, and without text markup.</summary>
        public static string Clean(string name)
        {
            name = CleanLine(name, MaxNameLength);
            return name.Length == 0 ? DefaultName : name;
        }

        /// <summary>Text from someone else, on one line and without markup.</summary>
        public static string CleanLine(string text, int maxLength)
        {
            text = (text ?? "").Replace("<", "").Replace(">", "").Replace("\n", " ").Replace("\r", "").Trim();
            return text.Length > maxLength ? text.Substring(0, maxLength).Trim() : text;
        }
    }
}
