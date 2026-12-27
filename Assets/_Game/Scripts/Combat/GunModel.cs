using UnityEngine;

namespace JetpackShooter
{
    /// <summary>What a gun looks like. The prefab points forwards, with its origin where a hand holds it.</summary>
    public class GunModel : MonoBehaviour
    {
        [Tooltip("The end of the barrel, where bullets come out.")]
        [SerializeField] Transform muzzle;
        [Tooltip("The space the gun fills, measured from its origin.")]
        [SerializeField] Bounds bounds;

        public Vector3 Muzzle => muzzle.position;
        public Bounds Bounds => bounds;
    }
}
