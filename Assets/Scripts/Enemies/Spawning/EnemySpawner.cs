using System;
using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random;

namespace Enemies.Spawning
{
    /// <summary>
    /// Spawns enemies just outside the camera view. Each spawn picks a random side (left or right) and a random
    /// lane (top, center or down, from the lane markers). If one side is past the stage edge the other is used.
    /// In test mode it keeps a set number of enemies alive.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Serializable]
        private struct SpawnEntry
        {
            [SerializeField] private EnemyController prefab;
            [SerializeField, Min(0f)] private float weight;

            public EnemyController Prefab => prefab;

            public float Weight => weight;
        }

        [Header("Where")]
        [Tooltip("Lane markers (top, center, down). Only their Z (depth) is used.")]
        [SerializeField] private Transform[] laneMarkers;

        [Tooltip("How far beyond the screen edge enemies appear.")]
        [SerializeField, Min(0f)] private float offscreenMargin = 1.5f;

        [Tooltip("X range of the stage. Spawns past it switch to the other side.")]
        [SerializeField] private Vector2 stageXRange = new Vector2(-0.5f, 60.5f);

        [Header("What")]
        [SerializeField] private SpawnEntry[] enemies;

        [Tooltip("Who spawned enemies target. Uses the object tagged Player if left empty.")]
        [SerializeField] private Transform target;

        [Header("Test mode")]
        [Tooltip("Keeps Keep Alive Count enemies in the stage, respawning after defeats.")]
        [SerializeField] private bool keepAlive = true;

        [SerializeField, Min(0)] private int keepAliveCount = 2;
        [SerializeField, Min(0f)] private float initialDelay = 1f;
        [SerializeField, Min(0f)] private float respawnDelay = 2f;

        public IReadOnlyList<EnemyController> AliveEnemies => alive;

        /// <summary>True while test mode keeps enemies alive automatically.</summary>
        public bool KeepAlive => keepAlive;

        /// <summary>Turns the test keep-alive mode on or off (the level flow turns it off).</summary>
        public void SetKeepAlive(bool enabled)
        {
            keepAlive = enabled;
        }

        public event UnityAction<EnemyController> EnemySpawned;
        public event UnityAction<EnemyController> EnemyDespawned;

        private readonly List<EnemyController> alive = new List<EnemyController>();
        private float nextSpawnTime;

        private void Awake()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindWithTag(PlayerTag);
                if (player != null)
                {
                    target = player.transform;
                }
            }

            nextSpawnTime = Time.time + initialDelay;
        }

        private void Update()
        {
            if (!keepAlive || alive.Count >= keepAliveCount || Time.time < nextSpawnTime)
            {
                return;
            }

            EnemyController prefab = PickLeastRepresented();
            if (prefab != null)
            {
                Spawn(prefab);
            }

            nextSpawnTime = Time.time + respawnDelay;
        }

        /// <summary>Spawns a random enemy type, weighted by the entries' weights.</summary>
        public EnemyController SpawnRandom()
        {
            EnemyController prefab = PickWeighted();
            return prefab != null ? Spawn(prefab) : null;
        }

        /// <summary>Spawns <paramref name="prefab"/> off-screen on a random side and lane.</summary>
        public EnemyController Spawn(EnemyController prefab)
        {
            if (prefab == null)
            {
                return null;
            }

            Vector3 position = GetSpawnPosition();
            int facing = target != null && target.position.x < position.x ? -1 : 1;
            Quaternion rotation = Quaternion.Euler(0f, facing > 0 ? 90f : -90f, 0f);

            EnemyController enemy = Instantiate(prefab, position, rotation);
            enemy.Initialize(target);
            enemy.Despawned += OnEnemyDespawned;
            alive.Add(enemy);
            EnemySpawned?.Invoke(enemy);
            return enemy;
        }

        /// <summary>A random off-screen position on one of the lanes.</summary>
        public Vector3 GetSpawnPosition()
        {
            float laneZ = PickLaneZ();
            float groundY = transform.position.y;
            Camera viewCamera = Camera.main;

            if (!CameraViewUtility.TryGetVisibleXRange(viewCamera, laneZ, out float viewMinX, out float viewMaxX))
            {
                float fallbackX = target != null ? target.position.x : transform.position.x;
                viewMinX = fallbackX - 8f;
                viewMaxX = fallbackX + 8f;
            }

            float leftX = viewMinX - offscreenMargin;
            float rightX = viewMaxX + offscreenMargin;
            bool leftValid = leftX >= stageXRange.x;
            bool rightValid = rightX <= stageXRange.y;

            bool useRight = Random.value < 0.5f;
            if (useRight && !rightValid && leftValid)
            {
                useRight = false;
            }
            else if (!useRight && !leftValid && rightValid)
            {
                useRight = true;
            }

            float x = useRight ? rightX : leftX;
            x = Mathf.Clamp(x, stageXRange.x, stageXRange.y);
            return new Vector3(x, groundY, laneZ);
        }

        private float PickLaneZ()
        {
            if (laneMarkers == null || laneMarkers.Length == 0)
            {
                return transform.position.z;
            }

            Transform lane = laneMarkers[Random.Range(0, laneMarkers.Length)];
            return lane != null ? lane.position.z : transform.position.z;
        }

        private EnemyController PickWeighted()
        {
            if (enemies == null || enemies.Length == 0)
            {
                return null;
            }

            float total = 0f;
            foreach (SpawnEntry entry in enemies)
            {
                total += entry.Prefab != null ? entry.Weight : 0f;
            }

            float roll = Random.value * total;
            foreach (SpawnEntry entry in enemies)
            {
                if (entry.Prefab == null)
                {
                    continue;
                }

                roll -= entry.Weight;
                if (roll <= 0f)
                {
                    return entry.Prefab;
                }
            }

            return enemies[enemies.Length - 1].Prefab;
        }

        /// <summary>Picks the type with the fewest enemies alive, so test mode keeps a mix.</summary>
        private EnemyController PickLeastRepresented()
        {
            EnemyController best = null;
            int bestCount = int.MaxValue;

            foreach (SpawnEntry entry in enemies)
            {
                if (entry.Prefab == null || entry.Weight <= 0f)
                {
                    continue;
                }

                int count = 0;
                Type type = entry.Prefab.GetType();
                foreach (EnemyController enemy in alive)
                {
                    if (enemy != null && enemy.GetType() == type)
                    {
                        count++;
                    }
                }

                if (count < bestCount)
                {
                    best = entry.Prefab;
                    bestCount = count;
                }
            }

            return best;
        }

        private void OnEnemyDespawned(EnemyController enemy)
        {
            enemy.Despawned -= OnEnemyDespawned;
            alive.Remove(enemy);
            EnemyDespawned?.Invoke(enemy);
            nextSpawnTime = Mathf.Max(nextSpawnTime, Time.time + respawnDelay);
        }

        private void OnDrawGizmos()
        {
            if (laneMarkers == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.8f);
            foreach (Transform lane in laneMarkers)
            {
                if (lane == null)
                {
                    continue;
                }

                Vector3 from = new Vector3(stageXRange.x, lane.position.y, lane.position.z);
                Vector3 to = new Vector3(stageXRange.y, lane.position.y, lane.position.z);
                Gizmos.DrawLine(from, to);
                Gizmos.DrawWireSphere(lane.position, 0.25f);
            }
        }
    }
}
