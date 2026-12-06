using System;
using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    [Serializable]
    public class SpawnEntry
    {
        public ProtoEnemyType type;
        [Tooltip("First wave this enemy can appear in.")]
        public int unlockWave = 1;
        public float weight = 1f;
    }

    /// <summary>
    /// Spawns waves of enemies just outside the screen at random angles. Each wave has more enemies, spawns
    /// them faster and makes them tougher. The wave is cleared when all its enemies have spawned and died.
    /// Every bossEvery-th wave is a boss wave: the boss alone (plus what it summons), by default.
    /// </summary>
    public class ProtoSpawner : MonoBehaviour
    {
        [Header("Wave size")]
        public int firstWaveEnemies = 10;
        public float extraEnemiesPerWave = 5f;
        [Header("Spawn speed")]
        public float startInterval = 1.1f;
        public float intervalDropPerWave = 0.1f;
        public float minInterval = 0.3f;
        [Header("Toughness")]
        [Tooltip("Enemy HP grows by this fraction every wave (0.15 = +15% per wave).")]
        public float hpGrowthPerWave = 0.15f;
        public int maxAlive = 30;
        [Header("Boss")]
        [Tooltip("Every this-many waves is a boss wave. 0 = no bosses.")]
        public int bossEvery = 5;
        [Tooltip("Normal enemies in a boss wave, as a fraction of a normal wave.")]
        [Range(0f, 1f)] public float bossWaveEnemyFraction;
        public float spawnMargin = 0.8f;
        public List<SpawnEntry> entries = new();

        public int Wave { get; private set; }
        public int WaveSize { get; private set; }
        public int LeftToSpawn { get; private set; }
        /// <summary>All of this wave's enemies have spawned (they may still be alive).</summary>
        public bool AllSpawned => LeftToSpawn == 0;
        public bool IsBossWave { get; private set; }
        /// <summary>This wave's boss, or null (also null once it is destroyed).</summary>
        public ProtoEnemy Boss { get; private set; }
        public float HpMultiplier => 1f + hpGrowthPerWave * (Wave - 1);

        ProtoGame game;
        float nextSpawnAt;
        ProtoEnemyType bossType;
        bool bossPending;

        /// <summary>Testing: the rest of this wave won't spawn.</summary>
        public void SkipRemaining() => LeftToSpawn = 0;

        public void Init(ProtoGame g, List<SpawnEntry> table, ProtoEnemyType boss)
        {
            game = g;
            entries = table;
            bossType = boss;
        }

        public void StartWave(int wave, float delay)
        {
            Wave = wave;
            int normal = firstWaveEnemies + Mathf.RoundToInt(extraEnemiesPerWave * (wave - 1));
            IsBossWave = bossType != null && bossEvery > 0 && wave % bossEvery == 0;
            if (IsBossWave) normal = Mathf.RoundToInt(normal * bossWaveEnemyFraction);
            WaveSize = normal + (IsBossWave ? 1 : 0);
            LeftToSpawn = WaveSize;
            bossPending = IsBossWave;
            Boss = null;
            nextSpawnAt = Time.time + delay;
        }

        void Update()
        {
            if (game == null || !game.IsFighting || AllSpawned || Time.time < nextSpawnAt) return;

            if (bossPending)
            {
                Boss = SpawnAt(bossType, RandomEdgePoint());
                bossPending = false;
                LeftToSpawn--;
            }
            else if (game.Enemies.Count < maxAlive && Spawn()) LeftToSpawn--;
            float interval = Mathf.Max(minInterval, startInterval - intervalDropPerWave * (Wave - 1));
            nextSpawnAt = Time.time + interval * UnityEngine.Random.Range(0.7f, 1.3f);
        }

        bool Spawn()
        {
            ProtoEnemyType type = PickType();
            if (type == null) return false;
            SpawnAt(type, RandomEdgePoint());
            return true;
        }

        /// <summary>A point on an ellipse just outside the visible area.</summary>
        Vector2 RandomEdgePoint()
        {
            Vector2 half = game.ArenaHalfExtents + Vector2.one * spawnMargin;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            return new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);
        }

        /// <summary>Creates an enemy with this wave's HP. Also used by the boss to summon minions.</summary>
        public ProtoEnemy SpawnAt(ProtoEnemyType type, Vector2 pos)
        {
            var enemy = new GameObject(type.name).AddComponent<ProtoEnemy>();
            enemy.Init(game, type, pos, HpMultiplier);
            game.Enemies.Add(enemy);
            return enemy;
        }

        ProtoEnemyType PickType()
        {
            float total = 0f;
            foreach (SpawnEntry e in entries)
                if (Wave >= e.unlockWave) total += e.weight;
            if (total <= 0f) return null;

            float roll = UnityEngine.Random.Range(0f, total);
            foreach (SpawnEntry e in entries)
            {
                if (Wave < e.unlockWave) continue;
                roll -= e.weight;
                if (roll <= 0f) return e.type;
            }
            return entries[entries.Count - 1].type;
        }
    }
}
