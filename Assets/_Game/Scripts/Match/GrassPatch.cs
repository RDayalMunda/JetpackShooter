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
        [Tooltip("What is left of the height for a player who crouches in it, so that they can look out.")]
        [SerializeField, Range(0f, 1f)] float loweredHeight = 0.35f;
        [SerializeField] float lowerSpeed = 4f;

        float height = 1f;

        public bool Contains(Vector3 feet)
        {
            Vector3 gap = feet - transform.position;
            return Mathf.Abs(gap.x) <= size.x * 0.5f && Mathf.Abs(gap.z) <= size.y * 0.5f && Mathf.Abs(gap.y) <= maxHeight;
        }

        /// <summary>Called every frame. Only changes what this device shows.</summary>
        public void Show(bool lowered)
        {
            float wanted = lowered ? loweredHeight : 1f;
            if (height == wanted) return;
            height = Mathf.MoveTowards(height, wanted, lowerSpeed * Time.deltaTime);
            transform.localScale = new Vector3(1f, height, 1f);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.75f, new Vector3(size.x, 1.5f, size.y));
        }
    }
}
