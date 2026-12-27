using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Something that jumps up with each shot and settles again. Shots that come before it has
    /// settled add up, which makes automatic guns climb while they fire.
    /// </summary>
    public class Kick
    {
        const float RiseSeconds = 0.05f;

        float start, peak, age, settleSeconds;

        public float Value { get; private set; }

        public void Add(float amount, float secondsToSettle, float limit = float.PositiveInfinity)
        {
            start = Value;
            peak = Mathf.Min(start + amount, limit);
            age = 0f;
            settleSeconds = secondsToSettle;
        }

        public void Update(float dt)
        {
            age += dt;
            float left = Mathf.Clamp01((settleSeconds - age) / (settleSeconds - RiseSeconds));
            Value = age < RiseSeconds ? Mathf.Lerp(start, peak, age / RiseSeconds) : peak * Mathf.Pow(left, 1.5f);
        }

        public void Stop() => Value = peak = 0f;
    }
}
