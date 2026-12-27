using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace JetpackShooter
{
    /// <summary>
    /// The grey stripes that bullets leave behind, which lead back to whoever fired. All of them are
    /// one mesh and one draw call, and the graphics card does the fading, so many cost little on a phone.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class BulletSmoke : MonoBehaviour
    {
        /// <summary>Bullets add a piece each time they have flown this far.</summary>
        public const float PieceLength = 6f;

        // When all are in use, a new piece replaces the oldest.
        const int MaxPieces = 3000, Corners = 4;

        static readonly int NowId = Shader.PropertyToID("_Now"), SecondsId = Shader.PropertyToID("_Seconds");

        [Tooltip("How long a stripe takes to fade away.")]
        [SerializeField] float seconds = 2.5f;
        [SerializeField, Range(0f, 1f)] float opacity = 0.55f;
        [Tooltip("For the local player's own bullets, so that they do not cover the target.")]
        [SerializeField, Range(0f, 1f)] float ownOpacity = 0.25f;

        [StructLayout(LayoutKind.Sequential)]
        struct Corner
        {
            public Vector3 Position, Direction;
            /// <summary>-1 or 1, for the two long sides of the stripe.</summary>
            public float Side;
            public float Born, Opacity;
        }

        readonly Corner[] corners = new Corner[MaxPieces * Corners];
        Mesh mesh;
        MeshRenderer stripes;
        MaterialPropertyBlock properties;
        int next, waiting;
        float lastBorn = float.NegativeInfinity;

        void Awake()
        {
            stripes = GetComponent<MeshRenderer>();
            stripes.enabled = false;
            properties = new MaterialPropertyBlock();
            mesh = new Mesh { name = "Bullet Smoke" };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(corners.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3));
            for (int i = 0; i < corners.Length; i++) corners[i].Born = float.MinValue;
            mesh.SetVertexBufferData(corners, 0, 0, corners.Length);

            var triangles = new ushort[MaxPieces * 6];
            for (int piece = 0; piece < MaxPieces; piece++)
            {
                int corner = piece * Corners, at = piece * 6;
                triangles[at] = (ushort)corner;
                triangles[at + 1] = triangles[at + 4] = (ushort)(corner + 1);
                triangles[at + 2] = triangles[at + 3] = (ushort)(corner + 2);
                triangles[at + 5] = (ushort)(corner + 3);
            }
            mesh.SetIndices(triangles, MeshTopology.Triangles, 0, false);
            // The stripes can be anywhere in the arena.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() => Destroy(mesh);

        /// <summary>Adds one piece of a bullet's path.</summary>
        public void Add(Vector3 from, Vector3 to, bool isOwn)
        {
            var corner = new Corner { Direction = (to - from).normalized, Born = Time.time, Opacity = isOwn ? ownOpacity : opacity };
            for (int i = 0; i < Corners; i++)
            {
                corner.Position = i < 2 ? from : to;
                corner.Side = i % 2 == 0 ? -1f : 1f;
                corners[next * Corners + i] = corner;
            }
            next = (next + 1) % MaxPieces;
            waiting = Mathf.Min(waiting + 1, MaxPieces);
            lastBorn = corner.Born;
        }

        void LateUpdate()
        {
            SendNewPieces();
            stripes.enabled = Time.time - lastBorn < seconds;
            if (!stripes.enabled) return;
            properties.SetFloat(NowId, Time.time);
            properties.SetFloat(SecondsId, seconds);
            stripes.SetPropertyBlock(properties);
        }

        void SendNewPieces()
        {
            if (waiting == 0) return;
            int first = next - waiting;
            if (first < 0)
            {
                Send(first + MaxPieces, -first);
                first = 0;
            }
            Send(first, next - first);
            waiting = 0;
        }

        void Send(int first, int count)
        {
            if (count > 0) mesh.SetVertexBufferData(corners, first * Corners, first * Corners, count * Corners, 0, MeshUpdateFlags.DontRecalculateBounds);
        }
    }
}
