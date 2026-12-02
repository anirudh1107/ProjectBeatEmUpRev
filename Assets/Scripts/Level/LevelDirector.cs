using Enemies.Spawning;
using Player;
using UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Level
{
    /// <summary>
    /// Runs the level: starts its steps (encounters, cutscenes) in order as the player reaches their triggers, and
    /// wins the level once every step is completed. Steps can't be skipped; only the next one can start.
    /// </summary>
    public class LevelDirector : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("Encounters and cutscenes in the order they must be completed.")]
        [FormerlySerializedAs("encounters")]
        [SerializeField] private LevelStep[] steps = new LevelStep[0];

        [Header("Systems")]
        [SerializeField] private PlayerController player;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private ScreenAnnouncer announcer;
        [SerializeField] private KillCam killCam;
        [SerializeField] private EncounterCameraLock cameraLock;
        [SerializeField] private BossHealthBar bossHealthBar;

        [Header("Cutscenes")]
        [SerializeField] private DialogueBox dialogueBox;
        [SerializeField] private CutsceneLetterbox letterbox;

        [Header("Difficulty")]
        [Tooltip("Advanced enemies (tank, mage) that may replace regular spawns, more often in later waves.")]
        [SerializeField] private AdvancedSpawnTable advancedSpawns;

        [Header("Messages")]
        [SerializeField] private string goMessage = "GO →";
        [SerializeField] private string levelClearMessage = "STAGE CLEAR";
        [SerializeField, Min(0f)] private float levelClearHoldTime = 4f;

        /// <summary>Raised once when the last step is completed.</summary>
        public event UnityAction LevelCompleted;

        public bool IsLevelComplete { get; private set; }

        /// <summary>Index of the next step to start (or the running one).</summary>
        public int CurrentStepIndex { get; private set; }

        /// <summary>Number of waves started so far in the level.</summary>
        public int DifficultyLevel => services != null ? services.DifficultyLevel : 0;

        public LevelStep CurrentStep => CurrentStepIndex < steps.Length ? steps[CurrentStepIndex] : null;

        private LevelServices services;

        private void Awake()
        {
            if (player == null)
            {
                GameObject playerObject = GameObject.FindWithTag(PlayerTag);
                if (playerObject != null)
                {
                    player = playerObject.GetComponent<PlayerController>();
                }
            }

            if (spawner != null)
            {
                spawner.SetKeepAlive(false);
            }

            services = new LevelServices(player, spawner, announcer, killCam, cameraLock, bossHealthBar, advancedSpawns,
                dialogueBox, letterbox);
        }

        private void OnEnable()
        {
            foreach (LevelStep step in steps)
            {
                if (step != null)
                {
                    step.Completed += OnStepCompleted;
                }
            }
        }

        private void OnDisable()
        {
            foreach (LevelStep step in steps)
            {
                if (step != null)
                {
                    step.Completed -= OnStepCompleted;
                }
            }
        }

        private void Update()
        {
            if (IsLevelComplete || player == null)
            {
                return;
            }

            LevelStep next = CurrentStep;
            if (next == null || next.IsActive || next.IsCompleted)
            {
                return;
            }

            if (player.transform.position.x >= next.TriggerX)
            {
                next.Begin(services);
            }
        }

        private void OnStepCompleted(LevelStep step)
        {
            if (step != CurrentStep)
            {
                return;
            }

            CurrentStepIndex++;
            bool isLast = CurrentStepIndex >= steps.Length;

            if (announcer != null)
            {
                if (isLast)
                {
                    announcer.Show(levelClearMessage, levelClearHoldTime);
                }
                else if (step.ShowsGoMessage)
                {
                    announcer.Show(goMessage);
                }
            }

            if (isLast)
            {
                IsLevelComplete = true;
                LevelCompleted?.Invoke();
            }
        }
    }
}
