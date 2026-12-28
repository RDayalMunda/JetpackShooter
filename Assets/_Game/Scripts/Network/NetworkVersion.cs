using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Decides which versions of the game can play together: those with the same major and minor
    /// number, whatever the patch. So a change to the network messages needs a new minor version.
    /// </summary>
    public static class NetworkVersion
    {
        /// <summary>What this device tells others. The patch is always 0, because version 0.7.0 only accepts exactly that.</summary>
        public static string Own => WithoutPatch(Application.version);

        public static bool CanPlayWith(string version) => WithoutPatch(version) == Own;

        static string WithoutPatch(string version)
        {
            string[] numbers = version.Split('.');
            return numbers.Length < 2 ? version : $"{numbers[0]}.{numbers[1]}.0";
        }
    }
}
