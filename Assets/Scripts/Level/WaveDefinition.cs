using System;
using UnityEngine;

namespace Level
{
    /// <summary>
    /// One wave of an encounter: which enemies to spawn, how often, and how many may be alive at once.
    /// The spawn interval and alive limit are the main difficulty knobs.
    /// </summary>
    [Serializable]
    public class WaveDefinition
    {
        [Tooltip("Text shown when the wave starts. Empty = \"WAVE n\" (or \"BOSS\" for a boss wave).")]
        [SerializeField] private string title;

        [SerializeField] private WaveEnemyGroup[] enemies = new WaveEnemyGroup[0];

        [Tooltip("Seconds between spawns.")]
        [SerializeField, Min(0f)] private float spawnInterval = 1.5f;

        [Tooltip("Max number of this wave's enemies alive at the same time.")]
        [SerializeField, Min(1)] private int maxAlive = 2;

        [Tooltip("Pause after the wave title before the first spawn, in seconds.")]
        [SerializeField, Min(0f)] private float startDelay = 0.8f;

        [Tooltip("Boss waves default their title to \"BOSS\".")]
        [SerializeField] private bool isBossWave;

        public WaveEnemyGroup[] Enemies => enemies;

        public float SpawnInterval => spawnInterval;

        public int MaxAlive => maxAlive;

        public float StartDelay => startDelay;

        public bool IsBossWave => isBossWave;

        /// <summary>The title to show; <paramref name="waveNumber"/> is 1-based.</summary>
        public string GetTitle(int waveNumber)
        {
            if (!string.IsNullOrWhiteSpace(title))
            {
                return title;
            }

            return isBossWave ? "BOSS" : $"WAVE {waveNumber}";
        }

        public int TotalEnemies
        {
            get
            {
                int total = 0;
                foreach (WaveEnemyGroup group in enemies)
                {
                    total += group.Prefab != null ? group.Count : 0;
                }

                return total;
            }
        }
    }
}
