using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Bounces off surfaces, then goes off when its fuse runs out. The host's copy decides where
    /// that is and who gets hurt. The other copies wait for its answer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grenade : MonoBehaviour
    {
        const float MaxWait = 2f;
        static readonly Vector3 LineOfSightLift = Vector3.up * 0.2f;

        [SerializeField] GrenadeKind kind;
        [SerializeField] float fuseSeconds = 2.5f;
        [SerializeField] GameObject explosionPrefab;

        [Header("Frag only")]
        [SerializeField] float radius = 6f;
        [SerializeField] float maxDamage = 130f;
        [Tooltip("The speed it gives the body of someone it kills at close range.")]
        [SerializeField] float maxPush = 9f;

        readonly Collider[] hits = new Collider[32];
        Rigidbody body;
        Collider ownCollider;
        Fighter owner;
        PrefabPool pool;
        float fuseLeft;

        public int Bounces { get; private set; }
        public byte Number { get; private set; }
        public GameObject ExplosionPrefab => explosionPrefab;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            ownCollider = GetComponent<Collider>();
        }

        public void Launch(Fighter thrower, PrefabPool prefabPool, byte number, Vector3 velocity)
        {
            // The pool reuses grenades, so stop ignoring whoever threw this one last time.
            if (owner != null && owner.TryGetComponent(out Collider last)) Physics.IgnoreCollision(ownCollider, last, false);
            owner = thrower;
            pool = prefabPool;
            Number = number;
            if (owner.TryGetComponent(out Collider current)) Physics.IgnoreCollision(ownCollider, current, true);

            fuseLeft = fuseSeconds;
            Bounces = 0;
            body.position = transform.position;
            body.rotation = transform.rotation;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 12f;
        }

        void OnCollisionEnter() => Bounces++;

        void Update()
        {
            fuseLeft -= Time.deltaTime;
            if (fuseLeft > 0f) return;
            if (owner.Combat.Match.Decides) Explode();
            else if (fuseLeft < -MaxWait) Vanish();
        }

        public void Vanish()
        {
            owner.Combat.Forget(this);
            pool.Release(gameObject);
        }

        void Explode()
        {
            Vector3 center = transform.position;
            if (kind == GrenadeKind.Frag) HurtEveryoneNear(center);
            owner.Combat.Match.ReportExplosion(owner, kind, Number, center);
            owner.Combat.Explode(kind, Number, center);
        }

        void HurtEveryoneNear(Vector3 center)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, hits, Layers.Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].TryGetComponent(out Health health)) continue;

                Vector3 point = hits[i].bounds.center;
                bool blocked = Physics.Linecast(center + LineOfSightLift, point, out RaycastHit wall, Layers.Solid, QueryTriggerInteraction.Ignore)
                    && wall.collider != hits[i] && wall.collider != ownCollider;
                if (blocked) continue;

                float distance = Vector3.Distance(center, hits[i].ClosestPoint(center));
                float strength = Mathf.Clamp01(1f - distance / radius);
                var info = new DamageInfo
                {
                    Amount = maxDamage * strength,
                    Point = point,
                    Push = ((point - center).normalized + Vector3.up * 0.5f) * (maxPush * strength),
                    Attacker = owner.gameObject
                };
                owner.Combat.Match.Strike(owner, health, info, AttackKind.Grenade);
            }
        }
    }
}
