using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>The first thing in the way of a bullet: a fighter, or else a wall or a mine.</summary>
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
            if (Physics.Raycast(from, direction, out RaycastHit wall, distance, Layers.Shootable, QueryTriggerInteraction.Ignore))
                hit = new BulletHit { Point = wall.point, Normal = wall.normal, Distance = wall.distance, Wall = wall.collider };

            foreach (Fighter fighter in fighters)
            {
                if (fighter == ignore || !fighter.IsInPlay) continue;
                if (!fighter.Shape.Raycast(from, direction, hit.Distance, out float at, out Vector3 normal, out BodyZone zone)) continue;
                hit = new BulletHit { Point = from + direction * at, Normal = normal, Distance = at, Victim = fighter, Zone = zone };
            }
            return hit.Wall != null || hit.Victim != null;
        }

        /// <summary>The first fighter that a ball touches on its way, and where the ball is then.</summary>
        public static bool Touch(Vector3 from, Vector3 to, float radius, Fighter ignore, out Fighter touched, out Vector3 at)
        {
            touched = null;
            Vector3 way = to - from;
            // Something that lies still is checked where it is.
            Vector3 direction = way != Vector3.zero ? way.normalized : Vector3.down;
            float nearest = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(from, radius, direction, Hits, way.magnitude, 1 << Layers.Actors, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= nearest || !Hits[i].collider.TryGetComponent(out Fighter fighter)) continue;
                if (fighter == ignore || !fighter.IsInPlay) continue;
                nearest = Hits[i].distance;
                touched = fighter;
            }
            at = touched != null ? from + direction * nearest : to;
            return touched != null;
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
