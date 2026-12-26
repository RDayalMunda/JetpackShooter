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
            name = (name ?? "").Replace("<", "").Replace(">", "").Replace("\n", " ").Trim();
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength).Trim();
            return name.Length == 0 ? DefaultName : name;
        }
    }
}
