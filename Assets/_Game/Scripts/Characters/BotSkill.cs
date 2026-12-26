using System;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Dummy only stands there, to try guns on.</summary>
    public enum BotDifficulty { Dummy, Easy, Normal, Hard }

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
        [Tooltip("Shortest and longest burst of fire.")]
        public Vector2 burstSeconds;
        public float secondsBetweenGrenades;
        [Tooltip("How much it moves around during a fight. 0 stands still, 1 never stops.")]
        [Range(0f, 1f)] public float fightMovement;
    }
}
