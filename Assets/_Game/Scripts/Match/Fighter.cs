using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>What the host's cheat terminal can switch on for a fighter. It lasts until the match ends.</summary>
    [Flags]
    public enum Perks : byte { None = 0, God = 1, UnlimitedAmmo = 2, UnlimitedFuel = 4 }

    /// <summary>
    /// One participant of a match: name, score, dying and coming back. It is controlled by the
    /// player of this device, by a bot, or by someone on another device. The
    /// <see cref="Match"/> decides when and where fighters spawn.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerController), typeof(PlayerCombat))]
    [RequireComponent(typeof(Blindness), typeof(BodyShape))]
    public class Fighter : MonoBehaviour
    {
        /// <summary>How long an attack or a hit gives away someone who hides.</summary>
        const float RevealSeconds = 2f;
        /// <summary>Enemies this close find someone who hides.</summary>
        const float FindDistance = 2f;
        /// <summary>Between the height of a crouching and a standing body.</summary>
        const float HidingHeight = 1.3f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] string displayName = "Player";
        [Tooltip("Hidden while dead: the body, or the held weapon for the player looking through these eyes.")]
        [SerializeField] GameObject visuals;
        [Tooltip("The body left behind on death.")]
        [SerializeField] Ragdoll bodyPrefab;
        [Tooltip("The living body whose pose it takes over.")]
        [SerializeField] Transform skeleton;
        [SerializeField] Color hitColor = Color.white;

        PlayerController controller;
        PlayerCombat combat;
        PlayerInteraction interaction;
        RemoteBody remoteBody;
        PlayerMotor motor;
        CharacterController hitbox;
        PrefabPool pool;
        Renderer[] parts;
        MaterialPropertyBlock flash;
        float flashLeft, protectionLeft, revealedLeft;
        readonly List<Renderer> shownParts = new List<Renderer>();
        bool unseen;
        Perks perks;

        public event Action Spawned;
        /// <summary>Raised after dying. The second value is who did it, or null for a fall.</summary>
        public event Action<Fighter, Fighter> Died;
        public event Action<Fighter, DamageInfo> Hurt;

        /// <summary>The same on every device.</summary>
        public byte Id { get; set; }
        /// <summary>Counts lives, so that late messages about an earlier one can be told apart.</summary>
        public byte Life { get; set; }
        /// <summary>Someone on another device controls this one.</summary>
        public bool IsRemote { get; private set; }
        public Health Health { get; private set; }
        public PlayerCombat Combat => combat;
        public Blindness Blindness { get; private set; }
        public BodyShape Shape { get; private set; }
        public string DisplayName { get => displayName; set => displayName = value; }
        /// <summary>Zero means no team, so everyone else is an enemy.</summary>
        public int Team { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public float RespawnLeft { get; set; }
        public Perks Perks
        {
            get => perks;
            set
            {
                perks = value;
                Health.Immortal = (value & Perks.God) != 0;
                combat.UnlimitedAmmo = (value & Perks.UnlimitedAmmo) != 0;
                motor.UnlimitedFuel = (value & Perks.UnlimitedFuel) != 0;
            }
        }
        public Fighter LastKiller { get; private set; }
        /// <summary>The hit that ended the last life.</summary>
        public DamageInfo LastDamage { get; private set; }
        /// <summary>The body left by the last death, or null after a fall and while alive.</summary>
        public Ragdoll Body { get; private set; }
        /// <summary>In the arena and able to be shot at.</summary>
        public bool IsInPlay { get; private set; }
        public bool IsHurt => Health.Current < Health.Max;
        public bool IsProtected => protectionLeft > 0f;
        /// <summary>The newest movement, ready to send. Someone else's is passed on as it came.</summary>
        public Motion Motion => IsRemote ? remoteBody.Latest : new Motion(controller.SimulatedTime, Life, motor.State);
        public bool HasMotion => !IsRemote || remoteBody.HasMotion;
        /// <summary>Seconds until the jetpack can fill up again after a jet blocker.</summary>
        public float JetBlockLeft => motor.State.JetBlockLeft;
        public Vector3 Velocity => motor.State.Velocity;
        public Vector3 ChestPosition => motor.State.Position + Vector3.up * (motor.State.Height * 0.65f);

        public bool IsCrouching => motor.State.Height < HidingHeight;

        /// <summary>
        /// Crouching in tall grass, and not given away by an attack or a hit. Every device works
        /// this out for itself, from what it already knows about the fighter.
        /// </summary>
        public bool IsHidden => IsInPlay && IsCrouching && revealedLeft <= 0f && combat.Match.IsInGrass(motor.State.Position);

        public bool IsHiddenFrom(Fighter viewer) =>
            IsHidden && (motor.State.Position - viewer.motor.State.Position).sqrMagnitude > FindDistance * FindDistance;

        /// <summary>Not drawn on this device, because the player here cannot know about them.</summary>
        public bool IsUnseen => unseen;

        public bool IsEnemyOf(Fighter other) => other != this && (Team == 0 || Team != other.Team);

        public Collider Hitbox => hitbox;

        public Vector3 ClosestPoint(Vector3 point) => hitbox.ClosestPoint(point);

        /// <summary>Takes the jetpack fuel away for a while. Only the device that moves this fighter needs to know.</summary>
        public void BlockJet(float seconds)
        {
            if (!IsRemote) motor.BlockJet(seconds);
        }

        void Awake()
        {
            Health = GetComponent<Health>();
            Blindness = GetComponent<Blindness>();
            Shape = GetComponent<BodyShape>();
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            interaction = GetComponent<PlayerInteraction>();
            remoteBody = GetComponent<RemoteBody>();
            motor = GetComponent<PlayerMotor>();
            hitbox = GetComponent<CharacterController>();
            foreach (CharacterSkin skin in visuals.GetComponentsInChildren<CharacterSkin>()) skin.Dress();
            parts = Array.FindAll(visuals.GetComponentsInChildren<Renderer>(), part => part is MeshRenderer || part is SkinnedMeshRenderer);
            flash = new MaterialPropertyBlock();
            flash.SetColor(BaseColor, hitColor);
        }

        void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            combat.Attacked += EndProtection;
            combat.Attacked += Reveal;
        }

        void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
            combat.Attacked -= EndProtection;
            combat.Attacked -= Reveal;
        }

        public void JoinMatch(Match match, PrefabPool prefabPool)
        {
            pool = prefabPool;
            combat.JoinMatch(match, prefabPool);
            Leave();
        }

        public bool IsBot => !IsRemote && TryGetComponent(out BotBrain _);

        /// <summary>Hands the control to another device. Call it right after creating the fighter.</summary>
        public void MakeRemote()
        {
            IsRemote = true;
            GetComponent<BotBrain>().enabled = false;
        }

        /// <summary>Shows someone who was already in the arena when this device came in.</summary>
        public void Appear(Vector3 position, float yaw, byte life, float health)
        {
            Spawn(position, yaw, life, 0f);
            Health.Set(health);
        }

        public void Spawn(Vector3 position, float yaw, byte life, float protectionSeconds)
        {
            Life = life;
            controller.PlaceAt(position, yaw); // also turns the hitbox back on
            combat.ResetLoadout();
            Health.ResetToFull();
            protectionLeft = protectionSeconds;
            Health.Invulnerable = protectionSeconds > 0f;
            LastKiller = null;
            Body = null;
            revealedLeft = 0f;
            IsInPlay = true;
            visuals.SetActive(true);
            SetMoving(true);
            Spawned?.Invoke();
        }

        void SetMoving(bool moving)
        {
            controller.enabled = moving && !IsRemote;
            if (remoteBody == null) return;
            if (moving && IsRemote) remoteBody.Restart();
            else remoteBody.enabled = false;
        }

        /// <summary>A message from the device that controls this fighter.</summary>
        public void Move(in Motion motion)
        {
            if (IsRemote && IsInPlay && motion.Life == Life) remoteBody.Add(motion);
        }

        /// <summary>Called when the fighter is far below the arena.</summary>
        public void Fall() => combat.Match.ReportFall(this);

        /// <summary>Takes the fighter out of the arena until the next spawn.</summary>
        public void Leave()
        {
            IsInPlay = false;
            SetMoving(false);
            hitbox.enabled = false;
            Blindness.Clear();
            combat.StopAiming();
            if (interaction != null) interaction.Cancel();
            visuals.SetActive(false);
        }

        /// <summary>Stops the fighter where they stand, unhurt, once the match is over.</summary>
        public void Freeze()
        {
            SetMoving(false);
            combat.StopAiming();
            if (interaction != null) interaction.Cancel();
            protectionLeft = 0f;
            Health.Invulnerable = true;
        }

        void Update()
        {
            if (protectionLeft > 0f)
            {
                protectionLeft -= Time.deltaTime;
                if (protectionLeft <= 0f) EndProtection();
            }
            revealedLeft -= Time.deltaTime;
            if (flashLeft > 0f)
            {
                flashLeft -= Time.deltaTime;
                if (flashLeft <= 0f) SetFlash(null);
            }
        }

        void Reveal() => revealedLeft = RevealSeconds;

        void LateUpdate()
        {
            Match match = combat.Match;
            if (match == null || this == match.LocalPlayer) return;
            bool hide = IsHiddenFrom(match.LocalPlayer);
            if (!hide && !unseen) return;
            unseen = hide;
            // Asked for again each time, because a new gun has new parts.
            visuals.GetComponentsInChildren(true, shownParts);
            foreach (Renderer part in shownParts) part.forceRenderingOff = hide;
        }

        public void EndProtection()
        {
            protectionLeft = 0f;
            Health.Invulnerable = false;
        }

        void OnDamaged(DamageInfo damage)
        {
            Reveal();
            flashLeft = 0.08f;
            SetFlash(flash);
            Hurt?.Invoke(this, damage);
        }

        void OnDied(DamageInfo damage)
        {
            // Someone who falls out of the arena is already far below it.
            if (damage.Attacker != null) LeaveBody(damage.Push);
            LastKiller = damage.Attacker != null ? damage.Attacker.GetComponent<Fighter>() : null;
            LastDamage = damage;
            Leave();
            Died?.Invoke(this, LastKiller);
        }

        void LeaveBody(Vector3 push)
        {
            Body = pool.Get(bodyPrefab.gameObject, transform.position, transform.rotation).GetComponent<Ragdoll>();
            Body.Fall(pool, skeleton, Velocity, push);
        }

        void SetFlash(MaterialPropertyBlock block)
        {
            foreach (Renderer part in parts) part.SetPropertyBlock(block);
        }
    }
}
