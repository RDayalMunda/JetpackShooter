using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Shows the current weapon in the hands of a body that other players look at.</summary>
    public class HeldWeapon : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;

        WeaponDefinition shown;
        GunModel model;
        readonly Kick recoil = new Kick();

        void OnEnable() => combat.Fired += OnFired;
        void OnDisable() => combat.Fired -= OnFired;
        void OnFired() => recoil.Add(1f, combat.CurrentWeapon.RecoilSeconds, 1f);

        void LateUpdate()
        {
            if (shown != combat.CurrentWeapon) Show(combat.CurrentWeapon);
            recoil.Update(Time.deltaTime);
            model.transform.localRotation = Quaternion.Euler(-recoil.Value * shown.gunKick, 0f, 0f);
            combat.HoldMuzzleAt(model.Muzzle);
        }

        void Show(WeaponDefinition weapon)
        {
            if (model != null) Destroy(model.gameObject);
            shown = weapon;
            recoil.Stop();
            model = Instantiate(weapon.model, transform);
        }
    }
}
