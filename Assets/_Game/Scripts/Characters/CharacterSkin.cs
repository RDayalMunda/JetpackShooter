using UnityEngine;

namespace JetpackShooter
{
    /// <summary>What a character looks like: the default body, or the one from a mod.</summary>
    public class CharacterSkin : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] Material solid, fading;
        [Tooltip("For the parts of a mod that have see-through places in their texture, such as hair.")]
        [SerializeField] Material cutout;

        SkinnedMeshRenderer[] parts;
        MaterialPropertyBlock block;
        bool isFading;

        void Awake() => Dress();

        /// <summary>Can be called early by anyone who needs the final bones or renderers.</summary>
        public Renderer[] Dress()
        {
            if (parts == null)
                parts = CharacterMod.Current?.Dress(transform, body, solid, cutout, fading) ?? new[] { body };
            return parts;
        }

        /// <summary>1 is solid, 0 is invisible.</summary>
        public void SetOpacity(float opacity)
        {
            bool fades = opacity < 1f;
            if (!fades && !isFading) return;
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < parts.Length; i++)
            {
                if (fades != isFading) parts[i].sharedMaterial = LookOf(i, fades);
                if (!fades)
                {
                    parts[i].SetPropertyBlock(null);
                    continue;
                }
                Color color = parts[i].sharedMaterial.GetColor(BaseColor);
                color.a *= opacity;
                block.SetColor(BaseColor, color);
                parts[i].SetPropertyBlock(block);
            }
            isFading = fades;
        }

        Material LookOf(int part, bool fades)
            => CharacterMod.Current != null ? CharacterMod.Current.GetMaterial(part, fades) : fades ? fading : solid;
    }
}
