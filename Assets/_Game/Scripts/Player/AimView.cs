using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Zooms the player's camera while aiming, and shows the scope of a sniper.</summary>
    public class AimView : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] PlayerCombat combat;
        [SerializeField] LocalPlayerInput input;
        [Tooltip("Blacks out everything outside the scope.")]
        [SerializeField] GameObject scope;

        float normalFieldOfView;

        void Awake()
        {
            normalFieldOfView = view.fieldOfView;
            scope.SetActive(false);
        }

        void LateUpdate()
        {
            WeaponDefinition weapon = combat.CurrentWeapon;
            bool scoped = combat.IsScoped;
            // A scope zooms all at once, when the eye reaches it.
            float zoomed = weapon.hasScope && !scoped ? normalFieldOfView * 0.8f : weapon.aimFieldOfView;
            float amount = Mathf.SmoothStep(0f, 1f, combat.AimAmount);
            view.fieldOfView = scoped ? zoomed : Mathf.Lerp(normalFieldOfView, zoomed, amount);
            if (scope.activeSelf != scoped) scope.SetActive(scoped);

            // The same finger movement moves the picture equally far at every zoom.
            input.LookScale = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(normalFieldOfView * 0.5f * Mathf.Deg2Rad);
        }
    }
}
