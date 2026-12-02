using System;
using System.Collections.Generic;
using Enemies;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Level
{
    /// <summary>
    /// Rare, tougher enemy types (e.g. the tank and the mage) that may replace a wave's regular enemies. The chance
    /// grows with the difficulty level (the number of waves already started in the level), so they're rare early on
    /// and common late. Waves keep their total enemy count: an upgrade swaps one enemy for another.
    /// </summary>
    [CreateAssetMenu(fileName = "AdvancedSpawnTable", menuName = "Level/Advanced Spawn Table")]
    public class AdvancedSpawnTable : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            [SerializeField] private EnemyController prefab;

            [Tooltip("First difficulty level (0 = the level's first wave) at which this enemy can appear.")]
            [SerializeField, Min(0)] private int unlockLevel;

            [Tooltip("Chance to replace a regular spawn at the unlock level (0-1).")]
            [SerializeField, Range(0f, 1f)] private float baseChance;

            [Tooltip("Chance added for every level past the unlock level.")]
            [SerializeField, Range(0f, 1f)] private float chancePerLevel;

            [Tooltip("The chance never goes above this.")]
            [SerializeField, Range(0f, 1f)] private float maxChance;

            [Tooltip("Max number of this enemy alive at the same time.")]
            [SerializeField, Min(1)] private int maxAlive;

            [Tooltip("Max number of this enemy one wave can contain.")]
            [SerializeField, Min(1)] private int maxPerWave;

            public EnemyController Prefab => prefab;

            public int MaxAlive => maxAlive;

            public int MaxPerWave => maxPerWave;

            public float GetChance(int level)
            {
                if (prefab == null || level < unlockLevel)
                {
                    return 0f;
                }

                return Mathf.Min(baseChance + chancePerLevel * (level - unlockLevel), maxChance);
            }
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        /// <summary>The chance (0-1) that one regular spawn becomes <paramref name="prefab"/> at <paramref name="level"/>.</summary>
        public float GetChance(EnemyController prefab, int level)
        {
            foreach (Entry entry in entries)
            {
                if (entry.Prefab == prefab)
                {
                    return entry.GetChance(level);
                }
            }

            return 0f;
        }

        /// <summary>True if <paramref name="prefab"/> is one of the advanced types in this table.</summary>
        public bool IsAdvanced(EnemyController prefab)
        {
            foreach (Entry entry in entries)
            {
                if (entry.Prefab != null && entry.Prefab == prefab)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Decides what to spawn in place of <paramref name="prefab"/>: either an advanced enemy that won the roll
        /// (within its alive and per-wave limits) or <paramref name="prefab"/> unchanged. Bosses and advanced enemies
        /// are never replaced.
        /// </summary>
        /// <param name="spawnedThisWave">How many of each prefab this wave has spawned so far.</param>
        /// <param name="alive">How many of each prefab are alive right now.</param>
        public EnemyController TryUpgrade(EnemyController prefab, int level,
            IReadOnlyDictionary<EnemyController, int> spawnedThisWave, IReadOnlyDictionary<EnemyController, int> alive)
        {
            if (prefab == null || (prefab.Config != null && prefab.Config.IsBoss) || IsAdvanced(prefab))
            {
                return prefab;
            }

            foreach (Entry entry in entries)
            {
                float chance = entry.GetChance(level);
                if (chance <= 0f
                    || Count(spawnedThisWave, entry.Prefab) >= entry.MaxPerWave
                    || Count(alive, entry.Prefab) >= entry.MaxAlive)
                {
                    continue;
                }

                if (Random.value < chance)
                {
                    return entry.Prefab;
                }
            }

            return prefab;
        }

        private static int Count(IReadOnlyDictionary<EnemyController, int> counts, EnemyController prefab)
        {
            return counts != null && counts.TryGetValue(prefab, out int count) ? count : 0;
        }
    }
}
