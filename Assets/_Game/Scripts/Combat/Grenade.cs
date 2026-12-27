using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Bounces off surfaces, then goes off when its fuse runs out. The host's copy decides where
    /// that is and who gets hurt. The other copies wait for its answer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class Grenade : MonoBehaviour
    {
        const float MaxWait = 2f;

        [SerializeField] GrenadeKind kind;
        [SerializeField] float fuseSeconds = 2.5f;
        [Tooltip("Goes off at once when it touches anyone but its owner.")]
        [SerializeField] bool explodesOnTouch;
        [SerializeField] GameObject explosionPrefab;

        [Header("Not for flash grenades")]
        [SerializeField] float radius = 6f;
        [Tooltip("Up to this distance it does its full damage.")]
        [SerializeField] float fullDamageDistance;
        [SerializeField] float maxDamage = 130f;
        [Tooltip("The speed it gives the body of someone it kills at close range.")]
        [SerializeField] float maxPush = 9f;

        readonly Collider[] hits = new Collider[32];
        Collider ownCollider;
        PrefabPool pool;
        Vector3 lastPosition;
        float fuseLeft, size;
        bool bumped;

        public Fighter Owner { get; private set; }
        public int Bounces { get; private set; }
        public byte Number { get; private set; }
        public GrenadeKind Kind => kind;
        public GameObject ExplosionPrefab => explosionPrefab;
        protected Rigidbody Body { get; private set; }
        protected bool Decides => Owner.Combat.Match.Decides;
        /// <summary>From here it looks for victims, a little off the surface it lies on.</summary>
        protected virtual Vector3 BlastCenter => transform.position + Vector3.up * 0.2f;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            ownCollider = GetComponent<Collider>();
            size = GetComponent<SphereCollider>().radius * transform.localScale.x;
        }

        public virtual void Launch(Fighter thrower, PrefabPool prefabPool, byte number, Vector3 velocity)
        {
            // The pool reuses grenades, so stop ignoring whoever threw this one last time.
            if (Owner != null && Owner.TryGetComponent(out Collider last)) Physics.IgnoreCollision(ownCollider, last, false);
            Owner = thrower;
            pool = prefabPool;
            Number = number;
            if (Owner.TryGetComponent(out Collider current)) Physics.IgnoreCollision(ownCollider, current, true);

            fuseLeft = fuseSeconds;
            Bounces = 0;
            bumped = false;
            lastPosition = transform.position;
            Body.isKinematic = false;
            Body.position = transform.position;
            Body.rotation = transform.rotation;
            Body.linearVelocity = velocity;
            Body.angularVelocity = Random.insideUnitSphere * 12f;
        }

        protected virtual void OnCollisionEnter(Collision collision)
        {
            Bounces++;
            bumped |= collision.collider.TryGetComponent(out Fighter _);
        }

        void Update()
        {
            if (explodesOnTouch && Decides && TouchesSomeone()) Explode();
            else Wait();
        }

        /// <summary>Counts down to the explosion.</summary>
        protected virtual void Wait()
        {
            fuseLeft -= Time.deltaTime;
            if (fuseLeft > 0f) return;
            if (Decides) Explode();
            else if (fuseLeft < -MaxWait) Vanish();
        }

        /// <summary>
        /// Checks the whole way since the last frame, because a launched grenade is fast. It may
        /// also have bounced off someone in between.
        /// </summary>
        bool TouchesSomeone()
        {
            Vector3 from = lastPosition;
            lastPosition = transform.position;
            return bumped || Sight.Touch(from, lastPosition, size + 0.03f, Owner, out _, out _);
        }

        public void Vanish()
        {
            Owner.Combat.Forget(this);
            pool.Release(gameObject);
        }

        /// <summary>Only the host calls this. The others are told.</summary>
        public void Explode()
        {
            Vector3 center = transform.position;
            if (kind != GrenadeKind.Flash) HurtEveryoneNear(center);
            Owner.Combat.Match.ReportExplosion(Owner, kind, Number, center);
            Owner.Combat.Explode(kind, Number, center);
        }

        /// <summary>False when something between them takes the blast.</summary>
        protected virtual bool Reaches(Fighter fighter)
        {
            Collider target = fighter.Hitbox;
            return !Physics.Linecast(BlastCenter, target.bounds.center, out RaycastHit wall, Layers.Solid, QueryTriggerInteraction.Ignore)
                || wall.collider == target || wall.collider == ownCollider;
        }

        void HurtEveryoneNear(Vector3 center)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, hits, Layers.Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].TryGetComponent(out Fighter fighter)) continue;

                Vector3 point = hits[i].bounds.center;
                if (!Reaches(fighter)) continue;

                float distance = Vector3.Distance(center, hits[i].ClosestPoint(center));
                float strength = Mathf.InverseLerp(radius, fullDamageDistance, distance);
                var info = new DamageInfo
                {
                    Amount = maxDamage * strength,
                    Point = point,
                    Push = ((point - center).normalized + Vector3.up * 0.5f) * (maxPush * strength),
                    Attacker = Owner.gameObject,
                    Grenade = kind
                };
                Owner.Combat.Match.Strike(Owner, fighter.Health, info, AttackKind.Grenade);
            }
        }
    }
}
