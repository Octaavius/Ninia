using System;
using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    [Serializable]
    public class SpawnEntry
    {
        public ProtoEnemyType type;
        [Tooltip("Seconds into the run before this enemy can appear.")]
        public float unlockAt;
        public float weight = 1f;
    }

    /// <summary>Spawns enemies just outside the screen at a random angle, faster as the run goes on.</summary>
    public class ProtoSpawner : MonoBehaviour
    {
        public float startInterval = 1.6f;
        public float minInterval = 0.45f;
        [Tooltip("Seconds to go from startInterval to minInterval.")]
        public float rampSeconds = 120f;
        public int maxAlive = 25;
        public float spawnMargin = 0.8f;
        public List<SpawnEntry> entries = new();

        ProtoGame game;
        float nextSpawnAt;

        public void Init(ProtoGame g, List<SpawnEntry> table)
        {
            game = g;
            entries = table;
            ResetState();
        }

        public void ResetState() => nextSpawnAt = Time.time + 1f;

        void Update()
        {
            if (game == null || game.IsOver || Time.time < nextSpawnAt) return;

            if (game.Enemies.Count < maxAlive) Spawn();
            float interval = Mathf.Lerp(startInterval, minInterval, game.Elapsed / rampSeconds);
            nextSpawnAt = Time.time + interval * UnityEngine.Random.Range(0.7f, 1.3f);
        }

        void Spawn()
        {
            ProtoEnemyType type = PickType();
            if (type == null) return;

            // A point on an ellipse just outside the visible area.
            Vector2 half = game.ArenaHalfExtents + Vector2.one * spawnMargin;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            var pos = new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);

            var go = new GameObject(type.name);
            var enemy = go.AddComponent<ProtoEnemy>();
            enemy.Init(game, type, pos);
            game.Enemies.Add(enemy);
        }

        ProtoEnemyType PickType()
        {
            float total = 0f;
            foreach (SpawnEntry e in entries)
                if (game.Elapsed >= e.unlockAt) total += e.weight;
            if (total <= 0f) return null;

            float roll = UnityEngine.Random.Range(0f, total);
            foreach (SpawnEntry e in entries)
            {
                if (game.Elapsed < e.unlockAt) continue;
                roll -= e.weight;
                if (roll <= 0f) return e.type;
            }
            return entries[entries.Count - 1].type;
        }
    }
}
