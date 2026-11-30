using Enemies;
using UnityEngine;
using UnityEngine.Events;

namespace Level
{
    /// <summary>
    /// A fight section of the level. When the player crosses its trigger it fences the player (and camera)
    /// inside its bounds and runs its waves in order. Each wave opens with a title; the last kill of each wave
    /// plays the slow-motion finisher. The encounter is cleared once every wave is defeated.
    /// </summary>
    public class Encounter : MonoBehaviour
    {
        private enum Phase
        {
            Waiting,
            Announcing,
            Fighting,
            Finishing,
            Cleared
        }

        [Tooltip("The encounter starts when the player reaches this X position.")]
        [SerializeField] private Transform trigger;

        [Tooltip("Area the player is kept inside while the encounter runs. Only its X extents are used.")]
        [SerializeField] private BoxCollider bounds;

        [SerializeField] private WaveDefinition[] waves = new WaveDefinition[0];

        [Tooltip("Pause between a wave's finisher and the next wave's title, in seconds.")]
        [SerializeField, Min(0f)] private float waveGap = 0.6f;

        public event UnityAction<Encounter> Started;
        public event UnityAction<Encounter, int> WaveStarted;
        public event UnityAction<Encounter, int> WaveCleared;
        public event UnityAction<Encounter> Cleared;

        public bool IsActive => phase != Phase.Waiting && phase != Phase.Cleared;

        public bool IsCleared => phase == Phase.Cleared;

        /// <summary>Index of the running wave (0-based), or -1 before the first.</summary>
        public int CurrentWaveIndex { get; private set; } = -1;

        public int WaveCount => waves.Length;

        public float TriggerX => trigger != null ? trigger.position.x : transform.position.x;

        /// <summary>X range of the bounds (min, max).</summary>
        public Vector2 BoundsX
        {
            get
            {
                if (bounds == null)
                {
                    return new Vector2(transform.position.x - 9f, transform.position.x + 9f);
                }

                Bounds world = bounds.bounds;
                return new Vector2(world.min.x, world.max.x);
            }
        }

        private Phase phase = Phase.Waiting;
        private LevelServices services;
        private WaveRunner runner;
        private float timer;

        private void Awake()
        {
            if (bounds != null)
            {
                bounds.isTrigger = true;
            }
        }

        /// <summary>Starts the encounter. Called by the <see cref="LevelDirector"/>.</summary>
        public void Begin(LevelServices levelServices)
        {
            if (phase != Phase.Waiting)
            {
                return;
            }

            services = levelServices;
            Vector2 range = BoundsX;
            float margin = services.Player.BodyRadius;
            services.Player.SetHorizontalLimits(range.x + margin, range.y - margin);
            if (services.CameraLock != null)
            {
                services.CameraLock.Lock(range.x, range.y);
            }

            Started?.Invoke(this);
            CurrentWaveIndex = -1;
            StartNextWave();
        }

        private void Update()
        {
            switch (phase)
            {
                case Phase.Announcing:
                    timer -= Time.deltaTime;
                    if (timer <= 0f)
                    {
                        phase = Phase.Fighting;
                    }

                    break;
                case Phase.Fighting:
                    runner.Tick(Time.deltaTime);
                    break;
                case Phase.Finishing:
                    // The gap starts once the finisher is over.
                    if (services.KillCam != null && services.KillCam.IsPlaying)
                    {
                        break;
                    }

                    timer -= Time.unscaledDeltaTime;
                    if (timer <= 0f)
                    {
                        StartNextWave();
                    }

                    break;
            }
        }

        private void StartNextWave()
        {
            CurrentWaveIndex++;
            if (CurrentWaveIndex >= waves.Length)
            {
                Finish();
                return;
            }

            WaveDefinition wave = waves[CurrentWaveIndex];
            runner = new WaveRunner(wave, services.Spawner);
            runner.EnemySpawned += OnEnemySpawned;
            runner.Completed += OnWaveCompleted;

            if (services.Announcer != null)
            {
                services.Announcer.Show(wave.GetTitle(CurrentWaveIndex + 1));
            }

            timer = wave.StartDelay;
            phase = Phase.Announcing;
            WaveStarted?.Invoke(this, CurrentWaveIndex);
        }

        private void OnEnemySpawned(EnemyController enemy)
        {
            if (enemy.Config.IsBoss && services.BossHealthBar != null)
            {
                services.BossHealthBar.Show(enemy);
            }
        }

        private void OnWaveCompleted(EnemyController lastEnemy)
        {
            runner.EnemySpawned -= OnEnemySpawned;
            runner.Completed -= OnWaveCompleted;
            phase = Phase.Finishing;
            timer = waveGap;
            WaveCleared?.Invoke(this, CurrentWaveIndex);

            if (lastEnemy != null && services.KillCam != null)
            {
                services.KillCam.Play(lastEnemy.transform, services.Player.transform, null);
            }
        }

        private void Finish()
        {
            phase = Phase.Cleared;
            runner = null;
            services.Player.ClearHorizontalLimits();
            if (services.CameraLock != null)
            {
                services.CameraLock.Unlock();
            }

            Cleared?.Invoke(this);
        }

        private void OnDrawGizmos()
        {
            Vector2 range = BoundsX;
            float z = bounds != null ? bounds.bounds.center.z : transform.position.z;
            float depth = bounds != null ? bounds.bounds.size.z : 7f;

            Gizmos.color = IsCleared ? new Color(0.3f, 1f, 0.4f, 0.5f) : new Color(1f, 0.3f, 0.2f, 0.6f);
            Gizmos.DrawWireCube(new Vector3((range.x + range.y) * 0.5f, 1f, z), new Vector3(range.y - range.x, 2f, depth));

            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
            float triggerX = TriggerX;
            Gizmos.DrawLine(new Vector3(triggerX, 0f, z - depth * 0.5f), new Vector3(triggerX, 0f, z + depth * 0.5f));
            Gizmos.DrawLine(new Vector3(triggerX, 0f, z), new Vector3(triggerX, 2.5f, z));
        }
    }
}
