using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>A problem with a mod, worded for the person who made it.</summary>
    public class ModException : Exception
    {
        public ModException(string message) : base(message) { }
    }

    /// <summary>
    /// The meshes, bones and textures in a GLB file, as Blender exports it. Everything is measured
    /// in the pose the model was made in, no matter which pose it was exported in, and is turned
    /// to Unity's directions. Animations, cameras and lights are ignored.
    /// </summary>
    public class GlbFile
    {
        public class Bone
        {
            public string name;
            /// <summary>Null for the first bone.</summary>
            public Bone parent;
            public Vector3 position;
        }

        /// <summary>A piece of the model with one material.</summary>
        public class Part
        {
            public Vector3[] vertices, normals;
            public Vector2[] uv;
            public int[] triangles;
            public BoneWeight[] weights;
            /// <summary>What the numbers in the weights stand for.</summary>
            public Bone[] bones;
            public Color color = Color.white;
            /// <summary>A PNG or JPEG file, or null.</summary>
            public byte[] texture;
            public bool doubleSided;
            /// <summary>The see-through parts of its texture are cut out.</summary>
            public bool cutout;
            /// <summary>Anything more see-through than this is cut out.</summary>
            public float cutoff;
        }

        // The names follow the glTF 2.0 format. An index of -1 means that the file does not have it.
#pragma warning disable 0649
        [Serializable]
        class Root
        {
            public string[] extensionsRequired;
            public Accessor[] accessors;
            public View[] bufferViews;
            public Node[] nodes;
            public Skin[] skins;
            public MeshData[] meshes;
            public MaterialData[] materials;
            public TextureData[] textures;
            public ImageData[] images;
        }

        [Serializable] class Accessor { public int bufferView = -1, byteOffset, componentType, count; public bool normalized; public string type; }
        [Serializable] class View { public int byteOffset, byteLength, byteStride; }
        [Serializable] class Node { public string name; public int mesh = -1, skin = -1; public int[] children; public float[] translation, rotation, scale, matrix; }
        [Serializable] class Skin { public int inverseBindMatrices = -1; public int[] joints; }
        [Serializable] class MeshData { public Primitive[] primitives; }
        [Serializable] class Primitive { public Attributes attributes; public int indices = -1, material = -1, mode = 4; }
        [Serializable] class Attributes { public int POSITION = -1, NORMAL = -1, TEXCOORD_0 = -1, JOINTS_0 = -1, WEIGHTS_0 = -1; }
        [Serializable] class MaterialData { public Surface pbrMetallicRoughness; public bool doubleSided; public string alphaMode; public float alphaCutoff = 0.5f; }
        [Serializable] class Surface { public float[] baseColorFactor; public TextureLink baseColorTexture; }
        [Serializable] class TextureLink { public int index = -1; }
        [Serializable] class TextureData { public int source = -1; }
        [Serializable] class ImageData { public int bufferView = -1; }
#pragma warning restore 0649

        const uint Magic = 0x46546C67, JsonChunk = 0x4E4F534A, BinaryChunk = 0x004E4942;

        readonly Root root;
        readonly byte[] data = Array.Empty<byte>();
        readonly int[] parents;
        readonly Bone[] nodeBones;
        readonly Matrix4x4[] restPoses;

        public readonly List<Part> parts = new List<Part>();
        /// <summary>Every bone, after its parent.</summary>
        public readonly List<Bone> bones = new List<Bone>();

        public GlbFile(byte[] file)
        {
            if (file.Length < 20 || BitConverter.ToUInt32(file, 0) != Magic || BitConverter.ToUInt32(file, 4) != 2)
                throw new ModException("It is not a GLB file. Export it from Blender as glTF Binary (.glb).");
            for (long at = 12; at + 8 <= file.Length;)
            {
                long length = BitConverter.ToUInt32(file, (int)at);
                uint kind = BitConverter.ToUInt32(file, (int)at + 4);
                at += 8;
                if (at + length > file.Length) throw new ModException("The file is not complete. Export or copy it again.");
                if (kind == JsonChunk) root = JsonUtility.FromJson<Root>(Encoding.UTF8.GetString(file, (int)at, (int)length));
                else if (kind == BinaryChunk) data = file.AsSpan((int)at, (int)length).ToArray();
                at += length;
            }
            if (root?.nodes == null || root.meshes == null) throw new ModException("There is no model in the file.");
            if (root.extensionsRequired != null && root.extensionsRequired.Length > 0)
                throw new ModException($"It uses {string.Join(", ", root.extensionsRequired)}, which the game cannot read. Export it with Compression turned off.");
            if (root.skins == null || root.skins.Length == 0)
                throw new ModException("It has no skeleton. Export the skeleton together with the body.");

            parents = new int[root.nodes.Length];
            nodeBones = new Bone[root.nodes.Length];
            restPoses = new Matrix4x4[root.nodes.Length];
            Array.Fill(parents, -1);
            for (int i = 0; i < root.nodes.Length; i++)
                foreach (int child in root.nodes[i].children ?? Array.Empty<int>()) parents[child] = i;
            for (int i = 0; i < parents.Length; i++)
            {
                // A damaged file could have parts that hang on themselves.
                int steps = 0;
                for (int node = i; node >= 0; node = parents[node])
                    if (steps++ > parents.Length) throw new InvalidDataException();
            }

            foreach (Skin skin in root.skins) ReadBones(skin);
            for (int i = 0; i < root.nodes.Length; i++)
                if (root.nodes[i].mesh >= 0) ReadMesh(i);
        }

        void ReadBones(Skin skin)
        {
            float[] matrices = Read(skin.inverseBindMatrices, 16);
            for (int i = 0; i < skin.joints.Length; i++)
            {
                int node = skin.joints[i];
                if (nodeBones[node] != null) continue;
                var toBone = new Matrix4x4();
                for (int k = 0; k < 16; k++) toBone[k] = matrices[i * 16 + k];
                restPoses[node] = toBone.inverse;
                nodeBones[node] = new Bone { name = root.nodes[node].name, position = Turn(restPoses[node].GetColumn(3)) };
            }
            foreach (int node in skin.joints) AddBone(node);
        }

        void AddBone(int node)
        {
            Bone bone = nodeBones[node];
            if (bones.Contains(bone)) return;
            int parent = BoneAbove(parents[node]);
            if (parent >= 0)
            {
                AddBone(parent);
                bone.parent = nodeBones[parent];
            }
            bones.Add(bone);
        }

        /// <summary>The node itself if it is a bone, or else the nearest bone it hangs on. -1 if there is none.</summary>
        int BoneAbove(int node)
        {
            while (node >= 0 && nodeBones[node] == null) node = parents[node];
            return node;
        }

        void ReadMesh(int index)
        {
            Node node = root.nodes[index];
            int carrier = -1;
            Matrix4x4 toModel = Matrix4x4.identity;
            if (node.skin < 0)
            {
                // Something hard, such as a helmet, that hangs on a bone without weights of its own.
                carrier = BoneAbove(index);
                if (carrier < 0) return;
                for (int i = index; i != carrier; i = parents[i]) toModel = LocalMatrix(root.nodes[i]) * toModel;
                toModel = restPoses[carrier] * toModel;
            }

            foreach (Primitive source in root.meshes[node.mesh].primitives)
            {
                if (source.mode != 4) continue; // loose edges and points
                float[] positions = Read(source.attributes.POSITION, 3);
                int count = positions.Length / 3;
                var part = new Part { vertices = new Vector3[count], uv = new Vector2[count], weights = new BoneWeight[count] };
                for (int i = 0; i < count; i++) part.vertices[i] = Turn(toModel.MultiplyPoint3x4(ToVector(positions, i)));
                if (source.attributes.NORMAL >= 0)
                {
                    float[] normals = Read(source.attributes.NORMAL, 3, count);
                    part.normals = new Vector3[count];
                    for (int i = 0; i < count; i++) part.normals[i] = Turn(toModel.MultiplyVector(ToVector(normals, i))).normalized;
                }
                if (source.attributes.TEXCOORD_0 >= 0)
                {
                    float[] uv = Read(source.attributes.TEXCOORD_0, 2, count);
                    for (int i = 0; i < count; i++) part.uv[i] = new Vector2(uv[i * 2], 1f - uv[i * 2 + 1]);
                }

                if (carrier >= 0)
                {
                    part.bones = new[] { nodeBones[carrier] };
                    Array.Fill(part.weights, new BoneWeight { weight0 = 1f });
                }
                else
                {
                    part.bones = Array.ConvertAll(root.skins[node.skin].joints, joint => nodeBones[joint]);
                    ReadWeights(source.attributes, part);
                }
                ReadTriangles(source.indices, part);
                if (source.material >= 0) ReadMaterial(root.materials[source.material], part);
                parts.Add(part);
            }
        }

        void ReadWeights(Attributes attributes, Part part)
        {
            float[] joints = Read(attributes.JOINTS_0, 4, part.weights.Length), weights = Read(attributes.WEIGHTS_0, 4, part.weights.Length);
            for (int i = 0; i < part.weights.Length; i++)
            {
                int k = i * 4;
                float sum = weights[k] + weights[k + 1] + weights[k + 2] + weights[k + 3];
                if (!(sum > 0f)) throw new ModException("Some of its vertices follow no bone. Give every vertex a weight.");
                for (int n = 0; n < 4; n++)
                    if (joints[k + n] >= part.bones.Length) throw new IndexOutOfRangeException();
                part.weights[i] = new BoneWeight
                {
                    boneIndex0 = (int)joints[k], boneIndex1 = (int)joints[k + 1], boneIndex2 = (int)joints[k + 2], boneIndex3 = (int)joints[k + 3],
                    weight0 = weights[k] / sum, weight1 = weights[k + 1] / sum, weight2 = weights[k + 2] / sum, weight3 = weights[k + 3] / sum
                };
            }
        }

        void ReadTriangles(int accessor, Part part)
        {
            int count = part.vertices.Length;
            float[] indices = accessor >= 0 ? Read(accessor, 1) : null;
            part.triangles = new int[(indices?.Length ?? count) / 3 * 3];
            for (int i = 0; i < part.triangles.Length; i++)
            {
                // Mirroring turned the triangles inside out, so two of the corners change places.
                int from = i % 3 == 0 ? i : i % 3 == 1 ? i + 1 : i - 1;
                part.triangles[i] = indices != null ? (int)indices[from] : from;
                if (part.triangles[i] >= count) throw new IndexOutOfRangeException();
            }
        }

        void ReadMaterial(MaterialData material, Part part)
        {
            part.doubleSided = material.doubleSided;
            part.cutout = material.alphaMode == "MASK" || material.alphaMode == "BLEND";
            part.cutoff = Mathf.Clamp(material.alphaCutoff, 0.05f, 0.95f);
            float[] color = material.pbrMetallicRoughness?.baseColorFactor;
            if (color != null && color.Length >= 3) part.color = new Color(color[0], color[1], color[2]).gamma;
            int texture = material.pbrMetallicRoughness?.baseColorTexture?.index ?? -1;
            if (texture < 0) return;
            int image = root.textures[texture].source;
            if (image < 0 || root.images[image].bufferView < 0) throw new ModException("Its texture is not inside the file. Export the images as PNG or JPEG.");
            View view = root.bufferViews[root.images[image].bufferView];
            part.texture = data.AsSpan(view.byteOffset, view.byteLength).ToArray();
        }

        /// <summary>All numbers of a list in the file. Texture coordinates and weights may be stored as fractions of whole numbers.</summary>
        float[] Read(int index, int width, int expected = -1)
        {
            if (index < 0) throw new ModException("The model is not complete. Export it with Skinning turned on.");
            Accessor accessor = root.accessors[index];
            int stored = accessor.type switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT4" => 16, _ => 0 };
            if (stored != width || accessor.bufferView < 0 || expected >= 0 && accessor.count != expected) throw new InvalidDataException();
            int size = accessor.componentType switch { 5120 => 1, 5121 => 1, 5122 => 2, 5123 => 2, 5125 => 4, 5126 => 4, _ => throw new InvalidDataException() };
            View view = root.bufferViews[accessor.bufferView];
            int stride = view.byteStride > 0 ? view.byteStride : size * width;
            int start = view.byteOffset + accessor.byteOffset;
            if (accessor.count < 0 || start + (long)accessor.count * stride > data.Length + (long)stride) throw new InvalidDataException();

            var result = new float[accessor.count * width];
            for (int i = 0; i < accessor.count; i++)
                for (int k = 0; k < width; k++)
                {
                    int at = start + i * stride + k * size;
                    float value = accessor.componentType switch
                    {
                        5120 => (sbyte)data[at],
                        5121 => data[at],
                        5122 => BitConverter.ToInt16(data, at),
                        5123 => BitConverter.ToUInt16(data, at),
                        5125 => BitConverter.ToUInt32(data, at),
                        _ => BitConverter.ToSingle(data, at)
                    };
                    if (accessor.normalized)
                        value /= accessor.componentType switch { 5120 => 127f, 5121 => 255f, 5122 => 32767f, 5123 => 65535f, _ => 1f };
                    if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException();
                    result[i * width + k] = value;
                }
            return result;
        }

        static Matrix4x4 LocalMatrix(Node node)
        {
            if (node.matrix != null && node.matrix.Length == 16)
            {
                var matrix = new Matrix4x4();
                for (int i = 0; i < 16; i++) matrix[i] = node.matrix[i];
                return matrix;
            }
            float[] t = node.translation, r = node.rotation, s = node.scale;
            return Matrix4x4.TRS(
                t != null && t.Length == 3 ? new Vector3(t[0], t[1], t[2]) : Vector3.zero,
                r != null && r.Length == 4 ? new Quaternion(r[0], r[1], r[2], r[3]) : Quaternion.identity,
                s != null && s.Length == 3 ? new Vector3(s[0], s[1], s[2]) : Vector3.one);
        }

        static Vector3 ToVector(float[] values, int index) => new Vector3(values[index * 3], values[index * 3 + 1], values[index * 3 + 2]);

        /// <summary>The format has its X axis the other way round.</summary>
        static Vector3 Turn(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }
}
