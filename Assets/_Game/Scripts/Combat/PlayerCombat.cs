using System;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The two guns and the grenades of one character. Driven by the same commands and ticks as
    /// <see cref="PlayerMotor"/>, so keyboard, touch, bots and network players all work alike.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerCombat : MonoBehaviour
    {
        const float AimDistance = 200f;
        const int SlotCount = 2;

        [Header("Weapons")]
        [Tooltip("The two guns a new life begins with.")]
        [SerializeField] WeaponDefinition[] startingWeapons = new WeaponDefinition[SlotCount];
        [SerializeField] Projectile bulletPrefab;
        [SerializeField] GameObject muzzleFlashPrefab;
        [Tooltip("Where bullets appear, measured from the eyes.")]
        [SerializeField] Vector3 muzzleOffset = new Vector3(0.22f, -0.16f, 0.9f);
        [SerializeField] Vector3 aimedMuzzleOffset = new Vector3(0f, -0.06f, 0.9f);
        [SerializeField] float switchSeconds = 0.3f;

        [Header("Melee, when every bullet is gone")]
        [Tooltip("Part of the enemy's full health that one hit takes.")]
        [SerializeField, Range(0f, 1f)] float meleeDamage = 0.25f;
        [SerializeField] float meleeDistance = 2f;
        [SerializeField] float secondsBetweenMelee = 0.7f;

        [Header("Grenades")]
        [SerializeField] Grenade grenadePrefab;
        [SerializeField] int startingGrenades = 0;
        [SerializeField] int maxGrenades = 5;
        [SerializeField] float throwSpeed = 16f;
        [SerializeField] float secondsBetweenThrows = 0.6f;

        readonly Gun[] guns = new Gun[SlotCount];
        PrefabPool pool;
        PlayerMotor motor;
        float cooldown, reloadLeft, switchLeft, throwCooldown;
        bool fireHeld;

        /// <summary>Where bullets, grenades and effects come from. The match sets it.</summary>
        public PrefabPool Pool { set => pool = value; }

        /// <summary>Raised for every shot, throw and melee hit.</summary>
        public event Action Attacked;
        /// <summary>Raised for every shot, after the bullets have left.</summary>
        public event Action Fired;
        public event Action MeleeSwung;
        /// <summary>Raised when one of this character's hits lands. The value is true for a kill.</summary>
        public event Action<bool> HitLanded;

        public int CurrentSlot { get; private set; }
        public WeaponDefinition CurrentWeapon => guns[CurrentSlot].Definition;
        /// <summary>Bullets in the magazine.</summary>
        public int Ammo => guns[CurrentSlot].Loaded;
        /// <summary>Spare bullets that reloading draws from.</summary>
        public int Reserve => guns[CurrentSlot].Spare;
        public int Grenades { get; private set; }
        public int MaxGrenades => maxGrenades;
        public bool IsReloading => reloadLeft > 0f;
        /// <summary>True when neither gun has a bullet left, so firing becomes a melee hit.</summary>
        public bool IsOutOfAmmo => guns[0].IsEmpty && guns[1].IsEmpty;
        /// <summary>From 0, not aiming, to 1, fully aimed.</summary>
        public float AimAmount { get; private set; }
        public bool CanAim => !IsReloading && switchLeft <= 0f;
        public bool IsScoped => CurrentWeapon != null && CurrentWeapon.hasScope && AimAmount >= 0.95f;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            ResetLoadout();
        }

        /// <summary>Back to the guns and grenades of a new life.</summary>
        public void ResetLoadout()
        {
            for (int i = 0; i < SlotCount; i++) guns[i] = Gun.Full(startingWeapons[i]);
            Grenades = startingGrenades;
            CurrentSlot = 0;
            cooldown = reloadLeft = switchLeft = throwCooldown = 0f;
            StopAiming();
        }

        public void StopAiming() => AimAmount = 0f;

        public Gun GunIn(int slot) => guns[slot];

        /// <summary>True for the guns everyone gets with a new life.</summary>
        public bool IsStartingWeapon(WeaponDefinition weapon) => Array.IndexOf(startingWeapons, weapon) >= 0;

        /// <summary>The slot that holds this weapon, or -1.</summary>
        public int SlotOf(WeaponDefinition weapon)
        {
            for (int i = 0; i < SlotCount; i++)
                if (guns[i].Definition == weapon) return i;
            return -1;
        }

        /// <summary>Adds spare bullets to the gun of this kind, until it has all it can carry. Returns how many were taken.</summary>
        public int AddAmmo(WeaponDefinition weapon, int bullets)
        {
            int slot = SlotOf(weapon);
            if (slot < 0) return 0;
            int taken = Mathf.Clamp(bullets, 0, weapon.reserveSize - guns[slot].Spare);
            guns[slot].Spare += taken;
            return taken;
        }

        /// <summary>Returns how many grenades were taken.</summary>
        public int AddGrenades(int count)
        {
            int taken = Mathf.Clamp(count, 0, maxGrenades - Grenades);
            Grenades += taken;
            return taken;
        }

        /// <summary>Takes a gun in place of the one in hand, and returns that one.</summary>
        public Gun ReplaceCurrent(Gun gun)
        {
            Gun old = guns[CurrentSlot];
            guns[CurrentSlot] = gun;
            BeginSwitch();
            return old;
        }

        public void ReportHit(bool killed) => HitLanded?.Invoke(killed);

        public void Simulate(in PlayerCommand command, float dt)
        {
            cooldown -= dt;
            switchLeft -= dt;
            throwCooldown -= dt;

            if (command.SelectSlot > 0) SelectSlot(command.SelectSlot - 1);
            else if (command.SwapWeapon) SelectSlot((CurrentSlot + 1) % SlotCount);
            if (command.ThrowGrenade) TryThrow();

            WeaponDefinition weapon = CurrentWeapon;
            bool firePressed = command.Fire && !fireHeld;
            UpdateReload(weapon, command.Reload || (firePressed && Ammo == 0), dt);
            AimAmount = Mathf.MoveTowards(AimAmount, command.Aim && CanAim ? 1f : 0f, dt / weapon.aimSeconds);

            if (firePressed && IsOutOfAmmo) TryMelee();
            else if (firePressed || (command.Fire && weapon.automatic)) TryFire(weapon);
            fireHeld = command.Fire;
        }

        void SelectSlot(int slot)
        {
            if (slot == CurrentSlot || slot >= SlotCount) return;
            CurrentSlot = slot;
            BeginSwitch();
        }

        void BeginSwitch()
        {
            reloadLeft = 0f;
            cooldown = switchLeft = switchSeconds;
            StopAiming();
        }

        void UpdateReload(WeaponDefinition weapon, bool requested, float dt)
        {
            if (reloadLeft > 0f)
            {
                reloadLeft -= dt;
                if (reloadLeft <= 0f) FillMagazine(weapon);
            }
            else if (requested && Reserve > 0 && Ammo < weapon.magazineSize)
            {
                reloadLeft = weapon.reloadSeconds;
            }
        }

        /// <summary>Moves only as many bullets as the magazine is missing and the reserve still has.</summary>
        void FillMagazine(WeaponDefinition weapon)
        {
            int moved = Mathf.Min(weapon.magazineSize - Ammo, Reserve);
            guns[CurrentSlot].Loaded += moved;
            guns[CurrentSlot].Spare -= moved;
        }

        void TryFire(WeaponDefinition weapon)
        {
            if (cooldown > 0f || IsReloading || Ammo <= 0) return;
            cooldown = weapon.secondsBetweenShots;
            guns[CurrentSlot].Loaded--;

            // A scoped shot leaves from the eye, so it lands exactly on the crosshair.
            bool scoped = IsScoped;
            Vector3 muzzle = SpawnPoint(scoped ? Vector3.forward * aimedMuzzleOffset.z : Vector3.Lerp(muzzleOffset, aimedMuzzleOffset, AimAmount));
            Vector3 direction = (AimPoint() - muzzle).normalized;
            Quaternion aim = Quaternion.LookRotation(direction);
            float spread = Mathf.Lerp(weapon.spread, weapon.aimedSpread, AimAmount);
            for (int i = 0; i < weapon.pelletsPerShot; i++)
            {
                Vector2 stray = UnityEngine.Random.insideUnitCircle * spread;
                Quaternion rotation = aim * Quaternion.Euler(stray.x, stray.y, 0f);
                pool.Get(bulletPrefab.gameObject, muzzle, rotation).GetComponent<Projectile>().Launch(this, pool, weapon);
            }
            // The flash would fill the whole scope.
            if (muzzleFlashPrefab != null && !scoped) pool.Get(muzzleFlashPrefab, muzzle, aim);
            Fired?.Invoke();
            Attacked?.Invoke();
        }

        void TryMelee()
        {
            if (cooldown > 0f) return;
            cooldown = secondsBetweenMelee;
            Vector3 forward = motor.AimRotation * Vector3.forward;
            if (Sight.SphereCast(motor.EyePosition, 0.35f, forward, meleeDistance, transform, out RaycastHit hit)
                && hit.collider.TryGetComponent(out Health health))
            {
                var info = new DamageInfo { Amount = health.Max * meleeDamage, Point = hit.point, Push = forward * 3f, Attacker = gameObject };
                if (health.TakeDamage(info)) ReportHit(!health.IsAlive);
            }
            MeleeSwung?.Invoke();
            Attacked?.Invoke();
        }

        void TryThrow()
        {
            if (Grenades <= 0 || throwCooldown > 0f) return;
            Grenades--;
            throwCooldown = secondsBetweenThrows;

            Quaternion aim = motor.AimRotation;
            Vector3 velocity = aim * Quaternion.Euler(-8f, 0f, 0f) * Vector3.forward * throwSpeed + motor.State.Velocity * 0.5f;
            Vector3 from = SpawnPoint(new Vector3(-0.2f, -0.1f, 0.6f));
            pool.Get(grenadePrefab.gameObject, from, aim).GetComponent<Grenade>().Launch(this, pool, velocity);
            Attacked?.Invoke();
        }

        /// <summary>What the crosshair is on, so bullets from the gun land where the player looks.</summary>
        Vector3 AimPoint()
        {
            Vector3 eye = motor.EyePosition;
            Vector3 forward = motor.AimRotation * Vector3.forward;
            bool hit = Sight.Raycast(eye, forward, AimDistance, transform, out RaycastHit info);
            // Very close targets would turn the bullet sideways, so aim a little beyond them.
            return eye + forward * (hit ? Mathf.Max(info.distance, 2f) : AimDistance);
        }

        /// <summary>A point near the eyes, pulled back if a wall is in the way.</summary>
        Vector3 SpawnPoint(Vector3 offset)
        {
            Vector3 eye = motor.EyePosition;
            Vector3 toPoint = motor.AimRotation * offset;
            if (!Sight.SphereCast(eye, 0.1f, toPoint.normalized, toPoint.magnitude, transform, out RaycastHit hit))
                return eye + toPoint;
            return eye + toPoint.normalized * Mathf.Max(0f, hit.distance - 0.05f);
        }
    }
}
