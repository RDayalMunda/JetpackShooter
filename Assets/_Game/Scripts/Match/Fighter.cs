using System;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// One participant of a match, human or bot: name, score, dying and coming back. The
    /// <see cref="Match"/> decides when and where fighters spawn.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerController), typeof(PlayerCombat))]
    public class Fighter : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] string displayName = "Player";
        [Tooltip("Hidden while dead: the body, or the held weapon for the player looking through these eyes.")]
        [SerializeField] GameObject visuals;
        [Tooltip("The body left behind on death.")]
        [SerializeField] Ragdoll bodyPrefab;
        [Tooltip("The living body whose pose it takes over. Empty for the player looking through these eyes.")]
        [SerializeField] Transform skeleton;
        [SerializeField] Color hitColor = Color.white;

        PlayerController controller;
        PlayerCombat combat;
        PlayerInteraction interaction;
        PlayerMotor motor;
        CharacterController hitbox;
        PrefabPool pool;
        Renderer[] parts;
        MaterialPropertyBlock flash;
        float flashLeft, protectionLeft;

        public event Action Spawned;
        /// <summary>Raised after dying. The second value is who did it, or null for a fall.</summary>
        public event Action<Fighter, Fighter> Died;

        public Health Health { get; private set; }
        public PlayerCombat Combat => combat;
        public string DisplayName { get => displayName; set => displayName = value; }
        /// <summary>Zero means no team, so everyone else is an enemy.</summary>
        public int Team { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public float RespawnLeft { get; set; }
        public Fighter LastKiller { get; private set; }
        /// <summary>The body left by the last death, or null after a fall and while alive.</summary>
        public Ragdoll Body { get; private set; }
        /// <summary>In the arena and able to be shot at.</summary>
        public bool IsInPlay { get; private set; }
        public bool IsHurt => Health.Current < Health.Max;
        public bool IsProtected => protectionLeft > 0f;
        public Vector3 Velocity => motor.State.Velocity;
        public Vector3 ChestPosition => motor.State.Position + Vector3.up * (motor.State.Height * 0.65f);

        public bool IsEnemyOf(Fighter other) => other != this && (Team == 0 || Team != other.Team);

        void Awake()
        {
            Health = GetComponent<Health>();
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            interaction = GetComponent<PlayerInteraction>();
            motor = GetComponent<PlayerMotor>();
            hitbox = GetComponent<CharacterController>();
            parts = visuals.GetComponentsInChildren<Renderer>();
            flash = new MaterialPropertyBlock();
            flash.SetColor(BaseColor, hitColor);
        }

        void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            combat.Attacked += EndProtection;
            if (interaction != null) interaction.Executed += EndProtection;
        }

        void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
            combat.Attacked -= EndProtection;
            if (interaction != null) interaction.Executed -= EndProtection;
        }

        public void JoinMatch(PrefabPool prefabPool)
        {
            pool = prefabPool;
            combat.Pool = prefabPool;
            Leave();
        }

        public void Spawn(Transform place, float protectionSeconds)
        {
            controller.PlaceAt(place); // also turns the hitbox back on
            combat.ResetLoadout();
            Health.ResetToFull();
            protectionLeft = protectionSeconds;
            Health.Invulnerable = protectionSeconds > 0f;
            LastKiller = null;
            Body = null;
            IsInPlay = true;
            visuals.SetActive(true);
            controller.enabled = true;
            Spawned?.Invoke();
        }

        /// <summary>Takes the fighter out of the arena until the next spawn.</summary>
        public void Leave()
        {
            IsInPlay = false;
            controller.enabled = false;
            hitbox.enabled = false;
            combat.StopAiming();
            if (interaction != null) interaction.Cancel();
            visuals.SetActive(false);
        }

        /// <summary>Stops the fighter where they stand, unhurt, once the match is over.</summary>
        public void Freeze()
        {
            controller.enabled = false;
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
            if (flashLeft > 0f)
            {
                flashLeft -= Time.deltaTime;
                if (flashLeft <= 0f) SetFlash(null);
            }
        }

        void EndProtection()
        {
            protectionLeft = 0f;
            Health.Invulnerable = false;
        }

        void OnDamaged(DamageInfo damage)
        {
            flashLeft = 0.08f;
            SetFlash(flash);
        }

        void OnDied(DamageInfo damage)
        {
            // Someone who falls out of the arena is already far below it.
            if (damage.Attacker != null) LeaveBody(damage.Push);
            LastKiller = damage.Attacker != null ? damage.Attacker.GetComponent<Fighter>() : null;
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
