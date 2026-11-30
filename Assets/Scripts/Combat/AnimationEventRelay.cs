using UnityEngine;
using UnityEngine.Events;

namespace Combat
{
    /// <summary>
    /// Lives on the model with the Animator so animation events have a receiver, then re-raises
    /// them as events for the character's logic on the root object.
    /// Each event carries the short name hash of the animator state that fired it, so listeners can
    /// ignore events from a clip that is still fading out after a cross-fade.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AnimationEventRelay : MonoBehaviour
    {
        /// <summary>Start of the attack's active frames.</summary>
        public event UnityAction<int> HitboxOnRaised;

        /// <summary>End of the attack's active frames.</summary>
        public event UnityAction<int> HitboxOffRaised;

        /// <summary>From here the next combo input may cancel the rest of the attack.</summary>
        public event UnityAction<int> ComboWindowRaised;

        /// <summary>The action is finished and the character may return to locomotion.</summary>
        public event UnityAction<int> ActionEndRaised;

        /// <summary>The thrown object leaves the hand.</summary>
        public event UnityAction<int> ProjectileReleaseRaised;

        // Called by animation events (function names must match the clip events).
        public void ProjectileRelease(AnimationEvent animationEvent) => ProjectileReleaseRaised?.Invoke(GetStateHash(animationEvent));

        public void HitboxOn(AnimationEvent animationEvent) => HitboxOnRaised?.Invoke(GetStateHash(animationEvent));

        public void HitboxOff(AnimationEvent animationEvent) => HitboxOffRaised?.Invoke(GetStateHash(animationEvent));

        public void ComboWindow(AnimationEvent animationEvent) => ComboWindowRaised?.Invoke(GetStateHash(animationEvent));

        public void ActionEnd(AnimationEvent animationEvent) => ActionEndRaised?.Invoke(GetStateHash(animationEvent));

        private static int GetStateHash(AnimationEvent animationEvent)
        {
            return animationEvent.isFiredByAnimator ? animationEvent.animatorStateInfo.shortNameHash : 0;
        }
    }
}
