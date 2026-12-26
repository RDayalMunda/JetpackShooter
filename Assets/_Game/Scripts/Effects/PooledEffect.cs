using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Returns a particle effect to its pool when it ends. The main particle system needs
    /// Play On Awake, and Stop Action set to Callback.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class PooledEffect : MonoBehaviour
    {
        public PrefabPool Pool { get; set; }

        void OnParticleSystemStopped()
        {
            if (Pool != null) Pool.Release(gameObject);
        }
    }
}
