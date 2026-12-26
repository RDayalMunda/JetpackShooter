using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>The first thing in the way of a bullet: a fighter, or else a wall.</summary>
    public struct BulletHit
    {
        public Vector3 Point, Normal;
        public float Distance;
        public Collider Wall;
        public Fighter Victim;
        public BodyZone Zone;
    }

    /// <summary>Raycasts that skip one character's own collider, which its eyes and gun are partly inside.</summary>
    public static class Sight
    {
        static readonly RaycastHit[] Hits = new RaycastHit[16];

        public static bool Raycast(Vector3 origin, Vector3 direction, float distance, Transform ignore, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, Hits, distance, Layers.Solid, QueryTriggerInteraction.Ignore);
            return Nearest(count, ignore, out nearest);
        }

        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction, float distance, Transform ignore, out RaycastHit nearest)
        {
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, Hits, distance, Layers.Solid, QueryTriggerInteraction.Ignore);
            return Nearest(count, ignore, out nearest);
        }

        /// <summary>What a bullet would hit. Fighters count with the shape of their body, not their capsule.</summary>
        public static bool Bullet(IReadOnlyList<Fighter> fighters, Vector3 from, Vector3 direction, float distance, Fighter ignore, out BulletHit hit)
        {
            hit = default;
            hit.Distance = distance;
            if (Physics.Raycast(from, direction, out RaycastHit wall, distance, Layers.Walls, QueryTriggerInteraction.Ignore))
                hit = new BulletHit { Point = wall.point, Normal = wall.normal, Distance = wall.distance, Wall = wall.collider };

            foreach (Fighter fighter in fighters)
            {
                if (fighter == ignore || !fighter.IsInPlay) continue;
                if (!fighter.Shape.Raycast(from, direction, hit.Distance, out float at, out Vector3 normal, out BodyZone zone)) continue;
                hit = new BulletHit { Point = from + direction * at, Normal = normal, Distance = at, Victim = fighter, Zone = zone };
            }
            return hit.Wall != null || hit.Victim != null;
        }

        static bool Nearest(int count, Transform ignore, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].transform == ignore || (found && Hits[i].distance >= nearest.distance)) continue;
                nearest = Hits[i];
                found = true;
            }
            return found;
        }
    }
}
