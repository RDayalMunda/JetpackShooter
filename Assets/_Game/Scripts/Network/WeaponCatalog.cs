using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Every weapon in a fixed order, so that a small number can stand for it on the network.</summary>
    [CreateAssetMenu(menuName = "Jetpack Shooter/Weapon Catalog")]
    public class WeaponCatalog : ScriptableObject
    {
        public const byte None = 255;

        [SerializeField] WeaponDefinition[] weapons;

        public IReadOnlyList<WeaponDefinition> Weapons => weapons;

        public byte NumberOf(WeaponDefinition weapon)
        {
            int index = Array.IndexOf(weapons, weapon);
            return index < 0 ? None : (byte)index;
        }

        public WeaponDefinition Find(byte number) => number < weapons.Length ? weapons[number] : null;

        public PackedGun Pack(Gun gun) => new PackedGun { Weapon = NumberOf(gun.Definition), Loaded = (byte)gun.Loaded, Spare = (byte)gun.Spare };
        public Gun Unpack(PackedGun gun) => new Gun { Definition = Find(gun.Weapon), Loaded = gun.Loaded, Spare = gun.Spare };
    }
}
