using System;
using System.IO;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Development builds only: writes everything that is logged to a file, so that a problem on
    /// a phone can be looked into later. A new file starts each time the game opens.
    /// </summary>
    public static class LogFile
    {
        static readonly object Lock = new object();
        static StreamWriter writer;
        static DateTime opened;

        /// <summary>Null when this is not a development build.</summary>
        public static string Path { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Open()
        {
            if (!Debug.isDebugBuild || Application.isEditor) return;
            opened = DateTime.Now;
            string path = System.IO.Path.Combine(Application.persistentDataPath, $"JetpackShooter-{opened:yyyyMMdd-HHmmss}.txt");
            try
            {
                writer = new StreamWriter(path) { AutoFlush = true };
            }
            catch (IOException error)
            {
                Debug.LogWarning($"Logs are not being saved: {error.Message}");
                return;
            }
            Path = path;
            Application.logMessageReceivedThreaded += Write;
            Debug.Log($"JetpackShooter {Application.version} on {SystemInfo.deviceModel}, {SystemInfo.operatingSystem}, {SystemInfo.systemMemorySize} MB, {SystemInfo.graphicsDeviceName}");
        }

        static void Write(string message, string stack, LogType type)
        {
            // Messages can come from several threads at once.
            lock (Lock)
            {
                writer.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {type}: {message}");
                if (type != LogType.Log && !string.IsNullOrEmpty(stack)) writer.WriteLine(stack);
            }
        }

        public static string ReadAll()
        {
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
