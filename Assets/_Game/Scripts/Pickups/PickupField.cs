using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>One thing that a spawner circle can offer: a gun, or a set of one kind of throwable.</summary>
    [Serializable]
    public struct CircleItem
    {
        [Tooltip("Leave this empty for throwables.")]
        public WeaponDefinition weapon;
        public GrenadeKind throwable;

        public bool IsSameAs(Pickup item) => weapon != null ? item.Gun.Definition == weapon : !item.IsGun && item.Grenades[throwable] > 0;
    }

    /// <summary>
    /// Everything that lies around to be taken. The host's copy decides who gets what, so an item
    /// can never be taken twice, and the others show the same things.
    /// </summary>
    public class PickupField : MonoBehaviour
    {
        [SerializeField] Match match;
        [SerializeField] PrefabPool pool;
        [SerializeField] Pickup pickupPrefab;
        [SerializeField] SpawnerCircle[] circles;
        [Tooltip("What the spawner circles offer, each on one circle at a time.")]
        [SerializeField] CircleItem[] circleItems;
        [Tooltip("How many throwables a circle offers together.")]
        [SerializeField] int throwablesInSet = 3;
        [SerializeField] float droppedSeconds = 30f;
        [Tooltip("Everyone has these pistols, so one that was replaced does not lie around for long.")]
        [SerializeField] float startingWeaponSeconds = 5f;
        [Tooltip("How close passing over something counts.")]
        [SerializeField] float reach = 1.2f;
        [Tooltip("How fast a dead fighter's things fly apart.")]
        [SerializeField] float scatterSpeed = 1.8f;

        readonly List<Pickup> items = new List<Pickup>();
        readonly List<CircleItem> missing = new List<CircleItem>();

        ushort lastId;

        public IReadOnlyList<Pickup> Items => items;
        public IReadOnlyList<SpawnerCircle> Circles => circles;
        public bool Decides => match.Decides;

        public Pickup Find(ushort id) => items.Find(item => item.Id == id);

        void Update()
        {
            if (!match.IsPlaying || !Decides) return;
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
        public void PlaceMissing(SpawnerCircle circle, float seconds)
        {
            missing.Clear();
            foreach (CircleItem choice in circleItems)
                if (!IsOffered(choice)) missing.Add(choice);
            // With more circles than kinds of items, some have to appear twice.
            if (missing.Count == 0) missing.AddRange(circleItems);

            CircleItem chosen = missing[UnityEngine.Random.Range(0, missing.Count)];
            Gun gun = chosen.weapon != null ? Gun.Full(chosen.weapon) : default;
            GrenadeSet throwables = chosen.weapon != null ? default : GrenadeSet.Of(chosen.throwable, throwablesInSet);
            Pickup item = Place(++lastId, gun, throwables, circle.transform.position, Quaternion.identity, seconds, circle);
            match.Link.TellPlaced(item);
        }

        bool IsOffered(CircleItem choice)
        {
            foreach (Pickup item in items)
                if (item.IsOnCircle && choice.IsSameAs(item)) return true;
            return false;
        }

        /// <summary>What a dead fighter carried falls from their body, except the pistols everyone starts with.</summary>
        public void DropAll(Fighter fighter)
        {
            PlayerCombat combat = fighter.Combat;
            for (int slot = 0; slot < 2; slot++)
            {
                Gun gun = combat.GunIn(slot);
                if (!combat.IsStartingWeapon(gun.Definition)) Scatter(fighter, gun, default, slot * 120f);
            }
            Scatter(fighter, default, combat.Grenades, 240f);
        }

        void Scatter(Fighter fighter, Gun gun, GrenadeSet grenades, float angle)
        {
            Vector3 outwards = fighter.transform.rotation * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 velocity = fighter.Velocity * 0.4f + outwards * scatterSpeed + Vector3.up * 2f;
            Drop(gun, grenades, fighter.ChestPosition + outwards * 0.25f, velocity);
        }

        /// <summary>Lets a gun or grenades fall to the floor. Empty guns, and things over the drop, are lost.</summary>
        public void Drop(Gun gun, GrenadeSet grenades, Vector3 position, Vector3 velocity, bool isStartingWeapon = false)
        {
            bool nothing = gun.Definition != null ? gun.IsEmpty : grenades.Total == 0;
            if (nothing || !Physics.Raycast(position, Vector3.down, 40f, Layers.Solid, QueryTriggerInteraction.Ignore)) return;
            float seconds = isStartingWeapon ? startingWeaponSeconds : droppedSeconds;
            Pickup item = Place(++lastId, gun, grenades, position, Quaternion.identity, seconds, null);
            item.Throw(velocity);
            match.Link.TellPlaced(item);
        }

        /// <summary>Puts something in the arena. A guest's device does so when the host tells it to.</summary>
        public Pickup Place(ushort id, Gun gun, GrenadeSet grenades, Vector3 position, Quaternion rotation, float seconds, SpawnerCircle circle)
        {
            Pickup item = pool.Get(pickupPrefab.gameObject, position, rotation).GetComponent<Pickup>();
            item.Id = id;
            item.Show(this, gun, grenades, seconds, circle);
            items.Add(item);
            if (circle != null) circle.Offer();
            return item;
        }

        public void ReportSettled(Pickup item) => match.Link.TellSettled(item);
        public void ReportChanged(Pickup item) => match.Link.TellChanged(item);

        public void Remove(Pickup item)
        {
            if (!items.Remove(item)) return;
            pool.Release(item.gameObject);
            if (item.Circle != null) item.Circle.Empty();
            match.Link.TellRemoved(item);
        }
    }
}
