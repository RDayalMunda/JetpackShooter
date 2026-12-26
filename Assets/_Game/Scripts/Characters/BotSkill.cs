using System;
using UnityEngine;

namespace JetpackShooter
{
    public enum BotDifficulty { Easy, Normal, Hard }

    /// <summary>What separates a weak bot from a strong one.</summary>
    [Serializable]
    public class BotSkill
    {
        public float reactionSeconds;
        [Tooltip("Largest aiming error, in degrees.")]
        public float aimError;
        public float turnSpeed;
        [Tooltip("Shortest and longest pause between bursts.")]
        public Vector2 pauseSeconds;
        public float secondsBetweenGrenades;
    }
}
