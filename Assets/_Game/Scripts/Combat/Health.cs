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
    }

    public class Health : MonoBehaviour
    {
        [SerializeField] float max = 100f;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        public float Max => max;
        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;
        /// <summary>Ignores damage while this is on.</summary>
        public bool Invulnerable { get; set; }

        void Awake() => Current = max;

        public void ResetToFull() => Current = max;
        public void Set(float health) => Current = health;

        /// <summary>Dies whatever the circumstances, for example by falling out of the arena.</summary>
        public void Kill()
        {
            Invulnerable = false;
            TakeDamage(new DamageInfo { Amount = Current, Point = transform.position });
        }

        /// <summary>Returns true if the damage was applied. Only the host calls this.</summary>
        public bool TakeDamage(in DamageInfo damage)
        {
            if (!IsAlive || Invulnerable || damage.Amount <= 0f) return false;
            Apply(damage, Mathf.Max(0f, Current - damage.Amount));
            return true;
        }

        /// <summary>Shows damage that the host has already decided on.</summary>
        public void Apply(in DamageInfo damage, float healthLeft)
        {
            Current = healthLeft;
            Damaged?.Invoke(damage);
            if (!IsAlive) Died?.Invoke(damage);
        }
    }
}
