using UnityEngine;

namespace JetpackShooter
{
    public enum Ammunition { Bullets, Grenades, JetBubbles }

    [CreateAssetMenu(menuName = "Jetpack Shooter/Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        public string displayName = "Weapon";
        public GunModel model;
        [Tooltip("The model seen from the side, for the list of guns on the screen.")]
        public Sprite icon;
        public Ammunition fires;
        public bool automatic = true;
        [Tooltip("How much bots want this weapon. Higher is better.")]
        public int worth = 1;

        [Header("Shot")]
        [Tooltip("Of one bullet. Grenades have their own damage.")]
        public float damage = 20f;
        [Tooltip("Part of the damage left after each wall that the bullet goes through.")]
        [Range(0f, 1f)] public float damageKeptPerWall = 0.8f;
        [Min(0.02f)] public float secondsBetweenShots = 0.1f;
        [Tooltip("How long fire has to be held before the shot. Zero fires at once.")]
        [Min(0f)] public float chargeSeconds;
        [Min(1)] public int pelletsPerShot = 1;
        [Tooltip("Largest angle a bullet can stray without aiming, in degrees.")]
        public float spread = 0.6f;
        public float bulletSpeed = 63f;

        [Header("Recoil")]
        [Tooltip("How far a shot turns the view up, in degrees. It settles until the next shot is possible.")]
        public float viewKick = 1f;
        [Tooltip("How far a shot turns up the gun itself, in degrees.")]
        public float gunKick = 5f;

        [Header("Aiming")]
        [Tooltip("Largest angle a bullet can stray while aiming, in degrees.")]
        public float aimedSpread = 0.2f;
        [Tooltip("The camera's field of view while aiming. Smaller zooms in more.")]
        [Range(5f, 75f)] public float aimFieldOfView = 58f;
        [Min(0.01f)] public float aimSeconds = 0.18f;
        [Tooltip("While aiming, only the view through the scope is visible.")]
        public bool hasScope;

        [Header("Magazine")]
        [Min(1)] public int magazineSize = 30;
        [Tooltip("Spare bullets a full weapon comes with, besides the loaded magazine.")]
        [Min(0)] public int reserveSize = 60;
        public float reloadSeconds = 1.5f;

        /// <summary>As long as the wait for the next shot. Fast guns take a little longer, so that they climb.</summary>
        public float RecoilSeconds => Mathf.Max(secondsBetweenShots, 0.25f);
        public int FullSupply => magazineSize + reserveSize;
    }
}
