using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Bounces off surfaces, then explodes when its fuse runs out.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grenade : MonoBehaviour
    {
        static readonly Vector3 LineOfSightLift = Vector3.up * 0.2f;

        [SerializeField] float fuseSeconds = 2.5f;
        [SerializeField] float radius = 6f;
        [SerializeField] float maxDamage = 130f;
        [Tooltip("The speed it gives the body of someone it kills at close range.")]
        [SerializeField] float maxPush = 9f;
        [SerializeField] GameObject explosionPrefab;

        readonly Collider[] hits = new Collider[32];
        Rigidbody body;
        Collider ownCollider;
        PlayerCombat owner;
        PrefabPool pool;
        float fuseLeft;

        public int Bounces { get; private set; }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            ownCollider = GetComponent<Collider>();
        }

        public void Launch(PlayerCombat thrower, PrefabPool prefabPool, Vector3 velocity)
        {
            // The pool reuses grenades, so stop ignoring whoever threw this one last time.
            if (owner != null && owner.TryGetComponent(out Collider last)) Physics.IgnoreCollision(ownCollider, last, false);
            owner = thrower;
            pool = prefabPool;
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
            if (fuseLeft <= 0f) Explode();
        }

        void Explode()
        {
            Vector3 center = transform.position;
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
                if (health.TakeDamage(info) && health.gameObject != owner.gameObject) owner.ReportHit(!health.IsAlive);
            }
            pool.Get(explosionPrefab, center, Quaternion.identity);
            pool.Release(gameObject);
        }
    }
}
