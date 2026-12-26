using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Time left, own kills, health, and who killed the player.</summary>
    public class MatchHud : MonoBehaviour
    {
        [SerializeField] Match match;
        [SerializeField] Text timeText;
        [SerializeField] Text killsText;

        [Header("Health")]
        [SerializeField] RectTransform healthFill;
        [SerializeField] Image healthImage;
        [SerializeField] Text healthText;
        [SerializeField] Color healthyColor = new Color(0.35f, 0.9f, 0.4f);
        [SerializeField] Color hurtColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField] Color protectedColor = new Color(1f, 0.75f, 0.2f);
        [Tooltip("Covers the screen and flashes when the player is hurt.")]
        [SerializeField] Image hurtOverlay;

        [Header("Death")]
        [SerializeField] GameObject deathPanel;
        [SerializeField] Text deathText;
        [SerializeField] GameObject crosshair;

        Fighter player;
        Health playerHealth; // kept, because the player can be destroyed before this when the arena unloads
        int shownSeconds = -1, shownHealth = -1, shownRespawn = -1;
        float hurt;

        void Awake()
        {
            player = match.LocalPlayer;
            playerHealth = player.GetComponent<Health>();
        }

        void OnEnable()
        {
            match.ScoreChanged += ShowKills;
            playerHealth.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            match.ScoreChanged -= ShowKills;
            playerHealth.Damaged -= OnDamaged;
        }

        void ShowKills() => killsText.text = $"Kills {player.Kills}";

        void OnDamaged(DamageInfo damage) => hurt = Mathf.Clamp01(hurt + 0.25f + damage.Amount / 100f);

        // Text is rebuilt only when it changes, because rebuilding it is slow on phones.
        void Update()
        {
            int seconds = Mathf.CeilToInt(match.TimeLeft);
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                timeText.text = $"{seconds / 60}:{seconds % 60:00}";
                timeText.color = seconds <= 10 ? hurtColor : Color.white;
            }
            ShowHealth();
            ShowDeath();
        }

        void ShowHealth()
        {
            float fraction = player.Health.Current / player.Health.Max;
            healthFill.anchorMax = new Vector2(fraction, 1f);
            healthImage.color = player.IsProtected ? protectedColor : Color.Lerp(hurtColor, healthyColor, fraction);
            int health = Mathf.CeilToInt(player.Health.Current);
            if (health != shownHealth)
            {
                shownHealth = health;
                healthText.text = health.ToString();
            }

            hurt = Mathf.MoveTowards(hurt, 0f, 1.5f * Time.deltaTime);
            hurtOverlay.enabled = hurt > 0f;
            Color color = hurtOverlay.color;
            color.a = hurt * 0.1f;
            hurtOverlay.color = color;
        }

        void ShowDeath()
        {
            bool dead = match.IsPlaying && !player.IsInPlay;
            if (deathPanel.activeSelf != dead)
            {
                deathPanel.SetActive(dead);
                crosshair.SetActive(!dead);
                shownRespawn = -1;
            }
            if (!dead) return;

            int respawn = Mathf.Max(1, Mathf.CeilToInt(player.RespawnLeft));
            if (respawn == shownRespawn) return;
            shownRespawn = respawn;
            Fighter killer = player.LastKiller;
            string cause = killer == null ? "You fell"
                : killer == player ? "You blew yourself up"
                : $"Killed by {killer.DisplayName}";
            deathText.text = $"{cause}\n<size=30>Back in {respawn}</size>";
        }
    }
}
