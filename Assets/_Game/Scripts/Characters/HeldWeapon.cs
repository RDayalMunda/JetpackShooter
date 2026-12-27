using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Shows the current weapon of a body that other players look at. The hands follow it.</summary>
    public class HeldWeapon : MonoBehaviour
    {
        [SerializeField] PlayerCombat combat;
        [Tooltip("Where the gun is, measured from the eyes: to the right, and the least and the most distance in front.")]
        [SerializeField] float right = 0.09f, nearest = 0.34f, furthest = 0.44f;
        [Tooltip("How far the back end of a long gun is in front of the eyes.")]
        [SerializeField] float shoulder = 0.1f;
        [Tooltip("The top of the gun is this far below the eyes.")]
        [SerializeField] float sightGap = 0.05f;

        WeaponDefinition shown;
        readonly Kick recoil = new Kick();

        public GunModel Model { get; private set; }

        void OnEnable() => combat.Fired += OnFired;
        void OnDisable() => combat.Fired -= OnFired;
        void OnFired() => recoil.Add(1f, combat.CurrentWeapon.RecoilSeconds, 1f);

        public void Aim(Vector3 eyes, Quaternion rotation)
        {
            if (shown != combat.CurrentWeapon) Show(combat.CurrentWeapon);
            recoil.Update(Time.deltaTime);
            Place(Model, eyes, rotation);
            Model.transform.localRotation = Quaternion.Euler(-recoil.Value * shown.gunKick, 0f, 0f);
            combat.HoldMuzzleAt(Model.Muzzle);
        }

        /// <summary>Holds a gun up to the eyes, looking along the rotation.</summary>
        public void Place(GunModel gun, Vector3 eyes, Quaternion rotation)
        {
            float scale = transform.localScale.z;
            var offset = new Vector3(right, -gun.Bounds.max.y * scale - sightGap, Mathf.Clamp(shoulder - gun.Bounds.min.z * scale, nearest, furthest));
            Vector3 forward = rotation * Vector3.forward;
            // Looking down, the gun would end up inside the chest.
            Vector3 clear = new Vector3(forward.x, 0f, forward.z).normalized * (Mathf.Max(0f, -forward.y) * 0.3f);
            transform.SetPositionAndRotation(eyes + clear + rotation * offset, rotation);
        }

        void Show(WeaponDefinition weapon)
        {
            if (Model != null) Destroy(Model.gameObject);
            shown = weapon;
            recoil.Stop();
            Model = Instantiate(weapon.model, transform);
        }
    }
}
