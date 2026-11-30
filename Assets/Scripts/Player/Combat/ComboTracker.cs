using Combat;

namespace Player.Combat
{
    /// <summary>
    /// Tracks the button sequence of the current combo and picks the next attack.
    /// Step 1 is Light, step 2 Medium, step 3 Knockout. A press that doesn't continue an allowed
    /// route, comes too late, or follows a knockout starts a fresh combo.
    /// </summary>
    public class ComboTracker
    {
        private readonly PlayerCombatConfig config;
        private readonly AttackType[] sequence = new AttackType[ComboRoute.Length];
        private int count;
        private bool attackInProgress;
        private float lastAttackEndTime = float.NegativeInfinity;

        public ComboTracker(PlayerCombatConfig config)
        {
            this.config = config;
        }

        /// <summary>Number of hits in the current combo (0 when no combo is running).</summary>
        public int Step => count;

        /// <summary>Registers a press and returns the attack to perform.</summary>
        public AttackData Next(AttackType type, float now)
        {
            bool expired = !attackInProgress && now - lastAttackEndTime > config.ComboResetTime;
            if (expired || count >= ComboRoute.Length)
            {
                count = 0;
            }

            sequence[count] = type;
            if (!MatchesAnyRoute(count + 1))
            {
                count = 0;
                sequence[0] = type;
            }

            count++;
            attackInProgress = true;

            AttackStrength strength = (AttackStrength)(count - 1);
            return config.GetAttack(type, strength);
        }

        /// <summary>Call when an attack finishes without being chained, to start the reset timer.</summary>
        public void MarkAttackEnded(float now)
        {
            attackInProgress = false;
            lastAttackEndTime = now;

            if (count >= ComboRoute.Length)
            {
                count = 0;
            }
        }

        /// <summary>Breaks the combo immediately (e.g. when the player is hit).</summary>
        public void Reset()
        {
            count = 0;
            attackInProgress = false;
            lastAttackEndTime = float.NegativeInfinity;
        }

        private bool MatchesAnyRoute(int length)
        {
            ComboRoute[] routes = config.ComboRoutes;
            for (int i = 0; i < routes.Length; i++)
            {
                if (routes[i].StartsWith(sequence, length))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
