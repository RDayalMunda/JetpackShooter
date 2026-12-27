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
        [Tooltip("Where the palm of the right hand lies, measured from the origin.")]
        [SerializeField] Vector3 grip;
        [Tooltip("Where the palm of the left hand lies.")]
        [SerializeField] Vector3 support;
        [Tooltip("The left hand lies under the gun. Without it, both hands are around the same grip.")]
        [SerializeField] bool hasForeGrip = true;

        public Vector3 Muzzle => muzzle.position;
        public Bounds Bounds => bounds;
        public Vector3 Grip => transform.TransformPoint(grip);
        public Vector3 Support => transform.TransformPoint(support);
        public bool HasForeGrip => hasForeGrip;
    }
}
