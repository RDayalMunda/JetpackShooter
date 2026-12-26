using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Shows the current weapon in the hands of a body that other players look at.</summary>
    public class HeldWeapon : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;

        WeaponDefinition shown;
        GameObject model;

        void LateUpdate()
        {
            if (shown == combat.CurrentWeapon) return;
            shown = combat.CurrentWeapon;
            if (model != null) Destroy(model);
            if (shown == null || shown.model == null) return;

            model = WeaponModel.Create(shown, transform, out _);
        }
    }
}
