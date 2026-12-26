using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Hands the log file to another app, such as WhatsApp or Drive. On Android it is also left in
    /// the phone's Downloads folder.
    /// </summary>
    public static class LogSharing
    {
        /// <summary>Returns what to tell the player.</summary>
        public static string Share()
        {
            string log = LogFile.ReadAll();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                ShareOnAndroid(log);
                return "Log saved in Downloads";
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning($"Could not share the log: {error.Message}");
            }
#endif
            GUIUtility.systemCopyBuffer = log;
            return "Log copied. Paste it into a message";
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const int Android10 = 29; // older phones cannot add to Downloads without a permission
        const int MaxTextLength = 100000; // Android refuses to pass on much more than this as text

        static void ShareOnAndroid(string log)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
            intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();

            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") >= Android10)
            {
                using AndroidJavaObject file = SaveToDownloads(activity, log);
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", file).Dispose();
                intent.Call<AndroidJavaObject>("addFlags", 1).Dispose(); // lets the other app read the file
            }
            else
            {
                string end = log.Length > MaxTextLength ? log.Substring(log.Length - MaxTextLength) : log;
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", end).Dispose();
            }

            using var intents = new AndroidJavaClass("android.content.Intent");
            using var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, "Share log");
            activity.Call("startActivity", chooser);
        }

        static AndroidJavaObject SaveToDownloads(AndroidJavaObject activity, string log)
        {
            using var values = new AndroidJavaObject("android.content.ContentValues");
            values.Call("put", "_display_name", System.IO.Path.GetFileName(LogFile.Path));
            values.Call("put", "mime_type", "text/plain");
            using var downloads = new AndroidJavaClass("android.provider.MediaStore$Downloads");
            using var folder = downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
            using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
            AndroidJavaObject file = resolver.Call<AndroidJavaObject>("insert", folder, values);
            using var stream = resolver.Call<AndroidJavaObject>("openOutputStream", file);
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(log);
            var signed = new sbyte[bytes.Length];
            System.Buffer.BlockCopy(bytes, 0, signed, 0, bytes.Length);
            stream.Call("write", signed);
            stream.Call("close");
            return file;
        }
#endif
    }
}
