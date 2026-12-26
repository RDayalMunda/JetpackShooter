using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// To save power, Android phones can ignore Wi-Fi messages that are sent to everyone. The
    /// host needs those to be found, so it asks for them while its room is open.
    /// </summary>
    public static class WifiBroadcasts
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject multicastLock;

        public static void Allow(bool allowed)
        {
            try
            {
                if (multicastLock == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using var application = activity.Call<AndroidJavaObject>("getApplicationContext");
                    using var wifi = application.Call<AndroidJavaObject>("getSystemService", "wifi");
                    multicastLock = wifi.Call<AndroidJavaObject>("createMulticastLock", "JetpackShooter");
                    multicastLock.Call("setReferenceCounted", false);
                }
                multicastLock.Call(allowed ? "acquire" : "release");
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning($"Phones may not find this room: {error.Message}");
            }
        }
#else
        public static void Allow(bool allowed) { }
#endif
    }
}
