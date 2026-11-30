using Enemies.Spawning;
using Player;
using UI;

namespace Level
{
    /// <summary>Shared scene systems that encounters use while they run.</summary>
    public class LevelServices
    {
        public LevelServices(PlayerController player, EnemySpawner spawner, ScreenAnnouncer announcer,
            KillCam killCam, EncounterCameraLock cameraLock, BossHealthBar bossHealthBar)
        {
            Player = player;
            Spawner = spawner;
            Announcer = announcer;
            KillCam = killCam;
            CameraLock = cameraLock;
            BossHealthBar = bossHealthBar;
        }

        public PlayerController Player { get; }

        public EnemySpawner Spawner { get; }

        public ScreenAnnouncer Announcer { get; }

        public KillCam KillCam { get; }

        public EncounterCameraLock CameraLock { get; }

        public BossHealthBar BossHealthBar { get; }
    }
}
