using System;
using System.Collections.Generic;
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
        const float ScopedMuzzleDistance = 0.9f;
        const int SlotCount = 2;

        [Header("Weapons")]
        [Tooltip("The two guns a new life begins with.")]
        [SerializeField] WeaponDefinition[] startingWeapons = new WeaponDefinition[SlotCount];
        [SerializeField] Projectile bulletPrefab;
        [SerializeField] JetBubble bubblePrefab;
        [SerializeField] GameObject muzzleFlashPrefab;
        [SerializeField] float switchSeconds = 0.3f;

        [Header("Melee, when every bullet is gone")]
        [Tooltip("Part of the enemy's full health that one hit takes.")]
        [SerializeField, Range(0f, 1f)] float meleeDamage = 0.25f;
        [SerializeField] float meleeDistance = 2f;
        [SerializeField] float secondsBetweenMelee = 0.7f;

        [Header("Grenades")]
        [SerializeField] Grenade fragPrefab;
        [SerializeField] Grenade flashPrefab;
        [SerializeField] Mine minePrefab;
        [SerializeField] Grenade launchedPrefab;
        [Tooltip("What a new life begins with.")]
        [SerializeField] GrenadeSet firstGrenades = new GrenadeSet(2, 1, 0);
        [Tooltip("All kinds together.")]
        [SerializeField] int maxGrenades = 5;
        [SerializeField] float throwSpeed = 16f;
        [SerializeField] float secondsBetweenThrows = 0.6f;

        readonly Gun[] guns = new Gun[SlotCount];
        /// <summary>Until each gun can fire again. Switching guns back and forth does not shorten it.</summary>
        readonly float[] shotCooldowns = new float[SlotCount];
        readonly List<Grenade> flying = new List<Grenade>();
        PrefabPool pool;
        /// <summary>The end of the visible gun's barrel, measured from the eyes and turned with the view.</summary>
        Vector3 muzzleOffset;
        PlayerMotor motor;
        Fighter fighter;
        float cooldown, reloadLeft, switchLeft, throwCooldown, charge;
        byte throwCount;
        bool fireHeld, charging;

        public Match Match { get; private set; }
        /// <summary>
        /// How many gifts this life brought. The host and the owner's device count the same ones, so
        /// the host can tell when a message about the guns is older than its last gift.
        /// </summary>
        public byte GiftCount { get; private set; }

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
        public GrenadeSet Grenades { get; private set; }
        /// <summary>The kind that is thrown next.</summary>
        public GrenadeKind SelectedGrenade { get; private set; }
        /// <summary>The kind that switching would choose.</summary>
        public GrenadeKind NextGrenade
        {
            get
            {
                for (int step = 1; step < GrenadeSet.Kinds; step++)
                {
                    var kind = (GrenadeKind)(((int)SelectedGrenade + step) % GrenadeSet.Kinds);
                    if (Grenades[kind] > 0) return kind;
                }
                return SelectedGrenade;
            }
        }
        /// <summary>This character's grenades in the air, and mines anywhere.</summary>
        public IReadOnlyList<Grenade> Flying => flying;
        /// <summary>The spare bullets never run out. For testing.</summary>
        public bool UnlimitedAmmo { get; set; }
        public bool IsReloading => reloadLeft > 0f;
        /// <summary>True when neither gun has a bullet left, so firing becomes a melee hit.</summary>
        public bool IsOutOfAmmo => guns[0].IsEmpty && guns[1].IsEmpty;
        /// <summary>From 0, not aiming, to 1, fully aimed.</summary>
        public float AimAmount { get; private set; }
        /// <summary>How much of the time that fire has to be held has passed, from 0 to 1.</summary>
        public float ChargeAmount => CurrentWeapon != null && CurrentWeapon.chargeSeconds > 0f ? Mathf.Clamp01(charge / CurrentWeapon.chargeSeconds) : 0f;
        public bool CanAim => !IsReloading && switchLeft <= 0f;
        public bool IsScoped => CurrentWeapon != null && CurrentWeapon.hasScope && AimAmount >= 0.95f;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            fighter = GetComponent<Fighter>();
            ResetLoadout();
        }

        /// <summary>Bullets, grenades and effects come from the pool.</summary>
        public void JoinMatch(Match match, PrefabPool prefabPool)
        {
            Match = match;
            pool = prefabPool;
        }

        /// <summary>Back to the guns and grenades of a new life.</summary>
        public void ResetLoadout()
        {
            for (int i = 0; i < SlotCount; i++) guns[i] = Gun.Full(startingWeapons[i]);
            Grenades = firstGrenades;
            SelectedGrenade = GrenadeKind.Frag;
            CurrentSlot = 0;
            GiftCount = 0;
            cooldown = reloadLeft = switchLeft = throwCooldown = 0f;
            Array.Clear(shotCooldowns, 0, SlotCount);
            StopAiming();
        }

        /// <summary>Lowers the gun, which also gives up a shot that was still charging.</summary>
        public void StopAiming()
        {
            AimAmount = 0f;
            StopCharging();
        }

        void StopCharging()
        {
            charging = false;
            charge = 0f;
        }

        /// <summary>Whatever shows the gun tells every frame where its barrel ends, so that bullets come out there.</summary>
        public void HoldMuzzleAt(Vector3 position) => muzzleOffset = Quaternion.Inverse(motor.AimRotation) * (position - motor.EyePosition);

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
            if (taken > 0) Give(new Gift { Kind = GiftKind.Ammo, Slot = slot, Amount = taken });
            return taken;
        }

        /// <summary>Returns which grenades were taken.</summary>
        public GrenadeSet AddGrenades(GrenadeSet offered)
        {
            GrenadeSet taken = offered.Limit(maxGrenades - Grenades.Total);
            if (taken.Total > 0) Give(new Gift { Kind = GiftKind.Grenades, Grenades = taken });
            return taken;
        }

        /// <summary>Takes a gun in place of the one in hand, and returns that one.</summary>
        public Gun ReplaceCurrent(Gun gun)
        {
            Gun old = guns[CurrentSlot];
            Give(new Gift { Kind = GiftKind.Gun, Slot = CurrentSlot, Gun = gun });
            return old;
        }

        /// <summary>Puts a full gun in hand. If it is carried already, that one is filled up instead.</summary>
        public void GiveGun(WeaponDefinition weapon)
        {
            int slot = SlotOf(weapon);
            Give(new Gift { Kind = GiftKind.GunInHand, Slot = slot >= 0 ? slot : CurrentSlot, Gun = Gun.Full(weapon) });
        }

        /// <summary>Puts a starting gun in place of this one. Returns false when nothing can change.</summary>
        public bool LoseGun(WeaponDefinition weapon)
        {
            int slot = SlotOf(weapon);
            WeaponDefinition instead = Array.Find(startingWeapons, candidate => SlotOf(candidate) < 0);
            if (slot < 0 || instead == null) return false;
            Give(new Gift { Kind = GiftKind.Gun, Slot = slot, Gun = Gun.Full(instead) });
            return true;
        }

        public void LoseGrenades(GrenadeSet lost) => Give(new Gift { Kind = GiftKind.GrenadesLost, Grenades = lost });

        void Give(in Gift gift)
        {
            Receive(gift);
            Match.ReportGift(fighter, gift);
        }

        /// <summary>Adds something that the host has already handed over.</summary>
        public void Receive(in Gift gift)
        {
            GiftCount++;
            switch (gift.Kind)
            {
                case GiftKind.Ammo:
                    guns[gift.Slot].Spare += gift.Amount;
                    break;
                case GiftKind.Grenades:
                    Grenades += gift.Grenades;
                    SkipMissingGrenade();
                    break;
                case GiftKind.GrenadesLost:
                    Grenades -= gift.Grenades;
                    SkipMissingGrenade();
                    break;
                case GiftKind.GunInHand:
                    PutInSlot(gift.Slot, gift.Gun);
                    CurrentSlot = gift.Slot;
                    BeginSwitch();
                    break;
                case GiftKind.Gun:
                    PutInSlot(gift.Slot, gift.Gun);
                    if (gift.Slot == CurrentSlot && switchLeft <= 0f) BeginSwitch();
                    break;
            }
        }

        void PutInSlot(int slot, Gun gun)
        {
            guns[slot] = gun;
            shotCooldowns[slot] = 0f;
        }

        /// <summary>Lowers the gun while waiting for the host to hand over another one.</summary>
        public void AwaitGun() => BeginSwitch();

        /// <summary>Shows what someone on another device carries.</summary>
        public void Mirror(Gun first, Gun second, int slot, GrenadeSet grenades)
        {
            guns[0] = first;
            guns[1] = second;
            CurrentSlot = slot;
            Grenades = grenades;
        }

        /// <summary>For devices that only need to see the gun in someone's hands.</summary>
        public void MirrorWeapon(WeaponDefinition weapon) => guns[CurrentSlot].Definition = weapon;

        public void ReportHit(bool killed) => HitLanded?.Invoke(killed);

        public void Simulate(in PlayerCommand command, float dt)
        {
            cooldown -= dt;
            switchLeft -= dt;
            throwCooldown -= dt;
            for (int i = 0; i < SlotCount; i++) shotCooldowns[i] -= dt;
            if (UnlimitedAmmo)
                for (int i = 0; i < SlotCount; i++) guns[i].Spare = guns[i].Definition.reserveSize;

            if (command.SelectSlot > 0) SelectSlot(command.SelectSlot - 1);
            else if (command.SwapWeapon) SelectSlot((CurrentSlot + 1) % SlotCount);
            if (command.SwitchGrenade) SwitchGrenade();
            if (command.ThrowGrenade) TryThrow();

            WeaponDefinition weapon = CurrentWeapon;
            bool firePressed = command.Fire && !fireHeld;
            UpdateReload(weapon, command.Reload || (firePressed && Ammo == 0), dt);
            AimAmount = Mathf.MoveTowards(AimAmount, command.Aim && CanAim ? 1f : 0f, dt / weapon.aimSeconds);

            bool hadAmmo = Ammo > 0;
            if (firePressed && IsOutOfAmmo) TryMelee();
            else if (weapon.chargeSeconds > 0f) UpdateCharge(weapon, firePressed, command.Fire, dt);
            else if (firePressed || (command.Fire && (weapon.automatic || command.RepeatFire))) TryFire(weapon);
            fireHeld = command.Fire;
            if (Ammo == 0) HandleEmpty(command, hadAmmo || firePressed);
        }

        /// <summary>
        /// Reloads or switches by itself, if the player wants that. It switches only after a shot or a
        /// press, so that a player who chooses an empty gun can keep it.
        /// </summary>
        void HandleEmpty(in PlayerCommand command, bool maySwitch)
        {
            if (IsReloading || switchLeft > 0f) return;
            int otherSlot = (CurrentSlot + 1) % SlotCount;
            Gun other = guns[otherSlot];
            if (Reserve == 0)
            {
                if (maySwitch && command.SwitchWhenOut && !other.IsEmpty) SelectSlot(otherSlot);
            }
            else if (maySwitch && command.WhenEmpty == EmptyMagazine.SwitchGun && other.Loaded > 0)
            {
                SelectSlot(otherSlot);
            }
            else if (command.WhenEmpty != EmptyMagazine.Nothing)
            {
                reloadLeft = CurrentWeapon.reloadSeconds;
            }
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

        bool CanFire => cooldown <= 0f && shotCooldowns[CurrentSlot] <= 0f && !IsReloading && Ammo > 0;

        /// <summary>Fires once fire was held for long enough. Letting go starts over.</summary>
        void UpdateCharge(WeaponDefinition weapon, bool pressed, bool held, float dt)
        {
            charging = held && (charging || pressed);
            charge = charging && CanFire ? charge + dt : 0f;
            if (charge < weapon.chargeSeconds) return;
            TryFire(weapon);
            StopCharging();
        }

        void TryFire(WeaponDefinition weapon)
        {
            if (!CanFire) return;
            shotCooldowns[CurrentSlot] = weapon.secondsBetweenShots;
            guns[CurrentSlot].Loaded--;

            // Through a scope the gun is not visible, so the shot leaves from the eye and lands exactly on the crosshair.
            bool scoped = IsScoped && !fighter.IsBot;
            Vector3 muzzle = SpawnPoint(scoped ? Vector3.forward * ScopedMuzzleDistance : muzzleOffset);
            Vector3 target = AimPoint(motor.EyePosition, motor.AimRotation, weapon.fires == Ammunition.Bullets);
            Vector3 direction = (target - muzzle).normalized;
            if (weapon.fires == Ammunition.Grenades)
            {
                Toss(GrenadeKind.Launched, muzzle, direction * weapon.bulletSpeed);
                return;
            }

            Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
            var shot = new Shot
            {
                Weapon = weapon, Muzzle = muzzle, Pitch = angles.x, Yaw = angles.y, Scoped = scoped,
                Spread = Mathf.Lerp(weapon.spread, weapon.aimedSpread, AimAmount),
                Seed = (ushort)UnityEngine.Random.Range(0, ushort.MaxValue + 1)
            };
            Play(shot);
            Match.ReportShot(fighter, shot);
        }

        /// <summary>
        /// Lets the bullets fly. The same shot goes to the same place on every device. The others see
        /// the gun in the hands of a body, not in front of a camera, so there it starts from that one.
        /// </summary>
        public void Play(Shot shot)
        {
            Quaternion aim = Quaternion.Euler(shot.Pitch, shot.Yaw, 0f);
            if (fighter.IsRemote)
            {
                Vector3 target = AimPoint(shot.Muzzle, aim, shot.Weapon.fires == Ammunition.Bullets);
                shot.Muzzle = SpawnPoint(muzzleOffset);
                aim = Quaternion.LookRotation(target - shot.Muzzle);
            }
            if (shot.Weapon.fires == Ammunition.JetBubbles)
                pool.Get(bubblePrefab.gameObject, shot.Muzzle, aim).GetComponent<JetBubble>().Launch(this, fighter, pool, shot.Weapon.bulletSpeed);
            else
                FireBullets(shot, aim);
            // The flash would fill the shooter's whole scope. Everyone else sees it.
            ShowFired(shot.Muzzle, aim, !shot.Scoped || fighter.IsRemote);
        }

        void FireBullets(in Shot shot, Quaternion aim)
        {
            UnityEngine.Random.State before = UnityEngine.Random.state;
            UnityEngine.Random.InitState(shot.Seed);
            for (int i = 0; i < shot.Weapon.pelletsPerShot; i++)
            {
                Vector2 stray = UnityEngine.Random.insideUnitCircle * shot.Spread;
                Quaternion rotation = aim * Quaternion.Euler(stray.x, stray.y, 0f);
                pool.Get(bulletPrefab.gameObject, shot.Muzzle, rotation).GetComponent<Projectile>().Launch(this, pool, shot.Weapon);
            }
            UnityEngine.Random.state = before;
        }

        void ShowFired(Vector3 muzzle, Quaternion aim, bool withFlash)
        {
            if (withFlash) pool.Get(muzzleFlashPrefab, muzzle, aim);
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
                Match.Strike(fighter, health, info, AttackKind.Melee);
            }
            MeleeSwung?.Invoke();
            Attacked?.Invoke();
        }

        void SwitchGrenade() => SelectedGrenade = NextGrenade;

        void SkipMissingGrenade()
        {
            if (Grenades[SelectedGrenade] == 0) SwitchGrenade();
        }

        void TryThrow()
        {
            GrenadeKind kind = SelectedGrenade;
            if (Grenades[kind] <= 0 || throwCooldown > 0f) return;
            Grenades -= GrenadeSet.Of(kind, 1);
            SkipMissingGrenade();
            throwCooldown = secondsBetweenThrows;

            Quaternion aim = motor.AimRotation;
            Vector3 velocity = aim * Quaternion.Euler(-8f, 0f, 0f) * Vector3.forward * throwSpeed + motor.State.Velocity * 0.5f;
            Vector3 from = SpawnPoint(new Vector3(-0.2f, -0.1f, 0.6f));
            Toss(kind, from, velocity);
        }

        /// <summary>Sends off a grenade here and on every other device.</summary>
        void Toss(GrenadeKind kind, Vector3 from, Vector3 velocity)
        {
            // A mine can lie around until the numbers start over, and keeps its own.
            for (int tries = 0; tries <= byte.MaxValue; tries++)
                if (FindFlying(++throwCount) == null) break;
            Throw(kind, throwCount, from, velocity);
            Match.ReportThrow(fighter, kind, throwCount, from, velocity);
        }

        Grenade PrefabOf(GrenadeKind kind) => kind switch
        {
            GrenadeKind.Flash => flashPrefab,
            GrenadeKind.Mine => minePrefab,
            GrenadeKind.Launched => launchedPrefab,
            _ => fragPrefab
        };

        public Grenade FindFlying(byte number) => flying.Find(grenade => grenade.Number == number);

        /// <summary>The number tells this character's grenades apart when one of them explodes.</summary>
        public Grenade Throw(GrenadeKind kind, byte number, Vector3 from, Vector3 velocity)
        {
            Quaternion aim = velocity != Vector3.zero ? Quaternion.LookRotation(velocity) : Quaternion.identity;
            var grenade = pool.Get(PrefabOf(kind).gameObject, from, aim).GetComponent<Grenade>();
            flying.Add(grenade);
            grenade.Launch(fighter, pool, number, velocity);
            if (kind == GrenadeKind.Launched) ShowFired(from, aim, true);
            else Attacked?.Invoke();
            return grenade;
        }

        /// <summary>Shows a mine that was placed before this device came in.</summary>
        public void ShowMine(byte number, Vector3 position, Quaternion rotation) =>
            ((Mine)Throw(GrenadeKind.Mine, number, position, Vector3.zero)).StickAt(position, rotation);

        /// <summary>For someone who leaves the match.</summary>
        public void RemoveMines()
        {
            foreach (Grenade mine in flying.FindAll(grenade => grenade is Mine)) mine.Vanish();
        }

        /// <summary>Called by a grenade that is gone.</summary>
        public void Forget(Grenade grenade) => flying.Remove(grenade);

        /// <summary>Shows an explosion, and blinds whoever looks at a flash, where the host says it was, because grenades can bounce differently here.</summary>
        public void Explode(GrenadeKind kind, byte number, Vector3 center)
        {
            Grenade grenade = FindFlying(number);
            if (grenade != null) grenade.Vanish();
            pool.Get(PrefabOf(kind).ExplosionPrefab, center, Quaternion.identity);
            if (kind == GrenadeKind.Flash) Match.Flash(center);
        }

        /// <summary>
        /// What someone at this place looks at, so bullets from the gun land there. The gun is beside
        /// the eye, so a bullet that goes through walls has to be aimed at what is behind them.
        /// </summary>
        Vector3 AimPoint(Vector3 eye, Quaternion aim, bool throughWalls)
        {
            Vector3 forward = aim * Vector3.forward;
            float reached = 0f;
            for (int walls = throughWalls ? ThinWalls.MaxPerBullet : 0; reached < AimDistance; walls--)
            {
                if (!Sight.Bullet(Match.Fighters, eye + forward * reached, forward, AimDistance - reached, fighter, out BulletHit hit)) break;
                if (walls <= 0 || hit.Wall == null || !ThinWalls.TryPass(hit, forward, out Vector3 exit))
                {
                    // Very close targets would turn the bullet sideways, so aim a little beyond them.
                    return eye + forward * Mathf.Max(reached + hit.Distance, 2f);
                }
                reached = Vector3.Distance(eye, exit);
            }
            return eye + forward * AimDistance;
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
