using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace JetpackShooter
{
    /// <summary>
    /// A character that replaces the default one on this computer. It is the file player.glb in a
    /// folder of its own inside the Mods folder next to the game. The game keeps its own skeleton
    /// and only hangs the new model on it, bone by bone, so animations, hit areas and falling
    /// bodies stay the same for everyone, whatever the mod looks like.
    /// </summary>
    public class CharacterMod
    {
        public const string FileName = "player.glb";
        const long LargestFile = 64 * 1024 * 1024;
        const string PhysicsPrefix = "phys_";
        static readonly string[] NeededBones =
        {
            "Hips", "Spine", "Chest", "Neck", "Head",
            "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg", "RightFoot"
        };

        /// <summary>Null for the default character.</summary>
        public static CharacterMod Current { get; private set; }
        /// <summary>What was loaded or what went wrong, for the menu. Empty without a mod.</summary>
        public static string Notice { get; private set; } = "";
        /// <summary>Another character is in use.</summary>
        public static event Action Changed;
        /// <summary>The mods that were tried so far, each with the reason why it cannot be used, or null.</summary>
        static readonly Dictionary<string, string> problems = new Dictionary<string, string>();

        /// <summary>The name of its folder.</summary>
        public readonly string name;

        readonly GlbFile file;
        readonly Dictionary<string, GlbFile.Bone> bones;
        readonly Texture2D[] textures;
        Mesh[] meshes;
        Material[] solid, fading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LoadFirst()
        {
            Current = null;
            Changed = null;
            problems.Clear();
            Load();
        }

        /// <summary>
        /// Loads the mod that the player chose. Without a choice, or if the chosen mod is gone, it is
        /// the first one that works.
        /// </summary>
        static void Load()
        {
            Current = null;
            Notice = "";
            string choice = ModFolder.GetChoice(FileName);
            if (choice == ModFolder.None) return;
            List<string> mods = ModFolder.With(FileName);
            if (mods.Contains(choice)) mods = new List<string> { choice };
            foreach (string mod in mods)
            {
                Current = Open(mod);
                if (Current == null) continue;
                Notice = $"Character mod: {mod}";
                Debug.Log(Notice);
                return;
            }
            if (mods.Count > 0)
                Notice = $"The character mod \"{mods[0]}\" could not be loaded. {problems[mods[0]]} The default character is used.";
        }

        /// <summary>Changes the character at once and remembers the choice. Not during a match.</summary>
        public static void Use(string mod)
        {
            CharacterMod old = Current;
            ModFolder.SetChoice(FileName, mod);
            Load();
            Changed?.Invoke();
            old?.Destroy();
        }

        /// <summary>Why a mod cannot be used, or null if it can.</summary>
        public static string FindProblem(string mod)
        {
            // One that did not work is tried again, because the file may have been corrected.
            bool works = problems.TryGetValue(mod, out string problem) && problem == null;
            if (!works) Open(mod)?.Destroy();
            return problems[mod];
        }

        /// <summary>Null if the mod cannot be used. Then the reason is in the list of problems.</summary>
        static CharacterMod Open(string mod)
        {
            try
            {
                string path = ModFolder.PathOf(mod, FileName);
                if (new FileInfo(path).Length > LargestFile) throw new ModException("The file is larger than 64 MB.");
                var opened = new CharacterMod(mod, File.ReadAllBytes(path));
                problems[mod] = null;
                return opened;
            }
            catch (Exception problem)
            {
                // Whatever is wrong with someone's file, the game goes on with its own character.
                problems[mod] = problem is ModException ? problem.Message : "The file is damaged or not a model the game can read.";
                Debug.LogWarning($"The character mod \"{mod}\" could not be loaded. {problem}");
                return null;
            }
        }

        CharacterMod(string name, byte[] glb)
        {
            this.name = name;
            file = new GlbFile(glb);
            if (file.parts.Count == 0) throw new ModException("There is no model on its skeleton.");
            bones = new Dictionary<string, GlbFile.Bone>();
            foreach (GlbFile.Bone bone in file.bones) bones[bone.name] = bone;
            string[] missing = Array.FindAll(NeededBones, name => !bones.ContainsKey(name));
            if (missing.Length > 0) throw new ModException($"Bones are missing: {string.Join(", ", missing)}.");
            CheckPose();

            textures = new Texture2D[file.parts.Count];
            for (int i = 0; i < textures.Length; i++)
            {
                byte[] image = file.parts[i].texture;
                if (image == null) continue;
                int same = file.parts.FindIndex(part => part.texture != null && part.texture.AsSpan().SequenceEqual(image));
                if (same < i)
                {
                    textures[i] = textures[same];
                    continue;
                }
                textures[i] = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!textures[i].LoadImage(image, true)) throw new ModException("Its texture could not be read. Export the images as PNG or JPEG.");
            }
        }

        void CheckPose()
        {
            Vector3 Way(string from, string to) => (bones[to].position - bones[from].position).normalized;
            if (Way("Hips", "Head").y < 0.8f) throw new ModException("The character does not stand upright.");
            if (Way("LeftUpperArm", "RightUpperArm").x < 0.8f) throw new ModException("The character faces the wrong way. It must face -Y in Blender.");
            if (Way("LeftUpperArm", "LeftHand").x > -0.9f || Way("RightUpperArm", "RightHand").x < 0.9f)
                throw new ModException("Its arms are not straight out to the sides in the rest pose.");
        }

        /// <summary>Frees its memory. Nobody may wear it any more.</summary>
        void Destroy()
        {
            foreach (Texture2D texture in textures) UnityEngine.Object.Destroy(texture);
            if (meshes == null) return;
            foreach (Mesh mesh in meshes) UnityEngine.Object.Destroy(mesh);
            foreach (Material material in solid.Concat(fading)) UnityEngine.Object.Destroy(material);
        }

        /// <summary>
        /// Hangs the model on a skeleton of the game, in any pose, in place of the default skin.
        /// Everything that has to go when it is taken off again is put in the list.
        /// </summary>
        public SkinnedMeshRenderer[] Dress(Transform model, SkinnedMeshRenderer original, Material solidLook, Material cutoutLook, Material fadingLook,
            List<UnityEngine.Object> added)
        {
            // How the skeleton stood when the default character was made, measured from the model.
            Matrix4x4 toSkin = original.transform.worldToLocalMatrix * model.localToWorldMatrix;
            Matrix4x4[] bindPoses = original.sharedMesh.bindposes;
            var toBone = new Dictionary<string, Matrix4x4>();
            var skeleton = new Dictionary<string, Transform>();
            for (int i = 0; i < original.bones.Length; i++)
            {
                toBone[original.bones[i].name] = bindPoses[i] * toSkin;
                skeleton[original.bones[i].name] = original.bones[i];
            }
            Vector3 Rest(string bone) => toBone[bone].inverse.GetColumn(3);
            float scale = (Rest("Head").y - Rest("LeftFoot").y) / (bones["Head"].position.y - bones["LeftFoot"].position.y);

            var loose = new List<Transform>();
            foreach (GlbFile.Bone bone in file.bones)
            {
                if (skeleton.ContainsKey(bone.name)) continue;
                // A bone of its own, such as hair. It keeps its distance to the bone it hangs on.
                string holder = bone.parent?.name ?? "Hips";
                Vector3 rest = Rest(holder) + (bone.position - bones[holder].position) * scale;
                Transform extra = new GameObject(bone.name).transform;
                added.Add(extra.gameObject);
                extra.gameObject.layer = model.gameObject.layer;
                extra.SetParent(skeleton[holder], false);
                extra.SetLocalPositionAndRotation(toBone[holder].MultiplyPoint3x4(rest), toBone[holder].rotation);
                skeleton[bone.name] = extra;
                toBone[bone.name] = Matrix4x4.Translate(-rest);
                if (bone.name.StartsWith(PhysicsPrefix, StringComparison.OrdinalIgnoreCase)) loose.Add(extra);
            }

            if (meshes == null) meshes = file.parts.Select(part => MakeMesh(part, scale, toBone)).ToArray();
            if (solid == null)
            {
                solid = MakeMaterials(solidLook, cutoutLook);
                fading = MakeMaterials(fadingLook, fadingLook);
            }

            var skins = new SkinnedMeshRenderer[meshes.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                var part = new GameObject("Mod Part") { layer = original.gameObject.layer };
                part.transform.SetParent(model, false);
                added.Add(part);
                SkinnedMeshRenderer skin = skins[i] = part.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = meshes[i];
                skin.bones = Array.ConvertAll(file.parts[i].bones, bone => skeleton[bone.name]);
                skin.rootBone = original.rootBone;
                skin.localBounds = original.localBounds;
                skin.quality = original.quality;
                skin.shadowCastingMode = original.shadowCastingMode;
                skin.sharedMaterial = solid[i];
            }
            if (loose.Count > 0)
            {
                var swinging = model.gameObject.AddComponent<SwingingBones>();
                swinging.Begin(loose, skeleton["Head"], skeleton["UpperChest"], skeleton["Hips"]);
                added.Add(swinging);
            }
            original.gameObject.SetActive(false);
            return skins;
        }

        public Material GetMaterial(int part, bool fades) => (fades ? fading : solid)[part];

        /// <summary>
        /// Every bone carries its part of the model from where the mod has that bone to where the
        /// game has it. So the bones may be turned differently, and the size always fits.
        /// </summary>
        Mesh MakeMesh(GlbFile.Part part, float scale, Dictionary<string, Matrix4x4> toBone)
        {
            var mesh = new Mesh { name = "Character Mod", indexFormat = part.vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = part.vertices;
            mesh.uv = part.uv;
            mesh.boneWeights = part.weights;
            mesh.bindposes = Array.ConvertAll(part.bones, bone =>
            {
                Vector3 rest = toBone[bone.name].inverse.GetColumn(3);
                return toBone[bone.name] * Matrix4x4.TRS(rest - bone.position * scale, Quaternion.identity, Vector3.one * scale);
            });
            mesh.triangles = part.triangles;
            if (part.normals != null) mesh.normals = part.normals;
            else mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        Material[] MakeMaterials(Material look, Material cutoutLook)
        {
            var made = new Material[file.parts.Count];
            for (int i = 0; i < made.Length; i++)
            {
                GlbFile.Part part = file.parts[i];
                made[i] = new Material(part.cutout ? cutoutLook : look) { mainTexture = textures[i] };
                made[i].SetColor("_BaseColor", part.color);
                if (part.cutout) made[i].SetFloat("_Cutoff", part.cutoff);
                if (part.doubleSided) made[i].SetFloat("_Cull", (float)CullMode.Off);
            }
            return made;
        }
    }
}
