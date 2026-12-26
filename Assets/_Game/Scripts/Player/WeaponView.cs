using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Shows the held weapon in first person, with recoil, reload and switch motion.</summary>
    public class WeaponView : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;
        [SerializeField] PlayerInteraction interaction;
        [SerializeField] float recoilDistance = 0.06f;
        [SerializeField] float recoilAngle = 4f;
        [SerializeField] float recoverSpeed = 12f;
        [SerializeField] float loweredDistance = 0.25f;
        [SerializeField] float strikeDistance = 0.35f;
        [Tooltip("While aiming, the top of the gun is this far below the centre of the view.")]
        [SerializeField] float sightGap = 0.012f;
        [Tooltip("Longer guns are held further forward, so their back end stays out of the camera.")]
        [SerializeField] float maxLengthBehind = 0.45f;

        Vector3 restPosition, aimedPosition;
        WeaponDefinition shown;
        GameObject model;
        float recoil, lowered, strike;

        void Awake() => restPosition = transform.localPosition;

        void OnEnable()
        {
            combat.Fired += OnFired;
            combat.MeleeSwung += OnStruck;
            interaction.Executed += OnStruck;
        }

        void OnDisable()
        {
            combat.Fired -= OnFired;
            combat.MeleeSwung -= OnStruck;
            interaction.Executed -= OnStruck;
        }

        void OnStruck() => strike = 1f;
        void OnFired() => recoil = 1f;

        void LateUpdate()
        {
            if (shown != combat.CurrentWeapon) Show(combat.CurrentWeapon);

            recoil = Mathf.MoveTowards(recoil, 0f, recoverSpeed * Time.deltaTime);
            lowered = Mathf.MoveTowards(lowered, combat.IsReloading ? 1f : 0f, 5f * Time.deltaTime);
            strike = Mathf.MoveTowards(strike, 0f, 3.5f * Time.deltaTime);
            float thrust = Mathf.Sin(strike * Mathf.PI);
            if (model != null) model.SetActive(!combat.IsScoped);
            Vector3 held = Vector3.Lerp(restPosition, aimedPosition, Mathf.SmoothStep(0f, 1f, combat.AimAmount));
            transform.localPosition = held + Vector3.forward * (thrust * strikeDistance) + Vector3.back * (recoil * recoilDistance) + Vector3.down * (lowered * loweredDistance);
            transform.localRotation = Quaternion.Euler(lowered * 35f - recoil * recoilAngle, -thrust * 25f, 0f);
        }

        void Show(WeaponDefinition weapon)
        {
            if (model != null) Destroy(model);
            shown = weapon;
            lowered = 1f;
            if (weapon == null || weapon.model == null) return;

            model = WeaponModel.Create(weapon, transform, out Vector3 size);
            model.transform.localPosition += Vector3.forward * Mathf.Max(0f, size.z * 0.5f - maxLengthBehind);
            aimedPosition = new Vector3(0f, -size.y * 0.5f * transform.localScale.y - sightGap, restPosition.z);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
