using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// The player's health reached zero: the heavy hurt reaction plays and holds (there is no death clip yet), the
    /// body slides back from the final hit, and input and hits are ignored. There is no way out of this state.
    /// </summary>
    public class DefeatedState : PlayerState
    {
        private const float FadeDuration = 0.05f;
        private const float KnockbackDuration = 0.2f;

        private float knockbackDistance;
        private int knockbackDirection;
        private float knockbackRemaining;
        private float knockbackSpeed;

        public DefeatedState(PlayerController player) : base(player)
        {
        }

        /// <summary>Remembers the hit that may defeat the player, so the body is knocked back the right way.</summary>
        public void Setup(in HitInfo hit)
        {
            knockbackDistance = hit.Attack != null ? hit.Attack.KnockbackDistance : 0f;
            knockbackDirection = hit.KnockbackDirection;
        }

        public override void Enter()
        {
            Player.Hitbox.Deactivate();
            Player.SetWalking(false);
            Player.Combo.Reset();
            Player.PlayAnimation(PlayerAnimatorIds.HurtHeavyState, FadeDuration);

            knockbackRemaining = knockbackDistance;
            knockbackSpeed = knockbackDistance / KnockbackDuration;
            knockbackDistance = 0f;
        }

        public override void Tick(float deltaTime)
        {
            if (knockbackRemaining <= 0f)
            {
                return;
            }

            float step = Mathf.Min(knockbackRemaining, knockbackSpeed * deltaTime);
            knockbackRemaining -= step;
            Player.Move(new Vector3(knockbackDirection * step, 0f, 0f));
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }
    }
}
