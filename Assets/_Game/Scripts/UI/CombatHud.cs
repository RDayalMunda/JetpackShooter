using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Both guns with their ammo, its warnings, grenades, and a crosshair that changes colour when a hit lands.</summary>
    public class CombatHud : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;
        [Tooltip("One for each gun, in the order of their keys.")]
        [SerializeField] GunRow[] gunRows;
        [SerializeField] Text grenadeText;
        [Tooltip("On the touch buttons: what is thrown, and what the other button changes to.")]
        [SerializeField] Text throwLabel, switchLabel;
        [SerializeField] Image crosshair;
        [SerializeField] Color hitColor = new Color(1f, 0.6f, 0.1f);
        [SerializeField] Color killColor = new Color(1f, 0.15f, 0.1f);

        [Tooltip("Under the crosshair: how long fire still has to be held.")]
        [SerializeField] GameObject chargeBar;
        [SerializeField] RectTransform chargeFill;

        [Header("Low ammo")]
        [Tooltip("Near the crosshair: what to do about an empty gun.")]
        [SerializeField] Text hintText;
        [Tooltip("The warning starts at this part of the magazine.")]
        [SerializeField, Range(0f, 1f)] float lowFraction = 0.3f;
        [SerializeField] Color lowColor = new Color(1f, 0.6f, 0.1f);
        [SerializeField] Color emptyColor = new Color(1f, 0.2f, 0.15f);

        Color normalColor;
        float markerLeft;
        GrenadeSet shownGrenades;
        GrenadeKind shownKind;
        bool grenadesShown;

        void Awake() => normalColor = crosshair.color;
        void OnEnable() => combat.HitLanded += OnHitLanded;
        void OnDisable() => combat.HitLanded -= OnHitLanded;

        void OnHitLanded(bool killed)
        {
            markerLeft = killed ? 0.35f : 0.12f;
            crosshair.color = killed ? killColor : hitColor;
            crosshair.rectTransform.localScale = Vector3.one * 2f;
        }

        void ShowGuns()
        {
            bool empty = combat.Ammo == 0;
            bool low = combat.Ammo <= combat.CurrentWeapon.magazineSize * lowFraction;
            Color color = empty ? emptyColor : low ? lowColor : Color.white;
            if (low && !empty) color.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 8f);
            for (int slot = 0; slot < gunRows.Length; slot++)
            {
                bool inHand = slot == combat.CurrentSlot;
                gunRows[slot].Show(combat.GunIn(slot), inHand, inHand && combat.IsReloading, color);
            }

            string hint = !empty || combat.IsReloading ? ""
                : combat.Reserve > 0 ? "Reload"
                : combat.IsOutOfAmmo ? "Melee"
                : "Swap gun";
            if (hintText.text != hint) hintText.text = hint;
        }

        void ShowCharge()
        {
            float amount = combat.ChargeAmount;
            if (chargeBar.activeSelf != amount > 0f) chargeBar.SetActive(amount > 0f);
            if (amount > 0f) chargeFill.anchorMax = new Vector2(amount, 1f);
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

            ShowGuns();
            ShowCharge();
            // Text is rebuilt only when it changes, because rebuilding it is slow on phones.
            if (!grenadesShown || !shownGrenades.Equals(combat.Grenades) || shownKind != combat.SelectedGrenade) ShowGrenades();
        }

        void ShowGrenades()
        {
            grenadesShown = true;
            shownGrenades = combat.Grenades;
            shownKind = combat.SelectedGrenade;
            grenadeText.text = $"{Line(GrenadeKind.Frag)}\n{Line(GrenadeKind.Flash)}\n{Line(GrenadeKind.Mine)}";
            throwLabel.text = $"Throw\n{shownKind}";
            switchLabel.text = $"Use\n{combat.NextGrenade}";
        }

        string Line(GrenadeKind kind) =>
            kind == shownKind ? $"<b>> {kind} {shownGrenades[kind]}</b>" : $"<color=#FFFFFF90>{kind} {shownGrenades[kind]}</color>";
    }
}
