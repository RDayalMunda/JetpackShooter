using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>
    /// Turns the screen white after a flash grenade. It lies above the rest of the HUD, and below
    /// the health bar, the jetpack fuel and the menus.
    /// </summary>
    public class FlashOverlay : MonoBehaviour
    {
        [SerializeField] Blindness player;
        [SerializeField] Image white;

        void Update()
        {
            float amount = player.Amount;
            white.enabled = amount > 0f;
            if (amount <= 0f) return;
            Color color = white.color;
            color.a = Mathf.SmoothStep(0f, 1f, amount);
            white.color = color;
        }
    }
}
