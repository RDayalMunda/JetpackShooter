using System;
using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// The one place that keeps time and score. It spawns the fighters, counts kills and deaths,
    /// and names the winners when time runs out.
    /// </summary>
    public class Match : MonoBehaviour
    {
        [Header("Rules")]
        [SerializeField] float respawnSeconds = 3f;
        [SerializeField] float protectionSeconds = 2f;
        [SerializeField] float resultSeconds = 10f;

        [Header("Scene")]
        [SerializeField] Fighter localPlayer;
        [SerializeField] Fighter botPrefab;
        [SerializeField] PrefabPool pool;
        [SerializeField] PickupField pickups;
        [SerializeField] HealthPack[] healthPacks;
        [SerializeField] Transform[] spawnPoints;

        readonly List<Fighter> fighters = new List<Fighter>();
        readonly List<Fighter> standings = new List<Fighter>();
        float resultLeft;
        bool begun;

        /// <summary>Raised when kills, deaths or the list of fighters change.</summary>
        public event Action ScoreChanged;
        public event Action Finished;
        /// <summary>Raised when the results have been shown long enough.</summary>
        public event Action Closed;
        /// <summary>Raised when the local player leaves before the end.</summary>
        public event Action Quit;

        public IReadOnlyList<Fighter> Fighters => fighters;
        /// <summary>Everyone, best first.</summary>
        public IReadOnlyList<Fighter> Standings => standings;
        public Fighter LocalPlayer => localPlayer;
        public PickupField Pickups => pickups;
        public IReadOnlyList<HealthPack> HealthPacks => healthPacks;
        public bool IsPlaying { get; private set; }
        public float TimeLeft { get; private set; }
        /// <summary>Seconds until the results close.</summary>
        public float ResultLeft => resultLeft;

        public void Begin(int minutes, int botCount, BotDifficulty difficulty, string playerName)
        {
            localPlayer.DisplayName = playerName;
            Add(localPlayer);
            for (int i = 1; i <= botCount; i++)
            {
                Fighter bot = Instantiate(botPrefab, transform);
                bot.DisplayName = bot.name = $"Bot {i}";
                bot.GetComponent<BotBrain>().Join(this, difficulty);
                Add(bot);
            }
            foreach (Fighter fighter in fighters) Spawn(fighter);
            TimeLeft = minutes * 60f;
            begun = IsPlaying = true;
            UpdateStandings();
        }

        /// <summary>The local player gives up. Whoever loaded the match decides what follows.</summary>
        public void Leave() => Quit?.Invoke();

        void Add(Fighter fighter)
        {
            fighters.Add(fighter);
            standings.Add(fighter);
            fighter.Died += OnDied;
            fighter.JoinMatch(pool);
        }

        void Update()
        {
            if (!begun) return;
            if (!IsPlaying)
            {
                bool wasOpen = resultLeft > 0f;
                resultLeft -= Time.deltaTime;
                if (wasOpen && resultLeft <= 0f) Closed?.Invoke();
                return;
            }

            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                Finish();
                return;
            }

            foreach (Fighter fighter in fighters)
            {
                if (fighter.IsInPlay) continue;
                fighter.RespawnLeft -= Time.deltaTime;
                if (fighter.RespawnLeft <= 0f) Spawn(fighter);
            }
        }

        void Finish()
        {
            TimeLeft = 0f;
            IsPlaying = false;
            resultLeft = resultSeconds;
            foreach (Fighter fighter in fighters) fighter.Freeze();
            Finished?.Invoke();
        }

        void OnDied(Fighter victim, Fighter killer)
        {
            victim.Deaths++;
            victim.RespawnLeft = respawnSeconds;
            if (killer != null && killer.IsEnemyOf(victim)) killer.Kills++;
            pickups.DropAll(victim);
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

        void Spawn(Fighter fighter) => fighter.Spawn(SafestSpawnPoint(fighter), protectionSeconds);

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
