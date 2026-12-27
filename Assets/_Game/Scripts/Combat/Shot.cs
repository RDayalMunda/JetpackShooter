using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Everything needed to let the same bullets, or bubble, fly on every device.</summary>
    public struct Shot
    {
        public WeaponDefinition Weapon;
        public Vector3 Muzzle;
        public float Pitch, Yaw;
        /// <summary>Largest angle a bullet can stray, in degrees.</summary>
        public float Spread;
        /// <summary>Decides where each pellet strays to.</summary>
        public ushort Seed;
        public bool Scoped;
    }

    public enum AttackKind : byte { Bullet, Grenade, Melee, Execute, Cheat }

    public enum GiftKind : byte
    {
        Ammo, Grenades, Gun,
        /// <summary>A gun that is also taken in hand, whichever slot it is for.</summary>
        GunInHand,
        /// <summary>Grenades that are taken away.</summary>
        GrenadesLost
    }

    /// <summary>Something the host gave a fighter to carry, or took away.</summary>
    public struct Gift
    {
        public GiftKind Kind;
        /// <summary>The new gun, when it is one.</summary>
        public Gun Gun;
        /// <summary>Where the gun goes, or whose bullets these are.</summary>
        public int Slot;
        /// <summary>Bullets.</summary>
        public int Amount;
        public GrenadeSet Grenades;

        public bool HasGun => Kind == GiftKind.Gun || Kind == GiftKind.GunInHand;
    }
}
