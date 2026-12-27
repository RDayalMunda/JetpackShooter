using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The one place that keeps time and score. It spawns the fighters, counts kills and deaths,
    /// and names the winners when time runs out. The host's copy decides. The others ask it and
    /// repeat what it says.
    /// </summary>
    public class Match : MonoBehaviour
    {
        [Header("Rules")]
        [SerializeField] float respawnSeconds = 3f;
        [SerializeField] float protectionSeconds = 2f;
        [SerializeField] float resultSeconds = 10f;
        [Tooltip("How long a jet blocker keeps the jetpack empty.")]
        [SerializeField] float jetBlockSeconds = 10f;

        [Header("Scene")]
        [SerializeField] Fighter localPlayer;
        [SerializeField] Fighter botPrefab;
        [SerializeField] PrefabPool pool;
        [SerializeField] BulletSmoke bulletSmoke;
        [SerializeField] PickupField pickups;
        [SerializeField] HealthPack[] healthPacks;
        [SerializeField] Transform[] spawnPoints;
        [Tooltip("Tall grass to hide in. Empty on maps without it.")]
        [SerializeField] GrassPatch[] grass = Array.Empty<GrassPatch>();

        readonly List<Fighter> fighters = new List<Fighter>();
        readonly List<Fighter> standings = new List<Fighter>();
        float resultLeft;
        bool begun, fallReported;
        byte lastId;
        int lastBot;

        /// <summary>Raised when kills, deaths or the list of fighters change.</summary>
        public event Action ScoreChanged;
        /// <summary>The victim, and who did it, or null for a fall.</summary>
        public event Action<Fighter, Fighter> FighterDied;
        public event Action Finished;
        /// <summary>Raised on the host when the results have been shown long enough.</summary>
        public event Action Closed;
        /// <summary>Raised when the local player leaves before the end.</summary>
        public event Action Quit;

        public IReadOnlyList<Fighter> Fighters => fighters;
        /// <summary>Everyone, best first.</summary>
        public IReadOnlyList<Fighter> Standings => standings;
        public Fighter LocalPlayer => localPlayer;
        public PickupField Pickups => pickups;
        public BulletSmoke BulletSmoke => bulletSmoke;
        public IReadOnlyList<HealthPack> HealthPacks => healthPacks;
        /// <summary>This device is the host.</summary>
        public bool Decides { get; private set; }
        /// <summary>Tells the other devices what happens here.</summary>
        public NetworkMatch Link { get; private set; }
        public bool IsPlaying { get; private set; }
        public float TimeLeft { get; private set; }
        /// <summary>Seconds until the results close.</summary>
        public float ResultLeft => resultLeft;

        /// <summary>Starts the match on the host.</summary>
        public void Begin(NetworkMatch link, int minutes, int botCount, BotDifficulty difficulty, string playerName)
        {
            Link = link;
            Decides = true;
            Add(localPlayer, NewId(), playerName);
            for (int i = 0; i < botCount; i++)
            {
                Fighter bot = Instantiate(botPrefab, transform);
                bot.GetComponent<BotBrain>().Join(this, difficulty);
                Add(bot, NewId(), $"Bot {++lastBot}");
            }
            TimeLeft = minutes * 60f;
            begun = IsPlaying = true;
            foreach (Fighter fighter in fighters) Spawn(fighter);
            UpdateStandings();
        }

        /// <summary>Gets a guest's device ready for what the host will tell.</summary>
        public void Prepare(NetworkMatch link)
        {
            Link = link;
            localPlayer.JoinMatch(this, pool);
        }

        /// <summary>Goes on from where the host's match is now.</summary>
        public void Continue(float timeLeft, float resultsLeft)
        {
            TimeLeft = timeLeft;
            begun = IsPlaying = true;
            UpdateStandings();
            if (resultsLeft > 0f) Finish(resultsLeft);
        }

        /// <summary>Host: lets a player from another device into the running match.</summary>
        public Fighter AddGuest(string playerName)
        {
            // Bots make room for people.
            if (fighters.Count >= Room.MaxPlayers) Remove(fighters.FindLast(fighter => fighter.IsBot));
            return AddRemote(NewId(), playerName);
        }

        public bool IsInGrass(Vector3 feet)
        {
            foreach (GrassPatch patch in grass)
                if (patch.Contains(feet)) return true;
            return false;
        }

        /// <summary>A local player who hides looks through the grass around them, or they would see nothing else.</summary>
        void LateUpdate()
        {
            bool canHide = localPlayer.IsInPlay && localPlayer.IsCrouching;
            foreach (GrassPatch patch in grass) patch.Show(canHide && patch.Contains(localPlayer.transform.position));
        }

        public void SpawnNow(Fighter fighter) => Spawn(fighter);

        public Fighter AddLocal(byte id, string playerName) => Add(localPlayer, id, playerName);

        public Fighter AddRemote(byte id, string playerName)
        {
            Fighter fighter = Instantiate(botPrefab, transform);
            fighter.MakeRemote();
            return Add(fighter, id, playerName);
        }

        /// <summary>The local player gives up. Whoever loaded the match decides what follows.</summary>
        public void Leave() => Quit?.Invoke();

        public Fighter Find(byte id) => fighters.Find(fighter => fighter.Id == id);

        byte NewId()
        {
            do lastId++;
            while (lastId == NetworkMatch.Nobody || Find(lastId) != null);
            return lastId;
        }

        Fighter Add(Fighter fighter, byte id, string displayName)
        {
            fighter.Id = id;
            fighter.DisplayName = fighter.name = displayName;
            fighters.Add(fighter);
            standings.Add(fighter);
            fighter.Hurt += OnHurt;
            fighter.Died += OnDied;
            fighter.JoinMatch(this, pool);
            if (begun) UpdateStandings();
            Link.TellAdded(fighter);
            return fighter;
        }

        public void Remove(Fighter fighter)
        {
            if (!fighters.Remove(fighter)) return;
            standings.Remove(fighter);
            fighter.Hurt -= OnHurt;
            fighter.Died -= OnDied;
            fighter.Leave();
            fighter.Combat.RemoveMines();
            // Not destroyed, because its bullets may still be flying.
            fighter.gameObject.SetActive(false);
            UpdateStandings();
            Link.TellRemoved(fighter);
        }

        void Update()
        {
            if (!begun) return;
            if (!IsPlaying)
            {
                bool wasOpen = resultLeft > 0f;
                resultLeft -= Time.deltaTime;
                if (wasOpen && resultLeft <= 0f && Decides) Closed?.Invoke();
                return;
            }

            TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
            if (Decides && TimeLeft <= 0f)
            {
                Finish(resultSeconds);
                return;
            }

            foreach (Fighter fighter in fighters)
            {
                if (fighter.IsInPlay) continue;
                fighter.RespawnLeft -= Time.deltaTime;
                if (Decides && fighter.RespawnLeft <= 0f) Spawn(fighter);
            }
        }

        /// <summary>The host's clock is the right one.</summary>
        public void SetTimeLeft(float seconds)
        {
            if (IsPlaying) TimeLeft = seconds;
        }

        public void Finish(float secondsToShow)
        {
            if (!IsPlaying) return;
            TimeLeft = 0f;
            IsPlaying = false;
            resultLeft = secondsToShow;
            foreach (Fighter fighter in fighters) fighter.Freeze();
            Finished?.Invoke();
            Link.TellFinished(secondsToShow);
        }

        /// <summary>
        /// A hit that was seen on this device. The host applies it at once. A guest's device asks
        /// the host, whose answer arrives a moment later.
        /// </summary>
        public void Strike(Fighter attacker, Health target, DamageInfo damage, AttackKind kind, WeaponDefinition weapon = null)
        {
            damage.Kind = kind;
            damage.Weapon = weapon;
            if (kind == AttackKind.Grenade)
            {
                if (Decides) target.TakeDamage(damage);
                return;
            }
            // Someone else's bullets are only for show here. Their own device reports the hits.
            if (attacker.IsRemote || !target.TryGetComponent(out Fighter victim)) return;
            if (Decides) target.TakeDamage(damage);
            else Link.AskToStrike(victim, damage);
        }

        /// <summary>A bullet met a mine on this device. The host makes it go off.</summary>
        public void SetOff(Fighter shooter, Mine mine)
        {
            if (shooter.IsRemote) return;
            if (Decides) mine.Explode();
            else Link.AskToSetOff(mine);
        }

        /// <summary>A jet blocker's bubble met someone on this device, maybe its own shooter. The host decides whether it counts.</summary>
        public void BlockJet(Fighter attacker, Fighter victim)
        {
            if (attacker.IsRemote) return;
            if (Decides) DecideJetBlock(attacker, victim);
            else Link.AskToBlockJet(victim);
        }

        /// <summary>Host only.</summary>
        public void DecideJetBlock(Fighter attacker, Fighter victim)
        {
            if (!IsPlaying || !victim.IsInPlay || victim.IsProtected) return;
            ApplyJetBlock(attacker, victim, jetBlockSeconds);
            Link.TellJetBlocked(attacker, victim, jetBlockSeconds);
        }

        /// <summary>
        /// Host only: starts or ends a jet block without a shot. The fighter counts as their own
        /// attacker, so nobody sees a hit.
        /// </summary>
        public void SetJetBlock(Fighter fighter, bool blocked)
        {
            float seconds = blocked ? jetBlockSeconds : 0f;
            ApplyJetBlock(fighter, fighter, seconds);
            Link.TellJetBlocked(fighter, fighter, seconds);
        }

        /// <summary>Host only.</summary>
        public void SetPerks(Fighter fighter, Perks perks)
        {
            fighter.Perks = perks;
            Link.TellPerks(fighter);
        }

        /// <summary>Host only.</summary>
        public void HealFully(Fighter fighter)
        {
            fighter.Health.ResetToFull();
            Link.TellHealed(fighter);
        }

        public void ApplyJetBlock(Fighter attacker, Fighter victim, float seconds)
        {
            victim.BlockJet(seconds);
            if (attacker != victim) attacker.Combat.ReportHit(false);
        }

        /// <summary>Swaps the gun in hand for this one, if the host agrees.</summary>
        public void Take(Fighter fighter, Pickup item)
        {
            if (Decides)
            {
                item.Replace(fighter.Combat);
                return;
            }
            Link.AskToTake(item, fighter.Combat);
            fighter.Combat.AwaitGun();
        }

        public void ReportFall(Fighter fighter)
        {
            if (Decides)
            {
                fighter.Health.Kill();
                return;
            }
            if (fallReported) return;
            fallReported = true;
            Link.AskToFall(fighter);
        }

        public void ReportShot(Fighter fighter, in Shot shot) => Link.SendShot(fighter, shot);
        public void ReportThrow(Fighter fighter, GrenadeKind kind, byte number, Vector3 from, Vector3 velocity) => Link.SendThrow(fighter, kind, number, from, velocity);
        public void ReportExplosion(Fighter fighter, GrenadeKind kind, byte number, Vector3 center) => Link.TellExploded(fighter, kind, number, center);
        public void ReportStuck(Mine mine) => Link.TellStuck(mine);
        public void ReportPackTaken(HealthPack pack, Fighter fighter) => Link.TellPackTaken(Array.IndexOf(healthPacks, pack), fighter);

        public void ReportGift(Fighter fighter, in Gift gift)
        {
            if (fighter.IsRemote) Link.TellGift(fighter, gift);
        }

        /// <summary>Blinds everyone this device moves. The others do the same for their own.</summary>
        public void Flash(Vector3 center)
        {
            foreach (Fighter fighter in fighters)
                if (!fighter.IsRemote && fighter.IsInPlay && !fighter.IsProtected) fighter.Blindness.Expose(center);
        }

        void OnHurt(Fighter victim, DamageInfo damage)
        {
            Fighter attacker = damage.Attacker != null ? damage.Attacker.GetComponent<Fighter>() : null;
            Link.TellHurt(victim, attacker, damage);
            if (attacker == null || attacker == victim) return;
            attacker.EndProtection();
            attacker.Combat.ReportHit(!victim.Health.IsAlive);
        }

        void OnDied(Fighter victim, Fighter killer)
        {
            victim.Deaths++;
            victim.RespawnLeft = respawnSeconds;
            if (killer != null && killer.IsEnemyOf(victim)) killer.Kills++;
            FighterDied?.Invoke(victim, killer);
            if (Decides) pickups.DropAll(victim);
            UpdateStandings();
        }

        void UpdateStandings()
        {
            standings.Sort((a, b) =>
            {
                int order = Compare(a, b);
                return order != 0 ? order : fighters.IndexOf(a).CompareTo(fighters.IndexOf(b));
            });
            ScoreChanged?.Invoke();
        }

        /// <summary>More kills is better. With equal kills, fewer deaths is better.</summary>
        static int Compare(Fighter a, Fighter b)
        {
            return a.Kills != b.Kills ? b.Kills.CompareTo(a.Kills) : a.Deaths.CompareTo(b.Deaths);
        }

        /// <summary>True for everyone who shares first place.</summary>
        public bool IsWinner(Fighter fighter) => Compare(standings[0], fighter) == 0;

        void Spawn(Fighter fighter)
        {
            byte place = (byte)Array.IndexOf(spawnPoints, SafestSpawnPoint(fighter));
            var life = (byte)(fighter.Life + 1);
            SpawnAt(fighter, place, life);
            Link.TellSpawned(fighter, place);
        }

        public void SpawnAt(Fighter fighter, byte place, byte life)
        {
            Transform point = spawnPoints[place];
            if (fighter == localPlayer) fallReported = false;
            fighter.Spawn(point.position, point.eulerAngles.y, life, protectionSeconds);
        }

        /// <summary>The spawn point whose nearest enemy is farthest away.</summary>
        Transform SafestSpawnPoint(Fighter fighter)
        {
            Transform best = null;
            float bestDistance = -1f;
            int first = UnityEngine.Random.Range(0, spawnPoints.Length); // so that ties differ each time
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform candidate = spawnPoints[(first + i) % spawnPoints.Length];
                float nearest = float.MaxValue;
                foreach (Fighter other in fighters)
                {
                    if (!other.IsInPlay || !fighter.IsEnemyOf(other)) continue;
                    nearest = Mathf.Min(nearest, (other.transform.position - candidate.position).sqrMagnitude);
                }
                if (nearest <= bestDistance) continue;
                bestDistance = nearest;
                best = candidate;
            }
            return best;
        }
    }
}
