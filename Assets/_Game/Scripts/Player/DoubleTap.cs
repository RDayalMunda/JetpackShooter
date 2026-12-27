using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Notices when the movement input goes in the same direction twice in a short time.</summary>
    public class DoubleTap
    {
        // Apart, so that a stick that trembles around one value does not count as many presses.
        const float PressedAt = 0.5f, ReleasedAt = 0.3f;

        static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        readonly bool[] pressed = new bool[Directions.Length];
        readonly float[] pressedTime = new float[Directions.Length];

        public DoubleTap() => Forget();

        /// <summary>Called every frame. Returns true at the second press.</summary>
        public bool Update(Vector2 move, float time, float maxSeconds, out Vector2 direction)
        {
            direction = Vector2.zero;
            for (int i = 0; i < Directions.Length; i++)
            {
                float amount = Vector2.Dot(move, Directions[i]);
                if (pressed[i])
                {
                    pressed[i] = amount > ReleasedAt;
                    continue;
                }
                if (amount < PressedAt) continue;
                pressed[i] = true;
                if (time - pressedTime[i] <= maxSeconds) direction += Directions[i];
                pressedTime[i] = time;
            }
            if (direction == Vector2.zero) return false;
            Forget();
            return true;
        }

        /// <summary>The next press is a first one. Whatever is held has to be let go before it counts again.</summary>
        public void Forget() => System.Array.Fill(pressedTime, float.NegativeInfinity);
    }
}
