using Enemies.Spawning;
using Player;
using UI;
using UnityEngine;
using UnityEngine.Events;

namespace Level
{
    /// <summary>
    /// Runs the level: starts encounters in order as the player reaches their triggers, and wins the level
    /// once every encounter is cleared. Encounters can't be skipped; only the next one can start.
    /// </summary>
    public class LevelDirector : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("Encounters in the order they must be cleared.")]
        [SerializeField] private Encounter[] encounters = new Encounter[0];

        [Header("Systems")]
        [SerializeField] private PlayerController player;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private ScreenAnnouncer announcer;
        [SerializeField] private KillCam killCam;
        [SerializeField] private EncounterCameraLock cameraLock;
        [SerializeField] private BossHealthBar bossHealthBar;

        [Header("Messages")]
        [SerializeField] private string goMessage = "GO →";
        [SerializeField] private string levelClearMessage = "STAGE CLEAR";
        [SerializeField, Min(0f)] private float levelClearHoldTime = 4f;

        /// <summary>Raised once when the last encounter is cleared.</summary>
        public event UnityAction LevelCompleted;

        public bool IsLevelComplete { get; private set; }

        /// <summary>Index of the next encounter to start (or the running one).</summary>
        public int CurrentEncounterIndex { get; private set; }

        public Encounter CurrentEncounter =>
            CurrentEncounterIndex < encounters.Length ? encounters[CurrentEncounterIndex] : null;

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

            services = new LevelServices(player, spawner, announcer, killCam, cameraLock, bossHealthBar);
        }

        private void OnEnable()
        {
            foreach (Encounter encounter in encounters)
            {
                if (encounter != null)
                {
                    encounter.Cleared += OnEncounterCleared;
                }
            }
        }

        private void OnDisable()
        {
            foreach (Encounter encounter in encounters)
            {
                if (encounter != null)
                {
                    encounter.Cleared -= OnEncounterCleared;
                }
            }
        }

        private void Update()
        {
            if (IsLevelComplete || player == null)
            {
                return;
            }

            Encounter next = CurrentEncounter;
            if (next == null || next.IsActive || next.IsCleared)
            {
                return;
            }

            if (player.transform.position.x >= next.TriggerX)
            {
                next.Begin(services);
            }
        }

        private void OnEncounterCleared(Encounter encounter)
        {
            if (encounter != CurrentEncounter)
            {
                return;
            }

            CurrentEncounterIndex++;
            bool isLast = CurrentEncounterIndex >= encounters.Length;

            if (announcer != null)
            {
                announcer.Show(isLast ? levelClearMessage : goMessage, isLast ? levelClearHoldTime : -1f);
            }

            if (isLast)
            {
                IsLevelComplete = true;
                LevelCompleted?.Invoke();
            }
        }
    }
}
