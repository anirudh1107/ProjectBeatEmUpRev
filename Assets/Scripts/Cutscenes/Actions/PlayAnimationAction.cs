using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>How long an animation action holds its track.</summary>
    public enum AnimationWait
    {
        /// <summary>Until the clip has played to the end.</summary>
        UntilFinished,

        /// <summary>For a fixed number of seconds, then back to idle (good for looping or held poses).</summary>
        ForSeconds,

        /// <summary>
        /// Not at all: the next action starts straight away while the clip plays on (follow it with a wait and a
        /// signal to sync a reaction with the moment of impact).
        /// </summary>
        DontWait
    }

    /// <summary>
    /// Plays an animator state on the actor once (e.g. "Hurt", "KickLight", "Dazed"), then returns to idle. Visual
    /// only: no hitbox is turned on.
    /// </summary>
    [Serializable]
    public class PlayAnimationAction : ActorAction
    {
        [Tooltip("Name of the state in the actor's animator controller.")]
        [SerializeField] private string stateName = "Hurt";

        [Tooltip("Cross-fade time into the state, in seconds.")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.1f;

        [SerializeField] private AnimationWait wait = AnimationWait.UntilFinished;

        [Tooltip("Hold time when the wait is For Seconds.")]
        [SerializeField, Min(0f)] private float seconds = 1f;

        public override void Begin(ActorActionRun run)
        {
            run.Actor.ScriptedPlay(Animator.StringToHash(stateName), fadeDuration);
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return AnimationWaitUtility.IsDone(run, wait, seconds);
        }
    }

    /// <summary>Shared wait logic for the animation actions.</summary>
    public static class AnimationWaitUtility
    {
        public static bool IsDone(ActorActionRun run, AnimationWait wait, float seconds)
        {
            switch (wait)
            {
                case AnimationWait.ForSeconds:
                    if (run.Elapsed < seconds)
                    {
                        return false;
                    }

                    run.Actor.ScriptedStop();
                    return true;
                case AnimationWait.DontWait:
                    return true;
                default:
                    return !run.Actor.IsScriptedAnimationPlaying;
            }
        }
    }
}
