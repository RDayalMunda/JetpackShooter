using System;
using UnityEngine;

namespace JetpackShooter
{
    public enum BodyZone { Torso, Limb, Head }

    /// <summary>
    /// Where a bullet hits a fighter. It uses the blocks the body is drawn with, in the pose they
    /// are in right now, so what a player sees is what they hit. Walking, explosions and melee
    /// use the simpler capsule of the <see cref="CharacterController"/> instead.
    /// </summary>
    public class BodyShape : MonoBehaviour
    {
        /// <summary>The most a hit can multiply the damage of a gun by.</summary>
        public const float HeadDamage = 2f;
        const float LimbDamage = 0.8f;
        const float Reach = 1.6f; // no block is ever further than this from the middle

        [Serializable]
        public struct Part
        {
            [Tooltip("Scaled like the block it stands for, which is 1 meter wide without scaling.")]
            public Transform block;
            public BodyZone zone;
        }

        [SerializeField] Part[] parts;
        [Tooltip("Added around every block, in meters. It forgives a shot that only just misses.")]
        [SerializeField] float margin = 0.02f;

        public static float DamageFactor(BodyZone zone)
        {
            return zone == BodyZone.Head ? HeadDamage : zone == BodyZone.Limb ? LimbDamage : 1f;
        }

        /// <summary>The direction has a length of 1.</summary>
        public bool Raycast(Vector3 from, Vector3 direction, float maxDistance, out float distance, out Vector3 normal, out BodyZone zone)
        {
            distance = maxDistance;
            normal = -direction;
            zone = BodyZone.Torso;

            Vector3 toMiddle = transform.position + Vector3.up - from;
            float along = Mathf.Clamp(Vector3.Dot(toMiddle, direction), 0f, maxDistance);
            if ((toMiddle - direction * along).sqrMagnitude > Reach * Reach) return false;

            bool found = false;
            foreach (Part part in parts)
            {
                if (!HitsBlock(part.block, from, direction, distance, out float at, out Vector3 side)) continue;
                distance = at;
                normal = side;
                zone = part.zone;
                found = true;
            }
            return found;
        }

        bool HitsBlock(Transform block, Vector3 from, Vector3 direction, float maxDistance, out float distance, out Vector3 normal)
        {
            distance = 0f;
            normal = -direction;
            Vector3 size = block.lossyScale;
            Vector3 start = block.InverseTransformPoint(from);
            Vector3 step = block.InverseTransformVector(direction);
            float enter = 0f, leave = maxDistance;
            for (int axis = 0; axis < 3; axis++)
            {
                float half = 0.5f + margin / size[axis];
                if (Mathf.Abs(step[axis]) < 1e-6f)
                {
                    if (Mathf.Abs(start[axis]) > half) return false;
                    continue;
                }
                float near = (-half * Mathf.Sign(step[axis]) - start[axis]) / step[axis];
                float far = (half * Mathf.Sign(step[axis]) - start[axis]) / step[axis];
                if (near > enter)
                {
                    enter = near;
                    Vector3 side = Vector3.zero;
                    side[axis] = -Mathf.Sign(step[axis]);
                    normal = block.rotation * side;
                }
                leave = Mathf.Min(leave, far);
                if (enter > leave) return false;
            }
            distance = enter;
            return true;
        }
    }
}
