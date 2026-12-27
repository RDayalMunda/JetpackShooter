using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The skeleton of a character, found by the names of its bones. Rotations and positions are
    /// measured from the body, not from the parent bone, and a rotation of zero is the pose the
    /// model was made in: standing, with the arms straight out. So it does not matter how the bones
    /// themselves are turned, and every model made with the character template works.
    /// </summary>
    public class BodyRig
    {
        public class Bone
        {
            public readonly Transform transform;
            /// <summary>Where it is in the pose the model was made in.</summary>
            public readonly Vector3 rest;
            readonly Transform root;
            readonly Quaternion restRotation;

            public Bone(Transform root, Transform transform)
            {
                this.root = root;
                this.transform = transform;
                rest = root.InverseTransformPoint(transform.position);
                restRotation = Quaternion.Inverse(root.rotation) * transform.rotation;
            }

            public Vector3 Position => root.InverseTransformPoint(transform.position);
            public void Turn(Quaternion rotation) => transform.rotation = root.rotation * rotation * restRotation;
            public void MoveTo(Vector3 position) => transform.position = root.TransformPoint(position);
        }

        /// <summary>An arm or a leg.</summary>
        public class Limb
        {
            public readonly Bone upper, lower, end;
            readonly float upperLength, lowerLength;
            readonly Vector3 restBend, restForward, restUnder;
            Quaternion lowerRotation;
            Vector3 lowerDirection;

            /// <summary>The directions are how the limb was made: where its middle joint points, and the front and the underside of its end.</summary>
            public Limb(Bone upper, Bone lower, Bone end, Vector3 bend, Vector3 forward, Vector3 under)
            {
                this.upper = upper;
                this.lower = lower;
                this.end = end;
                restBend = bend;
                restForward = forward;
                restUnder = under;
                upperLength = Vector3.Distance(upper.rest, lower.rest);
                lowerLength = Vector3.Distance(lower.rest, end.rest);
            }

            public float Length => upperLength + lowerLength;

            /// <summary>Brings the end to a target, or as near as it gets, with the knee or elbow pointing to one side.</summary>
            public void Reach(Vector3 target, Vector3 bend)
            {
                Vector3 start = upper.Position, way = target - start;
                float distance = Mathf.Clamp(way.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.01f, Length * 0.999f);
                way.Normalize();
                Vector3 side = Vector3.ProjectOnPlane(bend, way).normalized;
                float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
                Vector3 joint = start + way * along + side * Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));

                upper.Turn(Between(lower.rest - upper.rest, restBend, joint - start, side));
                lowerDirection = start + way * distance - joint;
                lowerRotation = Between(end.rest - lower.rest, restBend, lowerDirection, side);
                lower.Turn(lowerRotation);
            }

            /// <summary>Turns the hand or foot. The forearm takes over half of a twist, so the wrist does not wring.</summary>
            public void TurnEnd(Vector3 forward, Vector3 under)
            {
                Quaternion rotation = Between(restForward, restUnder, forward, under);
                Quaternion difference = rotation * Quaternion.Inverse(lowerRotation);
                Vector3 axis = lowerDirection.normalized;
                float twist = 2f * Mathf.Rad2Deg * Mathf.Atan2(Vector3.Dot(new Vector3(difference.x, difference.y, difference.z), axis), difference.w);
                lower.Turn(Quaternion.AngleAxis(Mathf.DeltaAngle(0f, twist) * 0.5f, axis) * lowerRotation);
                end.Turn(rotation);
            }

            static Quaternion Between(Vector3 restForward, Vector3 restSide, Vector3 forward, Vector3 side)
                => Quaternion.LookRotation(forward, side) * Quaternion.Inverse(Quaternion.LookRotation(restForward, restSide));
        }

        static readonly string[] Fingers = { "Index", "Middle", "Ring", "Little" };
        static readonly string[] Joints = { "Proximal", "Intermediate", "Distal" };

        public readonly Bone hips, spine, chest, upperChest, neck, head, leftShoulder, rightShoulder;
        public readonly Limb leftArm, rightArm, leftLeg, rightLeg;
        readonly Transform root;
        readonly Transform[] all;

        /// <summary>The model must be in the pose it was made in.</summary>
        public BodyRig(Transform root)
        {
            this.root = root;
            all = root.GetComponentsInChildren<Transform>(true);
            hips = Find("Hips");
            spine = Find("Spine");
            chest = Find("Chest");
            upperChest = Find("UpperChest");
            neck = Find("Neck");
            head = Find("Head");
            leftShoulder = Find("LeftShoulder");
            rightShoulder = Find("RightShoulder");
            leftArm = Arm("Left", Vector3.left);
            rightArm = Arm("Right", Vector3.right);
            leftLeg = Leg("Left");
            rightLeg = Leg("Right");
        }

        Bone Find(string name) => new Bone(root, System.Array.Find(all, t => t.name == name));

        Limb Arm(string side, Vector3 outwards)
            => new Limb(Find(side + "UpperArm"), Find(side + "LowerArm"), Find(side + "Hand"), Vector3.back, outwards, Vector3.down);

        Limb Leg(string side)
            => new Limb(Find(side + "UpperLeg"), Find(side + "LowerLeg"), Find(side + "Foot"), Vector3.forward, Vector3.forward, Vector3.down);

        /// <summary>Bends all fingers around a grip. They keep that shape when the hand moves.</summary>
        public void CloseHands(float degrees)
        {
            CloseHand("Left", degrees);
            CloseHand("Right", -degrees);
        }

        void CloseHand(string side, float degrees)
        {
            foreach (string finger in Fingers)
                for (int i = 0; i < Joints.Length; i++)
                    Find(side + finger + Joints[i]).Turn(Quaternion.Euler(0f, 0f, degrees * (i + 1)));
            foreach (string joint in Joints)
                Find(side + "Thumb" + joint).Turn(Quaternion.Euler(0f, -degrees * 0.9f, degrees * 0.3f)); // along the gun
        }
    }
}
