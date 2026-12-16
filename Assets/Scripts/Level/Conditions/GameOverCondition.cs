using UnityEngine;

namespace Level.Conditions
{
    /// <summary>
    /// Base for a lose condition. Add one component per condition to the stage (e.g. player defeated, timer out);
    /// each watches its own rule and calls <see cref="EndRun"/>. The first condition to fire ends the run.
    /// </summary>
    public abstract class GameOverCondition : MonoBehaviour
    {
        /// <summary>Ends the run with <paramref name="reason"/> (shown nowhere yet, kept for future screens and analytics).</summary>
        protected void EndRun(string reason)
        {
            Core.GameOver.Trigger(reason);
        }
    }
}
