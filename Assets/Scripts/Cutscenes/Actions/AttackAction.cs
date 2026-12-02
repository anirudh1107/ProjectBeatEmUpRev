using System;
using Combat;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>
    /// Plays an attack's animation on the actor (from its <see cref="AttackData"/>), then returns to idle. Staged
    /// only: the hitbox stays off, so nobody is hurt. Pair it with a signal and a "Hurt" animation on the target.
    /// </summary>
    [Serializable]
    public class AttackAction : ActorAction
    {
        [Tooltip("Attack whose animation plays. It must belong to this actor's animator.")]
        [SerializeField] private AttackData attack;

        [Tooltip("Cross-fade time into the attack, in seconds.")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.05f;

        [SerializeField] private AnimationWait wait = AnimationWait.UntilFinished;

        [Tooltip("Hold time when the wait is For Seconds.")]
        [SerializeField, Min(0f)] private float seconds = 0.5f;

        public override void Begin(ActorActionRun run)
        {
            if (attack == null)
            {
                Debug.LogWarning($"Attack action on '{run.ActorId}' has no attack assigned.");
                return;
            }

            run.Actor.ScriptedPlay(Animator.StringToHash(attack.AnimatorStateName), fadeDuration);
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return attack == null || AnimationWaitUtility.IsDone(run, wait, seconds);
        }
    }
}
