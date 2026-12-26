using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Ammo with its warnings, grenade count, and a crosshair that changes colour when a hit lands.</summary>
    public class CombatHud : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;
        [SerializeField] Text ammoText;
        [SerializeField] Text grenadeText;
        [SerializeField] Image crosshair;
        [SerializeField] Color hitColor = new Color(1f, 0.6f, 0.1f);
        [SerializeField] Color killColor = new Color(1f, 0.15f, 0.1f);

        [Header("Low ammo")]
        [Tooltip("Near the crosshair: what to do about an empty gun.")]
        [SerializeField] Text hintText;
        [Tooltip("The warning starts at this part of the magazine.")]
        [SerializeField, Range(0f, 1f)] float lowFraction = 0.3f;
        [SerializeField] Color lowColor = new Color(1f, 0.6f, 0.1f);
        [SerializeField] Color emptyColor = new Color(1f, 0.2f, 0.15f);

        Color normalColor;
        float markerLeft;
        int shownAmmo = -1, shownReserve = -1, shownGrenades = -1;
        bool shownReloading;
        WeaponDefinition shownWeapon;

        void Awake() => normalColor = crosshair.color;
        void OnEnable() => combat.HitLanded += OnHitLanded;
        void OnDisable() => combat.HitLanded -= OnHitLanded;

        void OnHitLanded(bool killed)
        {
            markerLeft = killed ? 0.35f : 0.12f;
            crosshair.color = killed ? killColor : hitColor;
            crosshair.rectTransform.localScale = Vector3.one * 2f;
        }

        void ShowWarning()
        {
            bool empty = combat.Ammo == 0;
            bool low = combat.Ammo <= combat.CurrentWeapon.magazineSize * lowFraction;
            Color color = empty ? emptyColor : low ? lowColor : Color.white;
            if (low && !empty) color.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 8f);
            ammoText.color = color;

            string hint = !empty || combat.IsReloading ? ""
                : combat.Reserve > 0 ? "Reload"
                : combat.IsOutOfAmmo ? "Melee"
                : "Swap gun";
            if (hintText.text != hint) hintText.text = hint;
        }

        void Update()
        {
            if (markerLeft > 0f)
            {
                markerLeft -= Time.deltaTime;
                if (markerLeft <= 0f)
                {
                    crosshair.color = normalColor;
                    crosshair.rectTransform.localScale = Vector3.one;
                }
            }

            ShowWarning();

            // Text is rebuilt only when it changes, because rebuilding it is slow on phones.
            if (shownAmmo != combat.Ammo || shownReserve != combat.Reserve || shownReloading != combat.IsReloading || shownWeapon != combat.CurrentWeapon)
            {
                shownAmmo = combat.Ammo;
                shownReserve = combat.Reserve;
                shownReloading = combat.IsReloading;
                shownWeapon = combat.CurrentWeapon;
                string count = shownReloading ? "Reloading"
                    : shownAmmo + shownReserve == 0 ? "Empty"
                    : $"{shownAmmo} / {shownReserve}";
                ammoText.text = $"{shownWeapon.displayName}\n{count}";
            }
            if (shownGrenades != combat.Grenades)
            {
                shownGrenades = combat.Grenades;
                grenadeText.text = $"Grenades\n{shownGrenades}";
            }
        }
    }
}
