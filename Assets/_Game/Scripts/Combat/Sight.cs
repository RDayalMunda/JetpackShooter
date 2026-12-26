using UnityEngine;

namespace JetpackShooter
{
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
