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
        public float spawnMargin = 0.8f;
        public List<SpawnEntry> entries = new();

        public int Wave { get; private set; }
        public int WaveSize { get; private set; }
        public int LeftToSpawn { get; private set; }
        /// <summary>All of this wave's enemies have spawned (they may still be alive).</summary>
        public bool AllSpawned => LeftToSpawn == 0;

        ProtoGame game;
        float nextSpawnAt;

        /// <summary>Testing: the rest of this wave won't spawn.</summary>
        public void SkipRemaining() => LeftToSpawn = 0;

        public void Init(ProtoGame g, List<SpawnEntry> table)
        {
            game = g;
            entries = table;
        }

        public void StartWave(int wave, float delay)
        {
            Wave = wave;
            WaveSize = firstWaveEnemies + Mathf.RoundToInt(extraEnemiesPerWave * (wave - 1));
            LeftToSpawn = WaveSize;
            nextSpawnAt = Time.time + delay;
        }

        void Update()
        {
            if (game == null || !game.IsFighting || AllSpawned || Time.time < nextSpawnAt) return;

            if (game.Enemies.Count < maxAlive && Spawn()) LeftToSpawn--;
            float interval = Mathf.Max(minInterval, startInterval - intervalDropPerWave * (Wave - 1));
            nextSpawnAt = Time.time + interval * UnityEngine.Random.Range(0.7f, 1.3f);
        }

        bool Spawn()
        {
            ProtoEnemyType type = PickType();
            if (type == null) return false;

            // A point on an ellipse just outside the visible area.
            Vector2 half = game.ArenaHalfExtents + Vector2.one * spawnMargin;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            var pos = new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);

            var go = new GameObject(type.name);
            var enemy = go.AddComponent<ProtoEnemy>();
            enemy.Init(game, type, pos, 1f + hpGrowthPerWave * (Wave - 1));
            game.Enemies.Add(enemy);
            return true;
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
