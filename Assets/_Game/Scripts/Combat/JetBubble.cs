using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The slow bubble of the jet blocker. It does not hurt, but empties the jetpack of the first
    /// fighter it touches. Like a bullet, it flies on every device, and the shooter's own device
    /// reports whom it met.
    /// </summary>
    public class JetBubble : MonoBehaviour
    {
        // Smaller than the bubble, so that it slips past corners and along floors.
        const float WallRadius = 0.12f;
        const float PopSeconds = 0.12f;

        [SerializeField] float radius = 0.4f;
        [SerializeField] float lifetime = 6f;
        [SerializeField] float growSeconds = 0.25f;

        PlayerCombat owner;
        Fighter shooter;
        PrefabPool pool;
        Vector3 fullSize;
        float speed, age, popLeft;

        void Awake() => fullSize = transform.localScale;

        public void Launch(PlayerCombat from, Fighter firedBy, PrefabPool prefabPool, float metersPerSecond)
        {
            owner = from;
            shooter = firedBy;
            pool = prefabPool;
            speed = metersPerSecond;
            age = popLeft = 0f;
            transform.localScale = fullSize * 0.3f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (popLeft > 0f)
            {
                popLeft -= dt;
                transform.localScale = fullSize * Mathf.Lerp(1.5f, 1f, popLeft / PopSeconds);
                if (popLeft <= 0f) pool.Release(gameObject);
                return;
            }

            age += dt;
            float wobble = 1f + 0.05f * Mathf.Sin(age * 9f);
            transform.localScale = fullSize * (Mathf.Lerp(0.3f, 1f, age / growSeconds) * wobble);

            Vector3 from = transform.position;
            float step = speed * dt;
            bool wall = Physics.SphereCast(from, WallRadius, transform.forward, out RaycastHit hit, step, Layers.Walls, QueryTriggerInteraction.Ignore);
            Vector3 to = from + transform.forward * (wall ? hit.distance : step);
            if (Sight.Touch(from, to, radius, shooter, out Fighter victim, out Vector3 at))
            {
                transform.position = at;
                owner.Match.BlockJet(shooter, victim);
                Pop();
                return;
            }
            transform.position = to;
            if (wall || age >= lifetime) Pop();
        }

        void Pop() => popLeft = PopSeconds;
    }
}
