using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Shows how much jetpack fuel the player has left, and how long a jet blocker keeps the tank empty.</summary>
    public class FuelBar : MonoBehaviour
    {
        [SerializeField] PlayerMotor player;
        [SerializeField] RectTransform fill;
        [SerializeField] Image fillImage;
        [SerializeField] Color fullColor = new Color(0.25f, 0.85f, 1f);
        [SerializeField] Color emptyColor = new Color(1f, 0.35f, 0.2f);

        [Tooltip("Above the bar.")]
        [SerializeField] Text blockedText;

        int shownSeconds;

        void Awake() => blockedText.text = "";

        void Update()
        {
            int seconds = Mathf.CeilToInt(player.State.JetBlockLeft);
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                blockedText.text = seconds > 0 ? $"Jet blocked {seconds}" : "";
            }

            float fuel = player.FuelFraction;
            fill.anchorMax = new Vector2(fuel, 1f);
            fillImage.color = Color.Lerp(emptyColor, fullColor, fuel * 2f);
        }
    }
}
