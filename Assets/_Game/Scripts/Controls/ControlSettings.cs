using UnityEngine;
using UnityEngine.InputSystem;

namespace JetpackShooter
{
    /// <summary>What this device remembers about how its player likes the controls.</summary>
    public static class ControlSettings
    {
        const string TouchLookKey = "Controls.TouchLook", MouseLookKey = "Controls.MouseLook", KeysKey = "Controls.Keys";

        /// <summary>How fast the view turns, compared to normal.</summary>
        public static float TouchLook
        {
            get => PlayerPrefs.GetFloat(TouchLookKey, 1f);
            set => PlayerPrefs.SetFloat(TouchLookKey, value);
        }

        public static float MouseLook
        {
            get => PlayerPrefs.GetFloat(MouseLookKey, 1f);
            set => PlayerPrefs.SetFloat(MouseLookKey, value);
        }

        /// <summary>Gives the actions the keys that the player chose.</summary>
        public static void LoadKeys(InputActionAsset actions)
        {
            actions.RemoveAllBindingOverrides();
            string json = PlayerPrefs.GetString(KeysKey, "");
            if (json.Length > 0) actions.LoadBindingOverridesFromJson(json);
        }

        public static void SaveKeys(InputActionAsset actions) => PlayerPrefs.SetString(KeysKey, actions.SaveBindingOverridesAsJson());

        /// <summary>Where a touch button was put, as x and y, and its size as z. False when it was never moved.</summary>
        public static bool TryGetPlacement(string button, out Vector3 placement)
        {
            string key = PlacementKey(button);
            placement = new Vector3(PlayerPrefs.GetFloat(key + ".x"), PlayerPrefs.GetFloat(key + ".y"), PlayerPrefs.GetFloat(key + ".size"));
            return placement.z > 0f;
        }

        public static void SetPlacement(string button, Vector3 placement)
        {
            string key = PlacementKey(button);
            PlayerPrefs.SetFloat(key + ".x", placement.x);
            PlayerPrefs.SetFloat(key + ".y", placement.y);
            PlayerPrefs.SetFloat(key + ".size", placement.z);
        }

        public static void ForgetPlacement(string button)
        {
            string key = PlacementKey(button);
            PlayerPrefs.DeleteKey(key + ".x");
            PlayerPrefs.DeleteKey(key + ".y");
            PlayerPrefs.DeleteKey(key + ".size");
        }

        /// <summary>Everything except where the touch buttons are.</summary>
        public static void ResetLookAndKeys()
        {
            PlayerPrefs.DeleteKey(TouchLookKey);
            PlayerPrefs.DeleteKey(MouseLookKey);
            PlayerPrefs.DeleteKey(KeysKey);
        }

        public static void Save() => PlayerPrefs.Save();

        static string PlacementKey(string button) => "Controls." + button;
    }
}
