using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Poses the body that others see: standing, running in any direction, crouching, flying and
    /// dashing. It has no recorded animations. The head stays where the player's eyes are, the feet
    /// step at the speed of the movement, and both hands hold the gun wherever it aims.
    /// </summary>
    public class BodyAnimator : MonoBehaviour
    {
        const float AnkleHeight = 0.09f;
        const float ToeLength = 0.15f;
        const float FootSpread = 0.11f;

        [SerializeField] PlayerMotor motor;
        [Tooltip("Empty for the player looking through these eyes, whose body nobody sees but bullets can hit.")]
        [SerializeField] HeldWeapon weapon;
        [Tooltip("The character, in the pose it was made in.")]
        [SerializeField] Transform model;
        [Tooltip("The highest point of the character, measured from the head bone.")]
        [SerializeField] float headHeight = 0.215f;
        [Tooltip("Degrees the chest is turned away, which brings the front hand closer to the gun.")]
        [SerializeField] float chestTurn = 28f;
        [Tooltip("Degrees the body leans for every meter per second.")]
        [SerializeField] float leanPerSpeed = 2.2f;
        [SerializeField] float maxLean = 24f;
        [SerializeField] float crouchLean = 38f;

        BodyRig rig;
        Vector3 velocity;
        float steps, air;

        void Awake() => Prepare();

        void LateUpdate()
        {
            PlayerState state = motor.State;
            Vector3 local = Quaternion.Euler(0f, -state.Yaw, 0f) * state.Velocity;
            Pose(local, state.Pitch, state.Height, state.Grounded, motor.CrouchDrop, Time.deltaTime);
            Vector3 eyes = motor.EyePosition;
            Quaternion aim = motor.AimRotation;
            if (weapon == null)
            {
                Hold(eyes + aim * new Vector3(0.09f, -0.22f, 0.36f), eyes + aim * new Vector3(0.09f, -0.16f, 0.6f), aim, true);
                return;
            }
            weapon.Aim(eyes, aim);
            Hold(weapon.Model);
        }

        public void Prepare()
        {
            rig = new BodyRig(model);
            rig.CloseHands(38f);
        }

        /// <summary>Everything but the arms. The speed is measured from the direction the body faces.</summary>
        public void Pose(Vector3 speed, float pitch, float height, bool grounded, float crouchDrop, float dt)
        {
            velocity = Vector3.Lerp(velocity, speed, 1f - Mathf.Exp(-12f * dt));
            air = Mathf.MoveTowards(air, grounded ? 0f : 1f, 6f * dt);
            float crouch = Mathf.Clamp01(crouchDrop / 0.7f);
            var walk = new Vector3(velocity.x, 0f, velocity.z);

            // Leaning into the movement, and bending over to look down.
            float lean = Mathf.Clamp(velocity.z * leanPerSpeed, -maxLean * 0.6f, maxLean) + crouch * crouchLean + pitch * 0.2f;
            float roll = Mathf.Clamp(-velocity.x * leanPerSpeed, -maxLean, maxLean);
            float hipTurn = Mathf.Clamp(velocity.x * 6f, -25f, 25f) * (velocity.z < -0.5f ? -1f : 1f) * (1f - crouch);
            Quaternion hips = Quaternion.Euler(lean * 0.5f, hipTurn, roll * 0.6f);
            Quaternion spine = Quaternion.Euler(lean * 0.75f, Mathf.Lerp(hipTurn, chestTurn, 0.35f), roll * 0.8f);
            Quaternion chest = Quaternion.Euler(lean, Mathf.Lerp(hipTurn, chestTurn, 0.7f), roll);
            Quaternion upperChest = Quaternion.Euler(lean, chestTurn, roll);
            Quaternion head = Quaternion.Euler(Mathf.Clamp(pitch * 0.85f, -60f, 55f), 0f, roll * 0.3f);
            Quaternion neck = Quaternion.Slerp(upperChest, head, 0.5f);

            // The head decides where the hips are, so that shots at it hit where the player's eyes are.
            Vector3 up = hips * (rig.spine.rest - rig.hips.rest) + spine * (rig.chest.rest - rig.spine.rest)
                + chest * (rig.upperChest.rest - rig.chest.rest) + upperChest * (rig.neck.rest - rig.upperChest.rest)
                + neck * (rig.head.rest - rig.neck.rest);
            Vector3 hipsAt = new Vector3(0f, height - headHeight, 0.02f) - up;
            hipsAt.y = Mathf.Min(hipsAt.y, rig.hips.rest.y - 0.02f);

            float pace = walk.magnitude, amount = Mathf.Clamp01(pace) * (1f - air);
            float stride = Mathf.Clamp(0.25f + pace * 0.18f, 0.25f, 1f);
            steps = Mathf.Repeat(steps + Mathf.PI * pace / stride * dt, 2f * Mathf.PI);
            hipsAt.y -= 0.02f * amount * (1f + Mathf.Cos(2f * steps));

            rig.hips.MoveTo(hipsAt);
            rig.hips.Turn(hips);
            rig.spine.Turn(spine);
            rig.chest.Turn(chest);
            rig.upperChest.Turn(upperChest);
            rig.leftShoulder.Turn(upperChest);
            rig.rightShoulder.Turn(upperChest);
            rig.neck.Turn(neck);
            rig.head.Turn(head);

            Vector3 step = pace > 0.01f ? walk / pace * (stride * 0.5f * amount) : Vector3.zero;
            float lift = amount * (0.05f + pace * 0.035f);
            Step(rig.leftLeg, -1f, steps, step, lift, hipsAt, hipTurn, crouch);
            Step(rig.rightLeg, 1f, steps + Mathf.PI, step, lift, hipsAt, hipTurn, crouch);
        }

        /// <summary>One foot swings forward for half of the circle and stands on the ground for the other half.</summary>
        void Step(BodyRig.Limb leg, float side, float angle, Vector3 step, float lift, Vector3 hipsAt, float turn, float crouch)
        {
            angle = Mathf.Repeat(angle, 2f * Mathf.PI);
            bool swinging = angle < Mathf.PI;
            float part = angle / Mathf.PI, walking = step.magnitude > 0f ? Mathf.Clamp01(step.magnitude * 5f) : 0f;
            float heel = (swinging ? Mathf.Lerp(38f, -10f, part) : Mathf.Lerp(0f, 38f, (part - 1.7f) / 0.3f)) * walking;
            // While standing still the left foot is in front, as the gun is held on the right.
            heel = Mathf.Max(heel, side > 0f ? crouch * 50f : 0f);
            var ground = new Vector3(side * (FootSpread + crouch * 0.05f), 0f, side * -(0.07f + crouch * 0.12f));
            ground -= step * Mathf.Cos(angle);
            ground.y = AnkleHeight + Mathf.Max(0f, Mathf.Sin(heel * Mathf.Deg2Rad)) * ToeLength + (swinging ? Mathf.Sin(angle) * lift : 0f);

            // In the air the legs hang below the hips and trail behind the movement.
            Vector3 drag = Vector3.ClampMagnitude(new Vector3(-velocity.x, 0f, -velocity.z) * 0.045f, 0.35f);
            float tuck = Mathf.Clamp(0.1f - velocity.y * 0.012f, 0.03f, 0.2f) + (side > 0f ? 0.05f : 0f);
            Vector3 hanging = hipsAt + drag + new Vector3(side * FootSpread, tuck - leg.Length - 0.05f, side * -0.1f);
            hanging.y = Mathf.Max(hanging.y, AnkleHeight);

            leg.Reach(Vector3.Lerp(ground, hanging, air), Quaternion.Euler(0f, turn + side * (6f + crouch * 14f), 0f) * new Vector3(0f, crouch * 0.6f, 1f));
            Quaternion foot = Quaternion.Euler(Mathf.Lerp(heel, 40f, air), turn + side * 10f, 0f);
            leg.TurnEnd(foot * Vector3.forward, foot * Vector3.down);
        }

        /// <summary>Puts both hands on a gun that is already in place.</summary>
        public void Hold(GunModel gun) => Hold(gun.Grip, gun.Support, gun.transform.rotation, gun.HasForeGrip);

        void Hold(Vector3 gripPoint, Vector3 supportPoint, Quaternion rotation, bool hasForeGrip)
        {
            Vector3 Direction(Vector3 local) => model.InverseTransformDirection(rotation * local);
            Vector3 grip = model.InverseTransformPoint(gripPoint), support = model.InverseTransformPoint(supportPoint);
            Vector3 shoulder = rig.leftArm.upper.Position;

            // The palms lie on the gun, and the wrists are behind them.
            Vector3 forward = Direction(new Vector3(0f, -0.25f, 1f)).normalized, palm = Direction(Vector3.left);
            rig.rightArm.Reach(grip - forward * 0.085f - palm * 0.03f, new Vector3(0.55f, -1f, -0.35f));
            rig.rightArm.TurnEnd(forward, palm);

            forward = Direction(hasForeGrip ? new Vector3(0.45f, 0.1f, 1f) : new Vector3(0.3f, -0.2f, 1f)).normalized;
            palm = Direction(hasForeGrip ? new Vector3(0.35f, 1f, 0f) : Vector3.right);
            Vector3 wrist = -forward * 0.085f - palm * 0.03f;
            // A long gun is held further back when the arm is too short for it.
            for (int i = 0; i < 6 && Vector3.Distance(support + wrist, shoulder) > rig.leftArm.Length * 0.98f; i++)
                support = Vector3.Lerp(support, grip, 0.15f);
            rig.leftArm.Reach(support + wrist, new Vector3(-0.5f, -1f, 0f));
            rig.leftArm.TurnEnd(forward, palm);
        }
    }
}
