using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// An area of tall grass. Whoever crouches in it is hidden, see <see cref="Fighter.IsHiddenFrom"/>.
    /// It has no collider: grass stops neither bullets nor feet.
    /// </summary>
    public class GrassPatch : MonoBehaviour
    {
        [Tooltip("Meters along x and z.")]
        [SerializeField] Vector2 size = new Vector2(6f, 6f);
        [Tooltip("How high feet can be above the ground and still count as in the grass.")]
        [SerializeField] float maxHeight = 0.6f;
        [Tooltip("What the blades use for a player who hides in them, so that they can look out.")]
        [SerializeField] Material seeThrough;
        [SerializeField] float fadeSeconds = 0.25f;

        Renderer[] blades;
        Material usual;
        float fade;

        void Awake()
        {
            blades = GetComponentsInChildren<Renderer>();
            usual = blades[0].sharedMaterial;
        }

        public bool Contains(Vector3 feet)
        {
            Vector3 gap = feet - transform.position;
            return Mathf.Abs(gap.x) <= size.x * 0.5f && Mathf.Abs(gap.z) <= size.y * 0.5f && Mathf.Abs(gap.y) <= maxHeight;
        }

        /// <summary>Called every frame. Only changes what this device shows.</summary>
        public void Show(bool lookThrough)
        {
            float wanted = lookThrough ? 1f : 0f;
            if (fade == wanted) return;
            if (fade == 0f) Use(seeThrough);
            fade = Mathf.MoveTowards(fade, wanted, Time.deltaTime / fadeSeconds);
            Shader.SetGlobalFloat("_GrassSeeThrough", fade);
            if (fade == 0f) Use(usual);
        }

        void Use(Material material)
        {
            foreach (Renderer blade in blades) blade.sharedMaterial = material;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.75f, new Vector3(size.x, 1.5f, size.y));
        }
    }
}
