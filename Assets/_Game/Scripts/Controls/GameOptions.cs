using UnityEngine;

namespace JetpackShooter
{
    /// <summary>The choices on the Game Options screen, which this device remembers. A match reads them when it starts.</summary>
    public static class GameOptions
    {
        const string DoubleTapKey = "Options.DoubleTapDash", DashButtonKey = "Options.DashButton", HoldToFireKey = "Options.HoldToFire",
            WhenEmptyKey = "Options.WhenEmpty", SwitchWhenOutKey = "Options.SwitchWhenOut",
            GyroscopeKey = "Options.Gyroscope", GyroscopeLookKey = "Options.GyroscopeLook";

        /// <summary>Moving twice in the same direction, quickly, is a dash.</summary>
        public static bool DoubleTapDash
        {
            get => Get(DoubleTapKey, true);
            set => Set(DoubleTapKey, value);
        }

        /// <summary>The touch button for dashing is on the screen.</summary>
        public static bool DashButton
        {
            get => Get(DashButtonKey, true);
            set => Set(DashButtonKey, value);
        }

        /// <summary>Holding fire also repeats the guns that fire once for each press.</summary>
        public static bool HoldToFire
        {
            get => Get(HoldToFireKey, false);
            set => Set(HoldToFireKey, value);
        }

        /// <summary>What the gun does after the last bullet of its magazine.</summary>
        public static EmptyMagazine WhenEmpty
        {
            get => (EmptyMagazine)PlayerPrefs.GetInt(WhenEmptyKey, (int)EmptyMagazine.Reload);
            set => PlayerPrefs.SetInt(WhenEmptyKey, (int)value);
        }

        /// <summary>A gun without any bullets left makes way for the other one.</summary>
        public static bool SwitchWhenOut
        {
            get => Get(SwitchWhenOutKey, true);
            set => Set(SwitchWhenOutKey, value);
        }

        /// <summary>Turning the device turns the view.</summary>
        public static bool Gyroscope
        {
            get => Get(GyroscopeKey, false);
            set => Set(GyroscopeKey, value);
        }

        /// <summary>How far the view turns, compared to the device.</summary>
        public static float GyroscopeLook
        {
            get => PlayerPrefs.GetFloat(GyroscopeLookKey, 1f);
            set => PlayerPrefs.SetFloat(GyroscopeLookKey, value);
        }

        public static void Reset()
        {
            foreach (string key in new[] { DoubleTapKey, DashButtonKey, HoldToFireKey, WhenEmptyKey, SwitchWhenOutKey, GyroscopeKey, GyroscopeLookKey })
                PlayerPrefs.DeleteKey(key);
        }

        public static void Save() => PlayerPrefs.Save();

        static bool Get(string key, bool normally) => PlayerPrefs.GetInt(key, normally ? 1 : 0) != 0;
        static void Set(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);
    }
}
