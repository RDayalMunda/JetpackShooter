using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The complete movement state of a player. Saving and restoring this is enough to rewind
    /// and replay movement, which online prediction needs.
    /// </summary>
    public struct PlayerState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Yaw;
        public float Pitch;
        public float Height;
        public float Fuel;
        public float RefuelDelay;
        public float JetpackDelay;
        /// <summary>Seconds left of a jet blocker's effect, which keeps the tank empty.</summary>
        public float JetBlockLeft;
        /// <summary>The speed of the current or last dash. It counts while DashLeft is above zero.</summary>
        public Vector3 DashVelocity;
        public float DashLeft;
        public float DashCooldown;
        public bool Grounded;
        public bool Crouching;
        public bool JumpHeld;
        public bool JetpackActive;
        /// <summary>Trying to fly while the jetpack is blocked, which only makes sparks.</summary>
        public bool JetSputters;
    }
}
