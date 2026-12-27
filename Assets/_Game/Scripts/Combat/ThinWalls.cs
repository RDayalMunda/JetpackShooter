using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The walls that bullets go through. They all have a striped material in the arena, and the
    /// side or the angle they are hit from makes no difference, so a player can trust the stripes.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class ThinWalls
    {
        /// <summary>How many a bullet goes through. Walls that touch each other count as one.</summary>
        public const int MaxPerBullet = 3;
        // The floor and the outer walls are 1 meter thick.
        const float MaxThickness = 0.95f;
        const int MaxTouching = 4;

        static readonly Collider[] Touching = new Collider[8];

        /// <summary>Finds where a bullet comes out behind a wall, or behind several that touch each other.</summary>
        public static bool TryPass(in BulletHit hit, Vector3 direction, out Vector3 exit)
        {
            exit = hit.Point;
            Collider wall = hit.Wall;
            for (int i = 0; i < MaxTouching; i++)
            {
                if (!IsThin(wall)) return false;
                // Looks back from a point that is surely behind the wall.
                float beyond = wall.bounds.size.magnitude + 1f;
                if (!wall.Raycast(new Ray(exit + direction * beyond, -direction), out RaycastHit far, beyond)) return false;
                exit = far.point + direction * 0.01f;
                wall = FindWallAt(exit, wall);
                if (wall == null) return true;
            }
            return false;
        }

        /// <summary>Another wall that this point is inside of. After a flat angle, the last one is still very close.</summary>
        static Collider FindWallAt(Vector3 point, Collider except)
        {
            int count = Physics.OverlapSphereNonAlloc(point, 0.004f, Touching, Layers.Walls, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Touching[i] != except) return Touching[i];
            return null;
        }

        /// <summary>Only the thinnest side counts. Mines are not walls, but do not stop a bullet either.</summary>
        static bool IsThin(Collider wall)
        {
            if (wall.gameObject.layer == Layers.Mines) return true;
            if (!(wall is BoxCollider box)) return false;
            Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
            return Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) <= MaxThickness;
        }
    }
}
