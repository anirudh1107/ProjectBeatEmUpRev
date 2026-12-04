using Core;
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
    public class Encounter : LevelStep
    {
        private enum Phase
        {
            Waiting,
            Announcing,
            Fighting,
            Finishing,
            Cleared
        }

        [SerializeField] private WaveDefinition[] waves = new WaveDefinition[0];

        [Tooltip("Pause between a wave's finisher and the next wave's title, in seconds.")]
        [SerializeField, Min(0f)] private float waveGap = 0.6f;

        public event UnityAction<Encounter> Started;
        public event UnityAction<Encounter, int> WaveStarted;
        public event UnityAction<Encounter, int> WaveCleared;
        public event UnityAction<Encounter> Cleared;

        public override bool IsActive => phase != Phase.Waiting && phase != Phase.Cleared;

        public override bool IsCompleted => phase == Phase.Cleared;

        public bool IsCleared => phase == Phase.Cleared;

        /// <summary>Index of the running wave (0-based), or -1 before the first.</summary>
        public int CurrentWaveIndex { get; private set; } = -1;

        public int WaveCount => waves.Length;

        private Phase phase = Phase.Waiting;
        private LevelServices services;
        private WaveRunner runner;
        private float timer;

        /// <summary>Starts the encounter. Called by the <see cref="LevelDirector"/>.</summary>
        public override void Begin(LevelServices levelServices)
        {
            if (phase != Phase.Waiting)
            {
                return;
            }

            services = levelServices;
            LockArea(services);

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
                    if (GamePause.IsPaused || (services.KillCam != null && services.KillCam.IsPlaying))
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
            runner = new WaveRunner(wave, services.Spawner, services.AdvancedSpawns, services.DifficultyLevel);
            services.AdvanceDifficulty();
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
            ReleaseArea(services);

            Cleared?.Invoke(this);
            RaiseCompleted();
        }

        private void OnDrawGizmos()
        {
            Color boundsColor = IsCleared ? new Color(0.3f, 1f, 0.4f, 0.5f) : new Color(1f, 0.3f, 0.2f, 0.6f);
            DrawAreaGizmos(boundsColor, new Color(1f, 0.9f, 0.2f, 0.9f));
        }
    }
}
