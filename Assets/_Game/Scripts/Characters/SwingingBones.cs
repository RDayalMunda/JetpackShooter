using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Lets the hair, capes and other loose parts of a character swing. Each bone is pulled
    /// back to the way it was made, by its own stiffness, and stays outside of the head and back.
    /// It is only for show and runs after the body has its pose.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class SwingingBones : MonoBehaviour
    {
        const float Stiffness = 90f, Damping = 9f, AirDrag = 1.5f, Gravity = 4f;
        const float HeadRadius = 0.115f, BackRadius = 0.125f, LooseEnd = 0.1f;
        const float LongestStep = 0.05f, TeleportDistance = 2f;

        class Link
        {
            public Transform bone;
            public Quaternion rest;
            /// <summary>Its far end, measured from the bone.</summary>
            public Vector3 end;
            public float length, headRadius, backRadius;
            public Vector3 tip, velocity, start, wanted, carried;
        }

        readonly List<Link> links = new List<Link>();
        Transform head, chest, hips;
        bool started;

        /// <summary>The bones come after the bones they hang on, and are still in the pose they were made in.</summary>
        public void Begin(List<Transform> bones, Transform headBone, Transform chestBone, Transform hipsBone)
        {
            head = headBone;
            chest = chestBone;
            hips = hipsBone;
            foreach (Transform bone in bones)
            {
                Transform next = bones.Find(other => other.parent == bone);
                Vector3 end = next != null ? next.localPosition
                    : bones.Contains(bone.parent) ? bone.localPosition.normalized * Mathf.Max(bone.localPosition.magnitude, 0.02f)
                    : Vector3.down * LooseEnd;
                if (end.sqrMagnitude < 0.0001f) end = Vector3.down * LooseEnd;
                links.Add(new Link { bone = bone, rest = bone.localRotation, end = end, length = end.magnitude });
            }
        }

        void OnEnable() => started = false;

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, LongestStep);
            foreach (Link link in links)
            {
                link.bone.localRotation = link.rest;
                Vector3 start = link.bone.position, wanted = link.bone.TransformPoint(link.end);
                if (!started)
                {
                    // Hair that was made close to the body may stay that close.
                    link.headRadius = Mathf.Min(HeadRadius, Vector3.Distance(wanted, HeadCenter) * 0.95f);
                    link.backRadius = Mathf.Min(BackRadius, Vector3.Distance(wanted, NearestBack(wanted)) * 0.95f);
                }
                if (!started || (start - link.start).sqrMagnitude > TeleportDistance * TeleportDistance)
                {
                    link.tip = wanted;
                    link.velocity = link.carried = Vector3.zero;
                    link.start = start;
                    link.wanted = wanted;
                }

                // A spring with some of the damping of the body it hangs on, and some of the still air
                // around it. Dividing by the forces to come keeps it calm at any frame rate.
                link.velocity = (link.velocity + (wanted - link.tip) * (Stiffness * dt) + Vector3.down * (Gravity * dt) + (wanted - link.wanted) * Damping)
                    / (1f + (Damping + AirDrag) * dt + Stiffness * dt * dt);
                Vector3 tip = link.tip + link.velocity * dt;
                tip = PushOut(tip, HeadCenter, link.headRadius);
                tip = PushOut(tip, NearestBack(tip), link.backRadius);
                tip = start + (tip - start).normalized * link.length;
                if (dt > 0f)
                {
                    // The length cannot change, so only the movement around the start remains. The body
                    // may move in steps longer than a frame, so its speed is evened out.
                    Vector3 way = (tip - start) / link.length;
                    link.carried = Vector3.Lerp(link.carried, (start - link.start) / dt, 1f - Mathf.Exp(-12f * dt));
                    link.velocity -= way * Vector3.Dot(link.velocity - link.carried, way);
                }
                link.tip = tip;
                link.start = start;
                link.wanted = wanted;
                link.bone.rotation = Quaternion.FromToRotation(wanted - start, tip - start) * link.bone.rotation;
            }
            started = true;
        }

        Vector3 HeadCenter => head.position + (head.position - chest.position).normalized * 0.1f;

        Vector3 NearestBack(Vector3 point)
        {
            Vector3 from = hips.position, way = chest.position + (chest.position - from) * 0.3f - from;
            return from + way * Mathf.Clamp01(Vector3.Dot(point - from, way) / way.sqrMagnitude);
        }

        static Vector3 PushOut(Vector3 point, Vector3 center, float radius)
        {
            Vector3 away = point - center;
            return away.sqrMagnitude < radius * radius ? center + away.normalized * radius : point;
        }
    }
}
