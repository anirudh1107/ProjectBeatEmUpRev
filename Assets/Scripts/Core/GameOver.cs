using UnityEngine;
using UnityEngine.Events;

namespace Core
{
    /// <summary>
    /// The single place that ends a run. Any lose condition (the player's defeat today, a timer later) calls
    /// <see cref="Trigger"/>; the first call wins and raises <see cref="Triggered"/>, which the player, the enemies
    /// and the Game Over screen react to. Reset when a new scene is loaded through the scene transition.
    /// </summary>
    public static class GameOver
    {
        public static bool IsOver { get; private set; }

        /// <summary>Why the run ended, as passed to <see cref="Trigger"/>.</summary>
        public static string Reason { get; private set; }

        /// <summary>Raised once per run with the reason, when the run ends.</summary>
        public static event UnityAction<string> Triggered;

        /// <summary>Ends the run. Ignored if it has already ended.</summary>
        public static void Trigger(string reason)
        {
            if (IsOver)
            {
                return;
            }

            IsOver = true;
            Reason = reason;
            Triggered?.Invoke(reason);
        }

        /// <summary>Starts a fresh run (called when a scene is loaded or reloaded).</summary>
        public static void Reset()
        {
            IsOver = false;
            Reason = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Reset();
            Triggered = null;
        }
    }
}
