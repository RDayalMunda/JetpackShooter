using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Shows how much jetpack fuel the player has left.</summary>
    public class FuelBar : MonoBehaviour
    {
        [SerializeField] PlayerMotor player;
        [SerializeField] RectTransform fill;
        [SerializeField] Image fillImage;
        [SerializeField] Color fullColor = new Color(0.25f, 0.85f, 1f);
        [SerializeField] Color emptyColor = new Color(1f, 0.35f, 0.2f);

        void Update()
        {
            float fuel = player.FuelFraction;
            fill.anchorMax = new Vector2(fuel, 1f);
            fillImage.color = Color.Lerp(emptyColor, fullColor, fuel * 2f);
        }
    }
}
