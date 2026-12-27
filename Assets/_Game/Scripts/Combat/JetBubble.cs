using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The slow bubble of the jet blocker. It does not hurt, but empties the jetpack of everyone it
    /// touches, and passes through them and through walls. Like a bullet, it flies on every device,
    /// and the shooter's own device reports whom it met.
    /// </summary>
    public class JetBubble : MonoBehaviour
    {
        const float PopSeconds = 0.12f;
        const float StartSize = 0.2f;

        [SerializeField] float radius = 0.8f;
        [SerializeField] float lifetime = 5f;
        [SerializeField] float growSeconds = 0.35f;

        /// <summary>Whoever stays inside is affected once, and again after leaving it.</summary>
        readonly List<Fighter> inside = new List<Fighter>();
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
            inside.Clear();
            inside.Add(shooter); // it comes out of their gun, which must not count
            transform.localScale = fullSize * StartSize;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (popLeft > 0f)
            {
                popLeft -= dt;
                transform.localScale = fullSize * Mathf.Lerp(1.3f, 1f, popLeft / PopSeconds);
                if (popLeft <= 0f) pool.Release(gameObject);
                return;
            }

            age += dt;
            float grown = Mathf.Lerp(StartSize, 1f, age / growSeconds);
            transform.localScale = fullSize * (grown * (1f + 0.05f * Mathf.Sin(age * 9f)));
            transform.position += transform.forward * (speed * dt);
            Touch(radius * grown);
            if (age >= lifetime) popLeft = PopSeconds;
        }

        void Touch(float reach)
        {
            foreach (Fighter fighter in owner.Match.Fighters)
            {
                bool touches = fighter.IsInPlay && Vector3.Distance(transform.position, fighter.ClosestPoint(transform.position)) < reach;
                if (!touches) inside.Remove(fighter);
                else if (!inside.Contains(fighter))
                {
                    inside.Add(fighter);
                    owner.Match.BlockJet(shooter, fighter);
                }
            }
        }
    }
}
