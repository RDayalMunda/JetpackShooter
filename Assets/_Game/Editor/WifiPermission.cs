#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace JetpackShooter.EditorTools
{
    /// <summary>
    /// Adds the permission that lets a hosting phone hear other phones looking for rooms. Every
    /// Android build gets it, wherever the build is started from.
    /// </summary>
    public class WifiPermission : IPostGenerateGradleAndroidProject
    {
        const string Permission = "android.permission.CHANGE_WIFI_MULTICAST_STATE";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            string manifest = File.ReadAllText(file);
            if (manifest.Contains(Permission)) return;
            File.WriteAllText(file, manifest.Replace("<application", $"<uses-permission android:name=\"{Permission}\" />\n  <application"));
        }
    }
}
#endif
