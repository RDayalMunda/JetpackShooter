using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Everything that lies around to be taken. One place decides who gets what, so an item can
    /// never be taken twice.
    /// </summary>
    public class PickupField : MonoBehaviour
    {
        [SerializeField] Match match;
        [SerializeField] PrefabPool pool;
        [SerializeField] Pickup pickupPrefab;
        [Tooltip("What the spawner circles offer, each on one circle at a time. An empty entry means grenades.")]
        [SerializeField] WeaponDefinition[] circleItems;
        [SerializeField] int grenadesPerPack = 2;
        [SerializeField] float droppedSeconds = 30f;
        [Tooltip("Everyone has these pistols, so one that was replaced does not lie around for long.")]
        [SerializeField] float startingWeaponSeconds = 5f;
        [Tooltip("How close passing over something counts.")]
        [SerializeField] float reach = 1.2f;
        [Tooltip("How fast a dead fighter's things fly apart.")]
        [SerializeField] float scatterSpeed = 1.8f;

        readonly List<Pickup> items = new List<Pickup>();
        readonly List<WeaponDefinition> missing = new List<WeaponDefinition>();

        public IReadOnlyList<Pickup> Items => items;

        void Update()
        {
            if (!match.IsPlaying) return;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                Pickup item = items[i];
                foreach (Fighter fighter in match.Fighters)
                {
                    if (!fighter.IsInPlay || !IsOver(fighter.transform.position, item.transform.position)) continue;
                    item.Refill(fighter.Combat);
                    if (!item.isActiveAndEnabled) break;
                }
            }
        }

        bool IsOver(Vector3 feet, Vector3 item)
        {
            Vector3 gap = item - feet;
            if (Mathf.Abs(gap.y) > 1.5f) return false;
            gap.y = 0f;
            return gap.sqrMagnitude <= reach * reach;
        }

        /// <summary>Puts something in a circle that no other circle offers now.</summary>
        public Pickup PlaceMissing(Vector3 position, float seconds)
        {
            missing.Clear();
            foreach (WeaponDefinition choice in circleItems)
                if (!IsOffered(choice)) missing.Add(choice);
            // With more circles than kinds of items, some have to appear twice.
            if (missing.Count == 0) missing.AddRange(circleItems);

            WeaponDefinition weapon = missing[Random.Range(0, missing.Count)];
            return weapon != null
                ? Place(Gun.Full(weapon), 0, position, seconds, true)
                : Place(default, grenadesPerPack, position, seconds, true);
        }

        bool IsOffered(WeaponDefinition choice)
        {
            foreach (Pickup item in items)
                if (item.IsOnCircle && item.Gun.Definition == choice) return true;
            return false;
        }

        /// <summary>What a dead fighter carried falls from their body, except the pistols everyone starts with.</summary>
        public void DropAll(Fighter fighter)
        {
            PlayerCombat combat = fighter.Combat;
            for (int slot = 0; slot < 2; slot++)
            {
                Gun gun = combat.GunIn(slot);
                if (!combat.IsStartingWeapon(gun.Definition)) Scatter(fighter, gun, 0, slot * 120f);
            }
            Scatter(fighter, default, combat.Grenades, 240f);
        }

        void Scatter(Fighter fighter, Gun gun, int grenades, float angle)
        {
            Vector3 outwards = fighter.transform.rotation * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 velocity = fighter.Velocity * 0.4f + outwards * scatterSpeed + Vector3.up * 2f;
            Drop(gun, grenades, fighter.ChestPosition + outwards * 0.25f, velocity);
        }

        /// <summary>Lets a gun or grenades fall to the floor. Empty guns, and things over the drop, are lost.</summary>
        public void Drop(Gun gun, int grenades, Vector3 position, Vector3 velocity, bool isStartingWeapon = false)
        {
            bool nothing = gun.Definition != null ? gun.IsEmpty : grenades <= 0;
            if (nothing || !Physics.Raycast(position, Vector3.down, 40f, Layers.Solid, QueryTriggerInteraction.Ignore)) return;
            float seconds = isStartingWeapon ? startingWeaponSeconds : droppedSeconds;
            Place(gun, grenades, position, seconds, false).Throw(velocity);
        }

        Pickup Place(Gun gun, int grenades, Vector3 position, float seconds, bool floating)
        {
            Pickup item = pool.Get(pickupPrefab.gameObject, position, Quaternion.identity).GetComponent<Pickup>();
            item.Show(this, gun, grenades, seconds, floating);
            items.Add(item);
            return item;
        }

        public void Remove(Pickup item)
        {
            if (!items.Remove(item)) return;
            pool.Release(item.gameObject);
            item.NotifyRemoved();
        }
    }
}
