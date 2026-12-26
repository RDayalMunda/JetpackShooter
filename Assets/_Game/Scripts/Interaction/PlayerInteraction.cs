using System;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Finds what the interact button would do right now: execute an enemy from behind, or use
    /// swap guns with one that lies nearby. Executing comes first when both are possible.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerCombat))]
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Use")]
        [SerializeField] float useDistance = 2.2f;
        [Tooltip("How far from the centre of the view something may be, in degrees.")]
        [SerializeField] float useAngle = 50f;

        [Header("Execute")]
        [SerializeField] float executeDistance = 2f;
        [Tooltip("How long the button must be held while staying behind the enemy.")]
        [SerializeField] float executeSeconds = 1f;
        [Tooltip("How far from straight behind the enemy still counts, in degrees.")]
        [SerializeField] float behindAngle = 60f;
        [SerializeField] float maxHeightDifference = 1f;
        [SerializeField] float executeCooldown = 1f;

        readonly Collider[] nearby = new Collider[32];
        PlayerMotor motor;
        PlayerCombat combat;
        Health executeTarget, heldTarget;
        Pickup useTarget;
        float cooldown, heldFor;

        /// <summary>Raised after the button was held long enough.</summary>
        public event Action Executed;

        /// <summary>What the interact button does now, or null for nothing.</summary>
        public string Prompt => executeTarget != null ? "Hold to execute"
            : useTarget != null ? useTarget.PromptFor(combat) : null;

        /// <summary>From 0 to 1, how far the execution has come.</summary>
        public float HoldProgress => Mathf.Clamp01(heldFor / executeSeconds);
        /// <summary>The gun that the button would take now, or null.</summary>
        public Pickup UseTarget => executeTarget == null ? useTarget : null;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            combat = GetComponent<PlayerCombat>();
        }

        public void Simulate(in PlayerCommand command, float dt)
        {
            cooldown -= dt;
            FindTargets();
            if (executeTarget != null)
            {
                HoldExecute(command.InteractHeld, dt);
                return;
            }
            StopHolding();
            if (command.Interact && useTarget != null) combat.Match.Take(GetComponent<Fighter>(), useTarget);
        }

        void ClearTargets()
        {
            executeTarget = null;
            useTarget = null;
        }

        /// <summary>Forgets the targets and a started execution, for a player who is dead or done.</summary>
        public void Cancel()
        {
            ClearTargets();
            StopHolding();
        }

        void HoldExecute(bool held, float dt)
        {
            if (!held || executeTarget != heldTarget) StopHolding();
            if (!held) return;
            heldTarget = executeTarget;
            heldFor += dt;
            if (heldFor < executeSeconds) return;
            StopHolding();
            Execute();
        }

        void StopHolding()
        {
            heldTarget = null;
            heldFor = 0f;
        }

        void Execute()
        {
            cooldown = executeCooldown;
            Health target = executeTarget;
            executeTarget = null;
            var damage = new DamageInfo
            {
                Amount = target.Current,
                Point = target.transform.position + Vector3.up,
                Push = transform.forward * 2.5f,
                Attacker = gameObject
            };
            combat.Match.Strike(GetComponent<Fighter>(), target, damage, AttackKind.Execute);
            Executed?.Invoke();
        }

        void FindTargets()
        {
            ClearTargets();
            float nearestExecute = float.MaxValue, nearestUse = float.MaxValue;

            Vector3 center = motor.State.Position + Vector3.up;
            float range = Mathf.Max(useDistance, executeDistance);
            int count = Physics.OverlapSphereNonAlloc(center, range, nearby, Layers.Solid, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider candidate = nearby[i];
                if (candidate.transform == transform) continue;

                if (cooldown <= 0f && candidate.TryGetComponent(out Health health) && CanExecute(health, candidate, out float executeRange))
                {
                    if (executeRange < nearestExecute)
                    {
                        nearestExecute = executeRange;
                        executeTarget = health;
                    }
                }
                else if (candidate.TryGetComponent(out Pickup item) && item.CanReplace(combat) && CanUse(candidate, out float itemRange))
                {
                    if (itemRange < nearestUse)
                    {
                        nearestUse = itemRange;
                        useTarget = item;
                    }
                }
            }
        }

        bool CanExecute(Health target, Collider body, out float distance)
        {
            Vector3 toTarget = target.transform.position - motor.State.Position;
            float height = Mathf.Abs(toTarget.y);
            toTarget.y = 0f;
            distance = toTarget.magnitude;
            if (!target.IsAlive || target.Invulnerable || distance > executeDistance || height > maxHeightDifference) return false;

            // Behind an enemy, the way to them is also the way they are facing.
            Vector3 facing = Quaternion.Euler(0f, motor.State.Yaw, 0f) * Vector3.forward;
            return Vector3.Angle(target.transform.forward, toTarget) <= behindAngle
                && Vector3.Angle(facing, toTarget) <= useAngle
                && CanSee(body);
        }

        bool CanUse(Collider item, out float distance)
        {
            Vector3 eye = motor.EyePosition;
            Vector3 toItem = item.bounds.center - eye;
            distance = Vector3.Distance(motor.State.Position, item.ClosestPoint(motor.State.Position));
            return distance <= useDistance
                && Vector3.Angle(motor.AimRotation * Vector3.forward, toItem) <= useAngle
                && CanSee(item);
        }

        bool CanSee(Collider target)
        {
            Vector3 toTarget = target.bounds.center - motor.EyePosition;
            return !Sight.Raycast(motor.EyePosition, toTarget, toTarget.magnitude, transform, out RaycastHit hit)
                || hit.collider == target;
        }
    }
}
