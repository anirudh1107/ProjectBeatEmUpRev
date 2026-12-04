using UnityEngine;
using UnityEngine.Events;

namespace Core
{
    /// <summary>
    /// Pauses and resumes the game. Pausing stops scaled time and audio and remembers the time scale it replaced
    /// (the kill cam may be in slow motion), so resuming puts it back. Systems that run on unscaled time check
    /// <see cref="IsPaused"/> to freeze as well.
    /// </summary>
    public static class GamePause
    {
        private static float savedTimeScale = 1f;

        public static bool IsPaused { get; private set; }

        /// <summary>Raised with the new state whenever the game is paused or resumed.</summary>
        public static event UnityAction<bool> PauseChanged;

        public static void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            IsPaused = true;
            PauseChanged?.Invoke(true);
        }

        public static void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            Time.timeScale = savedTimeScale;
            AudioListener.pause = false;
            IsPaused = false;
            PauseChanged?.Invoke(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            IsPaused = false;
            savedTimeScale = 1f;
            PauseChanged = null;
        }
    }
}
