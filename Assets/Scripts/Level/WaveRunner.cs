using System.Collections.Generic;
using Enemies;
using Enemies.Spawning;
using UnityEngine;
using UnityEngine.Events;

namespace Level
{
    /// <summary>
    /// Runs one wave: spawns its enemies in random order, one per spawn interval, never letting more than
    /// MaxAlive be alive at once. An enemy counts as defeated the moment its health hits zero.
    /// With an <see cref="AdvancedSpawnTable"/>, each regular spawn may be swapped for an advanced enemy, more often
    /// at higher difficulty levels.
    /// </summary>
    public class WaveRunner
    {
        private readonly WaveDefinition wave;
        private readonly EnemySpawner spawner;
        private readonly List<EnemyController> queue = new List<EnemyController>();
        private readonly List<EnemyController> living = new List<EnemyController>();
        private readonly AdvancedSpawnTable advancedTable;
        private readonly int difficultyLevel;
        private readonly Dictionary<EnemyController, int> spawnedByPrefab = new Dictionary<EnemyController, int>();
        private readonly Dictionary<EnemyController, int> aliveByPrefab = new Dictionary<EnemyController, int>();
        private float spawnTimer;
        private bool completed;

        /// <param name="advancedSpawns">Optional table of advanced enemies that may replace regular spawns.</param>
        /// <param name="level">Difficulty level for the advanced table (0 = the level's first wave).</param>
        public WaveRunner(WaveDefinition wave, EnemySpawner spawner, AdvancedSpawnTable advancedSpawns = null, int level = 0)
        {
            this.wave = wave;
            this.spawner = spawner;
            advancedTable = advancedSpawns;
            difficultyLevel = level;

            foreach (WaveEnemyGroup group in wave.Enemies)
            {
                for (int i = 0; group.Prefab != null && i < group.Count; i++)
                {
                    queue.Add(group.Prefab);
                }
            }

            Shuffle(queue);

            // The queue spawns from the end: bosses go last in the list so they enter first.
            if (wave.IsBossWave)
            {
                queue.Sort((a, b) => IsBoss(a).CompareTo(IsBoss(b)));
            }
        }

        private static bool IsBoss(EnemyController prefab) => prefab.Config != null && prefab.Config.IsBoss;

        /// <summary>Raised once, with the last enemy defeated, when every enemy of the wave is down.</summary>
        public event UnityAction<EnemyController> Completed;

        /// <summary>Raised for every enemy the wave spawns.</summary>
        public event UnityAction<EnemyController> EnemySpawned;

        public int RemainingToSpawn => queue.Count;

        public int AliveCount => living.Count;

        /// <summary>Difficulty level this wave runs at.</summary>
        public int DifficultyLevel => difficultyLevel;

        public bool IsCompleted => completed;

        public void Tick(float deltaTime)
        {
            if (completed)
            {
                return;
            }

            spawnTimer -= deltaTime;
            if (queue.Count > 0 && living.Count < wave.MaxAlive && spawnTimer <= 0f)
            {
                SpawnNext();
                spawnTimer = wave.SpawnInterval;
            }

            // A wave with nothing to spawn completes straight away.
            if (queue.Count == 0 && living.Count == 0)
            {
                Complete(null);
            }
        }

        private void SpawnNext()
        {
            EnemyController prefab = queue[queue.Count - 1];
            queue.RemoveAt(queue.Count - 1);

            if (advancedTable != null)
            {
                prefab = advancedTable.TryUpgrade(prefab, difficultyLevel, spawnedByPrefab, aliveByPrefab);
            }

            EnemyController enemy = spawner.Spawn(prefab);
            if (enemy == null)
            {
                return;
            }

            Increment(spawnedByPrefab, prefab, 1);
            Increment(aliveByPrefab, prefab, 1);
            living.Add(enemy);
            enemy.Health.Died += () =>
            {
                Increment(aliveByPrefab, prefab, -1);
                OnEnemyDied(enemy);
            };
            EnemySpawned?.Invoke(enemy);
        }

        private void OnEnemyDied(EnemyController enemy)
        {
            if (!living.Remove(enemy))
            {
                return;
            }

            if (queue.Count == 0 && living.Count == 0)
            {
                Complete(enemy);
            }
        }

        private void Complete(EnemyController lastEnemy)
        {
            if (completed)
            {
                return;
            }

            completed = true;
            Completed?.Invoke(lastEnemy);
        }

        private static void Increment(Dictionary<EnemyController, int> counts, EnemyController prefab, int amount)
        {
            counts.TryGetValue(prefab, out int count);
            counts[prefab] = count + amount;
        }

        private static void Shuffle(List<EnemyController> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
