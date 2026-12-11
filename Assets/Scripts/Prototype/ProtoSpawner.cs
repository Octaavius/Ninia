using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Spawns waves made of patterns (ProtoPatterns.cs): learnable groups of enemies with a set formation
    /// and timing, picked at random until the wave's budget is used. Each pattern comes from a random direction,
    /// sometimes mirrored. Patterns follow each other with a gap that shrinks every wave, so later waves overlap
    /// them and you have to plan. A pattern unlocked this wave is always included, so it gets introduced.
    /// A marker at the screen edge shows where each enemy will come from, warnTime before it spawns.
    /// The wave's timeline waits while maxAlive enemies are alive.
    /// Waves stop getting harder at lastHarderWave, so a focused player can keep going.
    /// Every bossEvery-th wave is a boss wave: the boss alone (plus what it summons), by default.
    /// After a boss wave, ProtoGame starts a coin rush here (StartCoinRush): only golden runners.
    /// The wave is cleared when all its enemies have spawned and died (or escaped).
    /// </summary>
    public class ProtoSpawner : MonoBehaviour
    {
        [Tooltip("From this wave on, waves stop getting harder: size, gaps, HP, speed and damage all stay as in this wave.")]
        [Min(1)] public int lastHarderWave = 20;
        [Header("Wave size: each enemy uses its type's threat")]
        public float firstWaveBudget = 6f;
        public float budgetPerWave = 1.5f;
        [Header("Time between patterns")]
        [Tooltip("Seconds from the last enemy of one pattern to the first of the next, in wave 1.")]
        public float startGap = 3.5f;
        public float gapDropPerWave = 0.2f;
        public float minGap = 0.8f;
        [Tooltip("Gaps are randomly this much shorter or longer (0.25 = ±25%).")]
        [Range(0f, 0.9f)] public float gapJitter = 0.25f;
        [Header("Toughness")]
        [Tooltip("Enemy HP grows by this fraction every wave (0.04 = +4% per wave). Kept low: later waves get " +
                 "harder through more, overlapping and faster patterns, not through enemies that take longer to kill.")]
        public float hpGrowthPerWave = 0.04f;
        [Tooltip("Enemy speed grows by this fraction every wave. Keeps you in flow.")]
        public float speedGrowthPerWave = 0.02f;
        [Tooltip("Enemy contact damage grows by this fraction every wave, so mistakes cost more.")]
        public float damageGrowthPerWave = 0.03f;
        [Tooltip("While this many enemies are alive, the wave's timeline waits.")]
        public int maxAlive = 20;
        [Header("Warnings")]
        [Tooltip("Seconds before an enemy spawns that a marker shows where it will come from.")]
        public float warnTime = 1.2f;
        [Header("Boss")]
        [Tooltip("Every this-many waves is a boss wave. 0 = no bosses.")]
        public int bossEvery = 5;
        [Tooltip("Normal patterns in a boss wave, as a fraction of a normal wave's budget.")]
        [Range(0f, 1f)] public float bossWaveEnemyFraction;
        public float spawnMargin = 0.8f;

        public List<SpawnPattern> patterns = new();

        public int Wave { get; private set; }
        public int WaveSize { get; private set; }
        public int LeftToSpawn => schedule.Count - nextIndex + (bossPending ? 1 : 0);
        /// <summary>All of this wave's enemies have spawned (they may still be alive).</summary>
        public bool AllSpawned => LeftToSpawn == 0;
        public bool IsBossWave { get; private set; }
        /// <summary>The coin rush after a boss wave is running (same wave number, only golden runners).</summary>
        public bool IsCoinRush { get; private set; }
        /// <summary>This wave's boss, or null (also null once it is destroyed).</summary>
        public ProtoEnemy Boss { get; private set; }
        /// <summary>Waves of growth so far: 0 in wave 1, stops growing at lastHarderWave.</summary>
        int Steps => Mathf.Min(Wave, lastHarderWave) - 1;
        public float HpMultiplier => 1f + hpGrowthPerWave * Steps;
        public float SpeedMultiplier => 1f + speedGrowthPerWave * Steps;
        public float DamageMultiplier => 1f + damageGrowthPerWave * Steps;
        /// <summary>Patterns that appear for the first time this wave.</summary>
        public List<SpawnPattern> NewPatterns { get; } = new();

        struct Scheduled
        {
            public float time;
            public ProtoEnemyType type;
            public float angle;
            public SpawnPattern pattern;
            public bool firstOfPattern;
        }

        ProtoGame game;
        ProtoEnemyType bossType;
        bool bossPending;
        readonly List<Scheduled> schedule = new();
        int nextIndex;
        float clock; // wave time; stands still while maxAlive enemies are alive
        readonly List<SpriteRenderer> markers = new();
        readonly HashSet<int> announced = new(); // schedule indexes whose pattern name was shown

        /// <summary>Testing: the rest of this wave won't spawn.</summary>
        public void SkipRemaining()
        {
            nextIndex = schedule.Count;
            bossPending = false;
        }

        public void Init(ProtoGame g, List<SpawnPattern> patternList, ProtoEnemyType boss)
        {
            game = g;
            patterns = patternList;
            bossType = boss;
        }

        public void StartWave(int wave, float delay)
        {
            Wave = wave;
            schedule.Clear();
            announced.Clear();
            nextIndex = 0;
            clock = -delay;
            Boss = null;
            IsCoinRush = false;
            IsBossWave = bossType != null && bossEvery > 0 && wave % bossEvery == 0;
            bossPending = IsBossWave;

            float budget = firstWaveBudget + budgetPerWave * Steps;
            if (IsBossWave) budget *= bossWaveEnemyFraction;

            NewPatterns.Clear();
            if (!IsBossWave && wave > 1) // in wave 1 everything is new: no introductions
                foreach (SpawnPattern p in patterns)
                    if (p.unlockWave == wave) NewPatterns.Add(p);

            float t = 0f;
            var queue = new List<SpawnPattern>(NewPatterns); // new patterns come first, so they are seen alone
            while (true)
            {
                SpawnPattern p;
                if (queue.Count > 0)
                {
                    p = queue[0];
                    queue.RemoveAt(0);
                }
                else
                {
                    p = PickPattern(budget);
                }
                if (p == null) break;

                float baseAngle = Random.Range(0f, 360f);
                float mirror = Random.value < 0.5f ? -1f : 1f;
                for (int i = 0; i < p.units.Count; i++)
                {
                    PatternUnit u = p.units[i];
                    schedule.Add(new Scheduled
                    {
                        time = t + u.delay, type = u.type, angle = baseAngle + mirror * u.angle,
                        pattern = p, firstOfPattern = i == 0,
                    });
                }
                budget -= p.Cost;
                float gap = Mathf.Max(minGap, startGap - gapDropPerWave * Steps);
                t += p.Duration + gap * Random.Range(1f - gapJitter, 1f + gapJitter);
            }
            schedule.Sort((a, b) => a.time.CompareTo(b.time));
            WaveSize = schedule.Count + (IsBossWave ? 1 : 0);
        }

        /// <summary>
        /// Coin rush, after a boss wave: count golden runners spread over duration seconds, from random sides.
        /// Ends like a wave: when all have spawned and been caught or escaped.
        /// </summary>
        public void StartCoinRush(ProtoEnemyType runner, int count, float duration, float delay)
        {
            schedule.Clear();
            announced.Clear();
            nextIndex = 0;
            clock = -delay;
            Boss = null;
            bossPending = false;
            IsBossWave = false;
            IsCoinRush = true;
            NewPatterns.Clear();
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? duration * i / (count - 1) : 0f;
                schedule.Add(new Scheduled { time = t, type = runner, angle = Random.Range(0f, 360f) });
            }
            WaveSize = count;
        }

        /// <summary>A random unlocked pattern that fits the budget left, or null when none does.</summary>
        SpawnPattern PickPattern(float budget)
        {
            float total = 0f;
            foreach (SpawnPattern p in patterns)
                if (Fits(p, budget)) total += p.weight;
            if (total <= 0f) return null;

            float roll = Random.Range(0f, total);
            SpawnPattern last = null;
            foreach (SpawnPattern p in patterns)
            {
                if (!Fits(p, budget)) continue;
                last = p;
                roll -= p.weight;
                if (roll <= 0f) return p;
            }
            return last;
        }

        bool Fits(SpawnPattern p, float budget) => Wave >= p.unlockWave && p.Cost <= budget + 0.01f;

        void Update()
        {
            if (game == null || !game.IsFighting)
            {
                HideMarkers(0);
                return;
            }

            if (game.Enemies.Count < maxAlive) clock += Time.deltaTime;

            if (bossPending && clock >= 0f)
            {
                Boss = SpawnAt(bossType, EdgePoint(Random.Range(0f, 360f), spawnMargin));
                bossPending = false;
            }

            while (nextIndex < schedule.Count && schedule[nextIndex].time <= clock && game.Enemies.Count < maxAlive)
            {
                Scheduled s = schedule[nextIndex];
                SpawnAt(s.type, EdgePoint(s.angle, spawnMargin));
                nextIndex++;
            }

            UpdateMarkers();
        }

        /// <summary>A dot at the screen edge for each enemy about to spawn; grows and brightens as it gets close.</summary>
        void UpdateMarkers()
        {
            int used = 0;
            for (int i = nextIndex; i < schedule.Count; i++)
            {
                Scheduled s = schedule[i];
                float left = s.time - clock;
                if (left > warnTime) break; // sorted by time

                Vector2 pos = EdgePoint(s.angle, -0.45f);
                if (s.firstOfPattern && announced.Add(i))
                    game.FloatText(pos, s.pattern.name, new Color(1f, 1f, 1f, 0.8f), 18f);

                if (used == markers.Count)
                {
                    var go = new GameObject("SpawnMarker");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = game.CircleSprite;
                    sr.sortingOrder = 20;
                    markers.Add(sr);
                }
                SpriteRenderer m = markers[used++];
                float k = 1f - Mathf.Clamp01(left / warnTime); // 0 when it appears, 1 at spawn
                Color c = s.type.fallbackColor;
                c.a = 0.35f + 0.55f * k;
                m.color = c;
                m.transform.position = pos;
                m.transform.localScale = Vector3.one * (0.25f + 0.2f * k);
                m.enabled = true;
            }
            HideMarkers(used);
        }

        void HideMarkers(int from)
        {
            for (int i = from; i < markers.Count; i++) markers[i].enabled = false;
        }

        /// <summary>
        /// A point on an ellipse around the visible area, at this angle (degrees). Positive margin: outside
        /// the screen; negative: inside it.
        /// </summary>
        Vector2 EdgePoint(float angleDegrees, float margin)
        {
            Vector2 half = game.ArenaHalfExtents + Vector2.one * margin;
            float a = angleDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a) * half.x, Mathf.Sin(a) * half.y);
        }

        /// <summary>Creates an enemy with this wave's HP, speed and damage. Also used by the boss to summon minions.</summary>
        public ProtoEnemy SpawnAt(ProtoEnemyType type, Vector2 pos)
        {
            var enemy = new GameObject(type.name).AddComponent<ProtoEnemy>();
            enemy.Init(game, type, pos, HpMultiplier, SpeedMultiplier, DamageMultiplier);
            game.Enemies.Add(enemy);
            return enemy;
        }
    }
}
