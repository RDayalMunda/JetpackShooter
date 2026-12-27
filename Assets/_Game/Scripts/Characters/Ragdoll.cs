using System;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The body a dead fighter leaves. It takes over their pose, falls, lies for a while and
    /// fades out. It is only for show: nothing in the match depends on where it ends up.
    /// </summary>
    public class Ragdoll : MonoBehaviour
    {
        const float LowestHeight = -30f;

        [Tooltip("The same character as the living body.")]
        [SerializeField] Transform model;
        [Tooltip("The bones that fall. The torso comes first.")]
        [SerializeField] Rigidbody[] parts;
        [SerializeField] CharacterSkin skin;
        [SerializeField] float lieSeconds = 10f;
        [SerializeField] float fadeSeconds = 1f;
        [Tooltip("A body lying still for this long stops using physics.")]
        [SerializeField] float stillSeconds = 1f;
        [SerializeField] float stillSpeed = 0.15f;

        Transform[] bones;
        Pose[] restPoses;
        CharacterJoint[] joints;
        PrefabPool pool;
        float age, still;
        bool resting;

        public Vector3 Center => parts[0].position;
        /// <summary>1 is solid, 0 is gone.</summary>
        public float Opacity => 1f - Mathf.Clamp01((age - lieSeconds) / fadeSeconds);

        void Awake()
        {
            skin.Dress();
            bones = model.GetComponentsInChildren<Transform>();
            joints = GetComponentsInChildren<CharacterJoint>();
            restPoses = Array.ConvertAll(bones, bone => new Pose(bone.localPosition, bone.localRotation));
        }

        /// <summary>The skeleton is the living body whose pose it takes over.</summary>
        public void Fall(PrefabPool prefabPool, Transform skeleton, Vector3 velocity, Vector3 push)
        {
            pool = prefabPool;
            age = still = 0f;
            skin.SetOpacity(1f);
            SetResting(false);
            CopyPose(skeleton, model);
            // The back is one stiff part, bent as it was, so the head and arms hang from where that puts them.
            foreach (CharacterJoint joint in joints)
                joint.connectedAnchor = joint.connectedBody.transform.InverseTransformPoint(joint.transform.position);
            foreach (Rigidbody body in parts)
            {
                body.position = body.transform.position;
                body.rotation = body.transform.rotation;
                body.linearVelocity = velocity;
                body.angularVelocity = Vector3.zero;
            }
            // Pushing only the torso makes the limbs trail behind.
            parts[0].linearVelocity += push;
        }

        static void CopyPose(Transform from, Transform to)
        {
            to.SetLocalPositionAndRotation(from.localPosition, from.localRotation);
            foreach (Transform bone in to)
            {
                Transform same = from.Find(bone.name);
                if (same != null) CopyPose(same, bone);
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= lieSeconds + fadeSeconds || Center.y < LowestHeight)
            {
                Release();
                return;
            }
            if (!resting) RestWhenStill();
            skin.SetOpacity(Opacity);
        }

        void RestWhenStill()
        {
            bool moving = false;
            foreach (Rigidbody part in parts) moving |= part.linearVelocity.sqrMagnitude > stillSpeed * stillSpeed;
            still = moving ? 0f : still + Time.deltaTime;
            if (still >= stillSeconds) SetResting(true);
        }

        void SetResting(bool value)
        {
            resting = value;
            foreach (Rigidbody part in parts) part.isKinematic = value;
        }

        void Release()
        {
            // Joints measure their limits from the pose they wake up in, so it goes back to the pool standing.
            SetResting(true);
            for (int i = 0; i < bones.Length; i++)
                bones[i].SetLocalPositionAndRotation(restPoses[i].position, restPoses[i].rotation);
            pool.Release(gameObject);
        }
    }
}
