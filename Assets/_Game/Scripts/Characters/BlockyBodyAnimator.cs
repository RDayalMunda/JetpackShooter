using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Swings the legs of the blocky body while it moves, lowers it while it crouches, and points its arms where it aims.</summary>
    public class BlockyBodyAnimator : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] Transform body;
        [SerializeField] Transform leftArm, rightArm, leftLeg, rightLeg;
        [SerializeField] float swingAngle = 35f;
        [SerializeField] float stepsPerMeter = 2.2f;

        float phase, amount;

        void LateUpdate()
        {
            PlayerState state = motor.State;
            float speed = new Vector2(state.Velocity.x, state.Velocity.z).magnitude;
            phase += speed * stepsPerMeter * Time.deltaTime;
            amount = Mathf.MoveTowards(amount, state.Grounded ? Mathf.Clamp01(speed / 2.5f) : 0.3f, 6f * Time.deltaTime);

            float swing = Mathf.Sin(phase) * swingAngle * amount;
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            // The legs get shorter, so the head is as low as the player's eyes really are.
            float drop = motor.CrouchDrop, hips = leftLeg.localPosition.y;
            body.localPosition = Vector3.down * drop;
            leftLeg.localScale = rightLeg.localScale = new Vector3(1f, Mathf.Max(0.1f, (hips - drop) / hips), 1f);

            // An arm hangs down when unrotated, so straight ahead is a quarter turn up.
            float aim = state.Pitch - 90f;
            rightArm.localRotation = Quaternion.Euler(aim, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(aim, 0f, 0f) * Quaternion.Euler(0f, 0f, 25f);
        }
    }
}
