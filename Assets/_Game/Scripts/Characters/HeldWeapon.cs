using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Shows the current weapon in the hands of a body that other players look at.</summary>
    public class HeldWeapon : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;

        WeaponDefinition shown;
        GunModel model;

        void LateUpdate()
        {
            if (shown != combat.CurrentWeapon) Show(combat.CurrentWeapon);
            combat.HoldMuzzleAt(model.Muzzle);
        }

        void Show(WeaponDefinition weapon)
        {
            if (model != null) Destroy(model.gameObject);
            shown = weapon;
            model = Instantiate(weapon.model, transform);
        }
    }
}
