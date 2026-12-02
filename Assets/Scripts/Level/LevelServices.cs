using Enemies.Spawning;
using Player;
using UI;

namespace Level
{
    /// <summary>Shared scene systems that level steps use while they run, plus the level's difficulty.</summary>
    public class LevelServices
    {
        public LevelServices(PlayerController player, EnemySpawner spawner, ScreenAnnouncer announcer,
            KillCam killCam, EncounterCameraLock cameraLock, BossHealthBar bossHealthBar,
            AdvancedSpawnTable advancedSpawns = null, DialogueBox dialogueBox = null, CutsceneLetterbox letterbox = null)
        {
            AdvancedSpawns = advancedSpawns;
            Player = player;
            Spawner = spawner;
            Announcer = announcer;
            KillCam = killCam;
            CameraLock = cameraLock;
            BossHealthBar = bossHealthBar;
            DialogueBox = dialogueBox;
            Letterbox = letterbox;
        }

        public PlayerController Player { get; }

        public EnemySpawner Spawner { get; }

        public ScreenAnnouncer Announcer { get; }

        public KillCam KillCam { get; }

        public EncounterCameraLock CameraLock { get; }

        public BossHealthBar BossHealthBar { get; }

        /// <summary>Advanced enemies that may replace regular spawns. Null if the level has none.</summary>
        public AdvancedSpawnTable AdvancedSpawns { get; }

        /// <summary>Bottom-of-screen dialogue window used by cutscenes. Null if the level has none.</summary>
        public DialogueBox DialogueBox { get; }

        /// <summary>Cinematic bars shown during cutscenes. Null if the level has none.</summary>
        public CutsceneLetterbox Letterbox { get; }

        /// <summary>Number of waves started so far in the level (0 during the first). Raises advanced spawn chances.</summary>
        public int DifficultyLevel { get; private set; }

        /// <summary>Called when a wave starts, after it has read the current level.</summary>
        public void AdvanceDifficulty()
        {
            DifficultyLevel++;
        }
    }
}
