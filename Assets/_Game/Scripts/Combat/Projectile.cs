using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// A bullet that travels through the world. Each step checks the whole distance covered, so a
    /// fast bullet cannot skip a thin wall by accident. Bullets go through thin walls on purpose.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float gravity = 2f;
        [SerializeField] float lifetime = 3f;
        [SerializeField] GameObject impactPrefab;

        [Header("Trail, longer and wider for faster bullets")]
        [SerializeField] TrailRenderer trail;
        [Tooltip("The bullet speed that has exactly the trail below.")]
        [SerializeField] float normalSpeed = 63f;
        [SerializeField] float normalTrailSeconds = 0.08f;
        [SerializeField] float normalTrailWidth = 1f;

        [Header("Hitting someone")]
        [Tooltip("The speed it gives the body of someone it kills, for each point of damage.")]
        [SerializeField] float pushPerDamage = 0.05f;
        [SerializeField] float minPush = 2.5f;

        [Header("Going through walls")]
        [Tooltip("In meters, straight through. Everything thinner has a striped material in the arena. The floor and the outer walls are 1 meter thick.")]
        [SerializeField] float maxWallThickness = 0.95f;
        [Tooltip("The longest way through a wall that is hit at an angle.")]
        [SerializeField] float maxWayThrough = 3f;
        [Tooltip("Part of the damage left after each wall.")]
        [SerializeField, Range(0f, 1f)] float damageKept = 0.8f;
        [SerializeField] int maxWalls = 3;
        [Tooltip("After a wall, the trail stays at least this long and is at least this wide, like a sniper's, so that the way through can be seen.")]
        [SerializeField] float piercedTrailSeconds = 0.5f;
        [SerializeField] float piercedTrailWidth = 2.4f;

        PlayerCombat owner;
        Fighter shooter;
        WeaponDefinition weapon;
        PrefabPool pool;
        Vector3 velocity;
        float damage, age, trailLeft;
        int wallsLeft;
        bool spent;

        public void Launch(PlayerCombat from, PrefabPool prefabPool, WeaponDefinition firedWith)
        {
            owner = from;
            shooter = from.GetComponent<Fighter>();
            weapon = firedWith;
            pool = prefabPool;
            damage = weapon.damage;
            velocity = transform.forward * weapon.bulletSpeed;
            wallsLeft = maxWalls;
            age = 0f;
            spent = false;
            float fast = weapon.bulletSpeed / normalSpeed;
            trail.time = normalTrailSeconds * fast * fast;
            trail.widthMultiplier = normalTrailWidth * fast;
            trail.Clear();
            trail.AddPosition(transform.position);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (spent)
            {
                trailLeft -= dt;
                if (trailLeft <= 0f) pool.Release(gameObject);
                return;
            }

            age += dt;
            velocity += Vector3.down * (gravity * dt);
            Vector3 direction = velocity.normalized;
            Vector3 from = transform.position;
            float left = velocity.magnitude * dt;
            while (left > 0f && Sight.Bullet(owner.Match.Fighters, from, direction, left, shooter, out BulletHit hit))
            {
                Hit(hit, direction);
                if (!TryPierce(hit, direction, out Vector3 exit))
                {
                    transform.position = hit.Point;
                    Finish();
                    return;
                }
                left -= Vector3.Distance(from, exit);
                from = exit;
            }

            transform.SetPositionAndRotation(from + direction * Mathf.Max(left, 0f), Quaternion.LookRotation(direction));
            if (age >= lifetime) Finish();
        }

        void Hit(in BulletHit hit, Vector3 direction)
        {
            if (hit.Victim != null)
            {
                Vector3 push = direction * (minPush + damage * pushPerDamage);
                float amount = damage * BodyShape.DamageFactor(hit.Zone);
                var info = new DamageInfo { Amount = amount, Point = hit.Point, Push = push, Attacker = owner.gameObject, Headshot = hit.Zone == BodyZone.Head };
                owner.Match.Strike(shooter, hit.Victim.Health, info, AttackKind.Bullet, weapon);
            }
            else if (hit.Wall.TryGetComponent(out Mine mine))
            {
                owner.Match.SetOff(shooter, mine);
            }
            pool.Get(impactPrefab, hit.Point + hit.Normal * 0.02f, Quaternion.LookRotation(hit.Normal));
        }

        /// <summary>Finds where the bullet comes out of a wall, if the wall is thin enough.</summary>
        bool TryPierce(in BulletHit hit, Vector3 direction, out Vector3 exit)
        {
            exit = default;
            if (wallsLeft <= 0 || hit.Wall == null) return false;

            // The angle does not matter, so a player can trust the stripes on thin walls.
            if (!FindFarSide(hit, -hit.Normal, maxWallThickness, out _)) return false;
            if (!FindFarSide(hit, direction, maxWayThrough, out RaycastHit far)) return false;
            exit = far.point + direction * 0.01f;
            // Another wall may stand directly behind it.
            if (Physics.CheckSphere(exit, 0.004f, Layers.Walls, QueryTriggerInteraction.Ignore)) return false;

            wallsLeft--;
            damage *= damageKept;
            trail.time = Mathf.Max(trail.time, piercedTrailSeconds);
            trail.widthMultiplier = Mathf.Max(trail.widthMultiplier, piercedTrailWidth);
            pool.Get(impactPrefab, exit, Quaternion.LookRotation(direction));
            return true;
        }

        /// <summary>
        /// Looks back from behind the wall. A thicker wall would contain the starting point, and
        /// then there is nothing to find.
        /// </summary>
        static bool FindFarSide(in BulletHit hit, Vector3 direction, float distance, out RaycastHit far) =>
            hit.Wall.Raycast(new Ray(hit.Point + direction * distance, -direction), out far, distance);

        /// <summary>The trail has to fade before the bullet can be used again.</summary>
        void Finish()
        {
            spent = true;
            trailLeft = trail.time;
        }
    }
}
