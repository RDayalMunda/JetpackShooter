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
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const float LowestHeight = -30f;

        [Serializable]
        public struct Part
        {
            public Rigidbody body;
            [Tooltip("What this part follows on the living body. Empty for the body itself.")]
            public string bone;
            [Tooltip("Position measured from that bone.")]
            public Vector3 offset;
        }

        [Serializable]
        public struct Skin
        {
            public Renderer renderer;
            public Material solid, fading;
        }

        [Tooltip("The torso comes first.")]
        [SerializeField] Part[] parts;
        [SerializeField] Skin[] skins;
        [SerializeField] float lieSeconds = 10f;
        [SerializeField] float fadeSeconds = 1f;
        [Tooltip("A body lying still for this long stops using physics.")]
        [SerializeField] float stillSeconds = 1f;
        [SerializeField] float stillSpeed = 0.15f;

        Pose[] restPoses;
        MaterialPropertyBlock block;
        PrefabPool pool;
        float age, still;
        bool fading, resting;

        public Vector3 Center => parts[0].body.position;
        /// <summary>1 is solid, 0 is gone.</summary>
        public float Opacity => 1f - Mathf.Clamp01((age - lieSeconds) / fadeSeconds);

        void Awake()
        {
            block = new MaterialPropertyBlock();
            restPoses = new Pose[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Transform part = parts[i].body.transform;
                restPoses[i] = new Pose(part.localPosition, part.localRotation);
            }
        }

        /// <summary>Without a skeleton it falls from a plain standing pose.</summary>
        public void Fall(PrefabPool prefabPool, Transform skeleton, Vector3 velocity, Vector3 push)
        {
            pool = prefabPool;
            age = still = 0f;
            SetFading(false);
            SetResting(false);
            for (int i = 0; i < parts.Length; i++)
            {
                Rigidbody body = parts[i].body;
                Transform bone = skeleton == null || parts[i].bone == "" ? skeleton : skeleton.Find(parts[i].bone);
                if (bone != null) body.transform.SetPositionAndRotation(bone.TransformPoint(parts[i].offset), bone.rotation);
                body.position = body.transform.position;
                body.rotation = body.transform.rotation;
                body.linearVelocity = velocity;
                body.angularVelocity = Vector3.zero;
            }
            // Pushing only the torso makes the limbs trail behind.
            parts[0].body.linearVelocity += push;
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
            if (age < lieSeconds) return;
            if (!fading) SetFading(true);
            foreach (Skin skin in skins)
            {
                Color color = skin.fading.GetColor(BaseColor);
                color.a *= Opacity;
                block.SetColor(BaseColor, color);
                skin.renderer.SetPropertyBlock(block);
            }
        }

        void RestWhenStill()
        {
            bool moving = false;
            foreach (Part part in parts) moving |= part.body.linearVelocity.sqrMagnitude > stillSpeed * stillSpeed;
            still = moving ? 0f : still + Time.deltaTime;
            if (still >= stillSeconds) SetResting(true);
        }

        void SetResting(bool value)
        {
            resting = value;
            foreach (Part part in parts) part.body.isKinematic = value;
        }

        void SetFading(bool value)
        {
            fading = value;
            foreach (Skin skin in skins)
            {
                skin.renderer.sharedMaterial = value ? skin.fading : skin.solid;
                if (!value) skin.renderer.SetPropertyBlock(null);
            }
        }

        void Release()
        {
            // Joints measure their limits from the pose they wake up in, so it goes back to the pool standing.
            SetResting(true);
            for (int i = 0; i < parts.Length; i++)
                parts[i].body.transform.SetLocalPositionAndRotation(restPoses[i].position, restPoses[i].rotation);
            pool.Release(gameObject);
        }
    }
}
