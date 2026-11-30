using System;
using Enemies;
using UnityEngine;

namespace Level
{
    /// <summary>How many enemies of one type a wave spawns.</summary>
    [Serializable]
    public struct WaveEnemyGroup
    {
        [SerializeField] private EnemyController prefab;
        [SerializeField, Min(0)] private int count;

        public WaveEnemyGroup(EnemyController prefab, int count)
        {
            this.prefab = prefab;
            this.count = count;
        }

        public EnemyController Prefab => prefab;

        public int Count => count;
    }
}
