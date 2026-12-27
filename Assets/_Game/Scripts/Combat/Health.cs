using System;
using UnityEngine;

namespace JetpackShooter
{
    public struct DamageInfo
    {
        public float Amount;
        public Vector3 Point;
        /// <summary>The speed this gives the body, if it kills.</summary>
        public Vector3 Push;
        public GameObject Attacker;
        /// <summary>What did it, for the kill message.</summary>
        public AttackKind Kind;
        /// <summary>The gun, for a bullet.</summary>
        public WeaponDefinition Weapon;
        /// <summary>The kind, for a grenade.</summary>
        public GrenadeKind Grenade;
        public bool Headshot;
    }

    public class Health : MonoBehaviour
    {
        [SerializeField] float max = 100f;
        [Tooltip("Seconds without damage before health comes back by itself.")]
        [SerializeField] float healDelay = 3f;
        [SerializeField] float healPerSecond = 5f;

        float healWait;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        public float Max => max;
        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;
        /// <summary>Ignores damage while this is on.</summary>
        public bool Invulnerable { get; set; }
        /// <summary>Never loses health, but can still fall out of the arena. For testing.</summary>
        public bool Immortal { get; set; }

        void Awake() => Current = max;

        /// <summary>
        /// Every device counts this for itself. They agree, because each hit from the host brings
        /// the exact health and starts the wait again.
        /// </summary>
        void Update()
        {
            if (!IsAlive || Current >= max) return;
            healWait -= Time.deltaTime;
            if (healWait <= 0f) Current = Mathf.Min(max, Current + healPerSecond * Time.deltaTime);
        }

        public void ResetToFull() => Current = max;
        public void Set(float health)
        {
            Current = health;
            healWait = healDelay;
        }

        /// <summary>Dies whatever the circumstances, for example by falling out of the arena.</summary>
        public void Kill() => Kill(default);

        public void Kill(DamageInfo damage)
        {
            if (!IsAlive) return;
            damage.Amount = Current;
            damage.Point = transform.position;
            Apply(damage, 0f);
        }

        /// <summary>Returns true if the damage was applied. Only the host calls this.</summary>
        public bool TakeDamage(in DamageInfo damage)
        {
            if (!IsAlive || Invulnerable || Immortal || damage.Amount <= 0f) return false;
            Apply(damage, Mathf.Max(0f, Current - damage.Amount));
            return true;
        }

        /// <summary>Shows damage that the host has already decided on.</summary>
        public void Apply(in DamageInfo damage, float healthLeft)
        {
            Set(healthLeft);
            Damaged?.Invoke(damage);
            if (!IsAlive) Died?.Invoke(damage);
        }
    }
}
