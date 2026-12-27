using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Plays like a person would: it only sees what is in its line of sight, needs a moment to
    /// react, and aims with an error. It also fetches better guns and ammo. Its choices become
    /// ordinary player commands.
    /// </summary>
    [RequireComponent(typeof(Fighter), typeof(PlayerController), typeof(PlayerInteraction))]
    public class BotBrain : MonoBehaviour, IPlayerCommandSource
    {
        const float ThinkInterval = 0.15f;
        const float SearchSeconds = 8f;
        const float LookAwaySeconds = 1.9f; // a little longer than the fuse of a flash grenade

        [Header("Skill")]
        [SerializeField] float sightDistance = 45f;
        [SerializeField] BotSkill easy = new BotSkill
        {
            reactionSeconds = 2f, aimError = 18f, turnSpeed = 90f,
            pauseSeconds = new Vector2(1.8f, 3.2f), burstSeconds = new Vector2(0.2f, 0.4f),
            secondsBetweenGrenades = 45f, fightMovement = 0.5f
        };
        [SerializeField] BotSkill normal = new BotSkill
        {
            reactionSeconds = 1.4f, aimError = 13f, turnSpeed = 120f,
            pauseSeconds = new Vector2(1.2f, 2.2f), burstSeconds = new Vector2(0.25f, 0.6f),
            secondsBetweenGrenades = 30f, fightMovement = 0.8f
        };
        [SerializeField] BotSkill hard = new BotSkill
        {
            reactionSeconds = 1f, aimError = 9f, turnSpeed = 150f,
            pauseSeconds = new Vector2(0.8f, 1.6f), burstSeconds = new Vector2(0.3f, 0.8f),
            secondsBetweenGrenades = 20f, fightMovement = 1f
        };

        [Header("Fighting")]
        [SerializeField] float preferredDistance = 10f;
        [SerializeField] float shotgunDistance = 8f;
        [Tooltip("Closer than this it does not use the grenade launcher.")]
        [SerializeField] float launcherDistance = 5f;
        [SerializeField] Vector2 grenadeDistance = new Vector2(7f, 18f);
        [Tooltip("Beyond this distance it aims carefully, which also slows it down.")]
        [SerializeField] float carefulDistance = 14f;
        [SerializeField] float meleeRange = 1.8f;

        [Header("Fetching")]
        [SerializeField] float fetchDistance = 40f;
        [SerializeField] int wantedGrenades = 3;
        [Tooltip("Below this part of full health it goes for a health pack.")]
        [SerializeField, Range(0f, 1f)] float hurtFraction = 0.5f;

        Fighter self, target;
        PlayerMotor motor;
        PlayerCombat combat;
        PlayerInteraction interaction;
        Pickup wanted;
        HealthPack wantedPack;
        Match match;
        BotSkill skill;
        Vector3 goal, heading, progressFrom, aimOffset;
        float yaw, pitch, seenFor, thinkLeft, goalLeft, progressLeft, detourLeft, strafeLeft, burstLeft, grenadeLeft, hopLeft, lookAwayLeft;
        float strafe = 1f;
        GrenadeKind? toThrow;
        bool isDummy, seesTarget, climbing, firing, triggerDown;

        /// <summary>Called by the match when it adds the bot, before the first spawn.</summary>
        public void Join(Match newMatch, BotDifficulty difficulty)
        {
            match = newMatch;
            SetDifficulty(difficulty);
        }

        /// <summary>Can change in the middle of a match.</summary>
        public void SetDifficulty(BotDifficulty difficulty)
        {
            isDummy = difficulty == BotDifficulty.Dummy;
            skill = difficulty == BotDifficulty.Easy ? easy : difficulty == BotDifficulty.Hard ? hard : normal;
        }

        void Awake()
        {
            self = GetComponent<Fighter>();
            motor = GetComponent<PlayerMotor>();
            combat = GetComponent<PlayerCombat>();
            interaction = GetComponent<PlayerInteraction>();
        }

        void Start() => GetComponent<PlayerController>().CommandSource = this;
        void OnEnable() => self.Spawned += StartNewLife;
        void OnDisable() => self.Spawned -= StartNewLife;

        void StartNewLife()
        {
            yaw = motor.State.Yaw;
            pitch = 0f;
            target = null;
            wanted = null;
            wantedPack = null;
            toThrow = null;
            seesTarget = climbing = firing = false;
            seenFor = thinkLeft = goalLeft = detourLeft = hopLeft = lookAwayLeft = 0f;
            progressLeft = 1f;
            progressFrom = motor.State.Position;
            grenadeLeft = Random.Range(2f, skill.secondsBetweenGrenades);
        }

        public PlayerCommand NextCommand()
        {
            if (isDummy) return new PlayerCommand { Yaw = yaw };

            float dt = PlayerController.TickInterval;
            thinkLeft -= dt;
            if (thinkLeft <= 0f)
            {
                thinkLeft = ThinkInterval;
                LookForTarget();
                LookForPickup();
                LookForHealth();
                ChooseHeading();
            }
            seenFor = seesTarget ? seenFor + dt : 0f;

            var command = new PlayerCommand();
            Aim(dt);
            if (seesTarget) Fight(ref command, dt);
            else
            {
                triggerDown = false;
                command.Reload = combat.Ammo < combat.CurrentWeapon.magazineSize / 2;
            }
            Move(ref command, dt);
            Fetch(ref command);
            command.Yaw = yaw;
            command.Pitch = pitch;
            return command;
        }

        void LookForTarget()
        {
            bool blind = self.Blindness.CannotSee;
            Fighter nearest = null;
            Fighter nearestVisible = null;
            float nearestDistance = float.MaxValue, nearestVisibleDistance = sightDistance;
            foreach (Fighter other in match.Fighters)
            {
                if (!other.IsInPlay || !self.IsEnemyOf(other) || other.IsHiddenFrom(self)) continue;
                float distance = Vector3.Distance(motor.EyePosition, other.ChestPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = other;
                }
                if (!blind && distance < nearestVisibleDistance && !other.IsProtected && CanSee(other, distance))
                {
                    nearestVisibleDistance = distance;
                    nearestVisible = other;
                }
            }

            seesTarget = nearestVisible != null;
            Fighter next = seesTarget ? nearestVisible : nearest;
            if (next != target) seenFor = 0f;
            // Whoever hides or dies is looked for where they were, and someone new is followed at once.
            if (next != target) goalLeft = next == null ? SearchSeconds : 0f;
            target = next;
            aimOffset = Random.insideUnitSphere * skill.aimError;
        }

        /// <summary>Two pistols are not worth staying in a fight for, and neither is dying.</summary>
        bool IsFetching => wantedPack != null || IsFetchingItem;
        bool IsFetchingItem => wantedPack == null && wanted != null && (!seesTarget || BestWorth() <= 1);

        void LookForHealth()
        {
            wantedPack = null;
            if (self.Health.Current >= self.Health.Max * hurtFraction) return;
            float nearest = fetchDistance;
            foreach (HealthPack pack in match.HealthPacks)
            {
                float distance = Vector3.Distance(motor.State.Position, pack.transform.position);
                if (!pack.IsAvailable || distance >= nearest) continue;
                nearest = distance;
                wantedPack = pack;
            }
        }

        void LookForPickup()
        {
            wanted = null;
            float nearest = fetchDistance;
            foreach (Pickup item in match.Pickups.Items)
            {
                float distance = Vector3.Distance(motor.State.Position, item.transform.position);
                if (distance >= nearest || !Wants(item)) continue;
                nearest = distance;
                wanted = item;
            }
        }

        bool Wants(Pickup item)
        {
            if (!item.isActiveAndEnabled) return false;
            if (!item.IsGun) return combat.Grenades.Total < wantedGrenades;
            WeaponDefinition weapon = item.Gun.Definition;
            int slot = combat.SlotOf(weapon);
            return slot >= 0 ? combat.GunIn(slot).Total < weapon.FullSupply / 2 : weapon.worth > Worth(WorstSlot());
        }

        int Worth(int slot) => combat.GunIn(slot).IsEmpty ? 0 : combat.GunIn(slot).Definition.worth;
        int WorstSlot() => Worth(1) < Worth(0) ? 1 : 0;
        int BestWorth() => Mathf.Max(Worth(0), Worth(1));

        /// <summary>Takes the wanted gun in place of the worse one, once it is close enough.</summary>
        void Fetch(ref PlayerCommand command)
        {
            // The pool reuses items, so it asks again whether this is still something it wants.
            if (wanted == null || interaction.UseTarget != wanted || !Wants(wanted)) return;
            int slot = WorstSlot();
            if (combat.CurrentSlot == slot)
            {
                command.SelectSlot = 0;
                command.Interact = true;
            }
            else
            {
                command.SelectSlot = slot + 1;
            }
        }

        /// <summary>The best gun with bullets for this distance. Guns with many pellets are for close up.</summary>
        int SlotFor(float distance)
        {
            int best = combat.CurrentSlot;
            float bestScore = -1f;
            for (int i = 0; i < 2; i++)
            {
                Gun gun = combat.GunIn(i);
                float score = Worth(i);
                if (!gun.IsEmpty && gun.Definition.pelletsPerShot > 1) score += distance < shotgunDistance ? 5f : -2f;
                // Its own grenades would hurt it too.
                if (gun.Definition.fires == Ammunition.Grenades && distance < launcherDistance) score = 0f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        bool CanSee(Fighter other, float distance)
        {
            Vector3 direction = other.ChestPosition - motor.EyePosition;
            return !Sight.Raycast(motor.EyePosition, direction, distance, transform, out RaycastHit hit)
                || hit.transform == other.transform;
        }

        void Aim(float dt)
        {
            Vector3 direction = heading;
            lookAwayLeft -= dt;
            bool grabbing = IsFetchingItem && (wanted.transform.position - motor.State.Position).sqrMagnitude < 6f;
            if (grabbing)
            {
                direction = wanted.Center - motor.EyePosition;
            }
            else if (seesTarget && lookAwayLeft > 0f)
            {
                direction = motor.EyePosition - target.ChestPosition;
            }
            else if (seesTarget)
            {
                Vector3 toTarget = target.ChestPosition - motor.EyePosition;
                float bulletSpeed = combat.CurrentWeapon != null ? combat.CurrentWeapon.bulletSpeed : 90f;
                direction = toTarget + target.Velocity * (toTarget.magnitude / bulletSpeed);
            }
            if (direction.sqrMagnitude < 0.01f) return;

            Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
            if (seesTarget && !grabbing) angles += aimOffset;
            yaw = Mathf.MoveTowardsAngle(yaw, angles.y, skill.turnSpeed * dt);
            pitch = Mathf.Clamp(Mathf.MoveTowardsAngle(pitch, Mathf.DeltaAngle(0f, angles.x), skill.turnSpeed * dt), -89f, 89f);
        }

        void Fight(ref PlayerCommand command, float dt)
        {
            Vector3 toTarget = target.ChestPosition - motor.EyePosition;
            float distance = toTarget.magnitude;
            command.SelectSlot = SlotFor(distance) + 1;
            command.Reload = combat.Ammo == 0;
            command.Aim = distance > carefulDistance && !IsFetching;
            if (combat.IsOutOfAmmo)
            {
                triggerDown = !triggerDown && distance < meleeRange && seenFor >= skill.reactionSeconds;
                command.Fire = triggerDown;
                return;
            }

            burstLeft -= dt;
            if (burstLeft <= 0f)
            {
                firing = !firing;
                burstLeft = firing ? Random.Range(skill.burstSeconds.x, skill.burstSeconds.y) : Random.Range(skill.pauseSeconds.x, skill.pauseSeconds.y);
            }

            bool onTarget = Vector3.Angle(motor.AimRotation * Vector3.forward, toTarget) < skill.aimError + 4f;
            bool canShoot = onTarget && firing && seenFor >= skill.reactionSeconds;
            // Lets go of the trigger every other tick, so single-shot weapons keep firing.
            triggerDown = canShoot && (combat.CurrentWeapon.automatic || !triggerDown);
            command.Fire = triggerDown;

            grenadeLeft -= dt;
            if (grenadeLeft <= 0f && onTarget && seenFor > 1f && distance > grenadeDistance.x && distance < grenadeDistance.y)
            {
                grenadeLeft = skill.secondsBetweenGrenades * Random.Range(0.8f, 1.4f);
                toThrow = ChooseGrenade();
            }
            if (toThrow.HasValue) ThrowGrenade(ref command, toThrow.Value);
        }

        /// <summary>Any kind it still has, each equally likely.</summary>
        GrenadeKind? ChooseGrenade()
        {
            GrenadeKind? chosen = null;
            int kinds = 0;
            for (int i = 0; i < GrenadeSet.Kinds; i++)
                if (combat.Grenades[(GrenadeKind)i] > 0 && Random.Range(0, ++kinds) == 0) chosen = (GrenadeKind)i;
            return chosen;
        }

        /// <summary>Goes through the kinds, one each tick, until the right one is chosen.</summary>
        void ThrowGrenade(ref PlayerCommand command, GrenadeKind kind)
        {
            command.ThrowGrenade = combat.SelectedGrenade == kind;
            command.SwitchGrenade = !command.ThrowGrenade;
            if (!command.ThrowGrenade) return;
            toThrow = null;
            if (kind == GrenadeKind.Flash) lookAwayLeft = LookAwaySeconds;
        }

        void ChooseHeading()
        {
            Vector3 position = motor.State.Position;
            goalLeft -= ThinkInterval;
            bool fetching = IsFetching;
            bool fighting = seesTarget && !fetching;
            if (fetching)
            {
                goal = wantedPack != null ? wantedPack.transform.position : wanted.transform.position;
                goalLeft = 0f;
            }
            else if (target != null && (seesTarget || goalLeft <= 0f))
            {
                goal = target.transform.position;
                goalLeft = 1.5f;
            }
            else if (target == null && goalLeft <= 0f)
            {
                // Everyone is hidden or dead, so it looks around.
                goal = match.Pickups.Circles[Random.Range(0, match.Pickups.Circles.Count)].transform.position;
                goalLeft = SearchSeconds;
            }

            Vector3 toGoal = goal - position;
            float rise = toGoal.y;
            toGoal.y = 0f;
            Vector3 ahead = toGoal.normalized;

            detourLeft -= ThinkInterval;
            strafeLeft -= ThinkInterval;
            if (strafeLeft <= 0f)
            {
                strafeLeft = Random.Range(0.6f, 1.6f);
                strafe = -strafe;
                if (fighting && Random.value < 0.3f) hopLeft = Random.Range(0.3f, 0.9f);
            }

            if (fighting)
            {
                float distance = combat.IsOutOfAmmo ? 1f : preferredDistance;
                float gap = Mathf.Clamp((toGoal.magnitude - distance) / 4f, -1f, 1f);
                heading = (ahead * gap + Vector3.Cross(Vector3.up, ahead) * strafe) * skill.fightMovement;
            }
            else if (detourLeft <= 0f)
            {
                heading = fetching ? Vector3.ClampMagnitude(toGoal, 1f) : ahead;
            }

            // Goes around, or over, whatever has been in the way for a second.
            progressLeft -= ThinkInterval;
            if (progressLeft <= 0f)
            {
                if (!fighting && (position - progressFrom).sqrMagnitude < 1f)
                {
                    detourLeft = Random.Range(0.7f, 1.4f);
                    heading = Quaternion.Euler(0f, Random.Range(70f, 180f) * strafe, 0f) * ahead;
                    hopLeft = Random.Range(0.5f, 1.4f);
                }
                progressLeft = 1f;
                progressFrom = position;
            }

            heading = Vector3.ClampMagnitude(heading, 1f);
            bool wall = heading.sqrMagnitude > 0.01f
                && Sight.Raycast(position + Vector3.up * 0.7f, heading, 1.6f, transform, out RaycastHit hit)
                && hit.normal.y < 0.5f && hit.transform != (target != null ? target.transform : null);
            // While fighting it stays on its feet unless the enemy is far above.
            climbing = rise > (fighting ? 5f : 1.5f) || wall;

            // Never walks or flies out over the drop around the arena.
            Vector3 drift = motor.State.Velocity * 0.4f;
            drift.y = 0f;
            Vector3 next = position + Vector3.up + heading * 2.5f + drift;
            if (!Physics.Raycast(next, Vector3.down, 30f, Layers.Solid, QueryTriggerInteraction.Ignore))
            {
                heading = new Vector3(-position.x, 0f, -position.z).normalized;
                bool overDrop = !Physics.Raycast(position + Vector3.up, Vector3.down, 30f, Layers.Solid, QueryTriggerInteraction.Ignore);
                climbing |= overDrop;
            }
        }

        void Move(ref PlayerCommand command, float dt)
        {
            hopLeft -= dt;
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * heading;
            command.Move = new Vector2(local.x, local.z);

            PlayerState state = motor.State;
            bool wantsUp = climbing || hopLeft > 0f;
            // Jumping needs a fresh press, so it lets go for one tick after landing.
            command.Jump = wantsUp && !(state.Grounded && state.JumpHeld);
        }
    }
}
