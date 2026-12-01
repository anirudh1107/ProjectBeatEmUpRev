using System;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Collectables
{
    /// <summary>A weighted list of collectables, of which at most one is dropped (e.g. when an enemy dies).</summary>
    [Serializable]
    public class DropTable
    {
        [Serializable]
        private struct Entry
        {
            [SerializeField] private Collectable prefab;
            [SerializeField, Min(0f)] private float weight;

            public Collectable Prefab => prefab;

            public float Weight => weight;
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        [Tooltip("Chance that anything drops at all (1 = always).")]
        [SerializeField, Range(0f, 1f)] private float dropChance = 1f;

        public float DropChance => dropChance;

        /// <summary>Picks a collectable by weight, or null when nothing drops.</summary>
        public Collectable Roll()
        {
            if (entries == null || entries.Length == 0 || Random.value > dropChance)
            {
                return null;
            }

            float total = 0f;
            foreach (Entry entry in entries)
            {
                total += entry.Prefab != null ? entry.Weight : 0f;
            }

            if (total <= 0f)
            {
                return null;
            }

            float roll = Random.value * total;
            foreach (Entry entry in entries)
            {
                if (entry.Prefab == null || entry.Weight <= 0f)
                {
                    continue;
                }

                roll -= entry.Weight;
                if (roll <= 0f)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        /// <summary>Rolls and drops the result from <paramref name="floorPosition"/>, hopping along <paramref name="direction"/>.</summary>
        public Collectable Spawn(Vector3 floorPosition, int direction)
        {
            Collectable prefab = Roll();
            if (prefab == null)
            {
                return null;
            }

            Collectable drop = Object.Instantiate(prefab, floorPosition, Quaternion.identity);
            drop.Drop(floorPosition, direction);
            return drop;
        }
    }
}
