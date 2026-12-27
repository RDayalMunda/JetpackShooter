using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Shows the held weapon in first person, with recoil, reload and switch motion.</summary>
    public class WeaponView : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;
        [SerializeField] PlayerInteraction interaction;
        [SerializeField] float recoilDistance = 0.06f;
        [Tooltip("While aiming, only this part of the recoil is left, so that the gun does not hide the target.")]
        [SerializeField] float aimedRecoil = 0.5f;
        [SerializeField] float loweredDistance = 0.25f;
        [SerializeField] float strikeDistance = 0.35f;
        [Tooltip("While aiming, the top of the gun is this far below the centre of the view.")]
        [SerializeField] float sightGap = 0.012f;
        [Tooltip("Longer guns are held further forward, so their back end stays out of the camera.")]
        [SerializeField] float maxLengthBehind = 0.45f;

        Vector3 restPosition, aimedPosition;
        WeaponDefinition shown;
        GunModel model;
        readonly Kick recoil = new Kick();
        float lowered, strike;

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
        void OnFired() => recoil.Add(1f, shown.RecoilSeconds, 1f);

        void LateUpdate()
        {
            if (shown != combat.CurrentWeapon) Show(combat.CurrentWeapon);

            recoil.Update(Time.deltaTime);
            float kick = recoil.Value * Mathf.Lerp(1f, aimedRecoil, combat.AimAmount);
            lowered = Mathf.MoveTowards(lowered, combat.IsReloading ? 1f : 0f, 5f * Time.deltaTime);
            strike = Mathf.MoveTowards(strike, 0f, 3.5f * Time.deltaTime);
            float thrust = Mathf.Sin(strike * Mathf.PI);
            model.gameObject.SetActive(!combat.IsScoped);
            Vector3 held = Vector3.Lerp(restPosition, aimedPosition, Mathf.SmoothStep(0f, 1f, combat.AimAmount));
            transform.localPosition = held + Vector3.forward * (thrust * strikeDistance) + Vector3.back * (kick * recoilDistance) + Vector3.down * (lowered * loweredDistance);
            transform.localRotation = Quaternion.Euler(lowered * 35f - kick * shown.gunKick, -thrust * 25f, 0f);
            combat.HoldMuzzleAt(model.Muzzle);
        }

        void Show(WeaponDefinition weapon)
        {
            if (model != null) Destroy(model.gameObject);
            shown = weapon;
            lowered = 1f;
            recoil.Stop();

            model = Instantiate(weapon.model, transform);
            Vector3 size = model.Bounds.size;
            model.transform.localPosition = Vector3.forward * Mathf.Max(0f, size.z * 0.5f - maxLengthBehind) - model.Bounds.center;
            aimedPosition = new Vector3(0f, -size.y * 0.5f * transform.localScale.y - sightGap, restPosition.z);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
