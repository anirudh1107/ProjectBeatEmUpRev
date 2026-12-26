using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Hold-to-guard. Hits from the front deal reduced damage. A hit that lands within the perfect
    /// defend window after the guard went up is perfectly defended and deals no damage.
    /// Hits from behind go through the guard.
    /// </summary>
    public class DefendState : PlayerState
    {
        private const float GuardFadeDuration = 0.08f;
        private const float ReactionFadeDuration = 0.03f;
        private const float PushbackDuration = 0.1f;

        private float guardStartTime;
        private bool released;
        private float pushbackRemaining;
        private int pushbackDirection;

        public DefendState(PlayerController player) : base(player)
        {
        }

        public override void Enter()
        {
            guardStartTime = Time.time;
            released = !Player.InputBehavior.IsActionEastHeld;
            pushbackRemaining = 0f;

            Player.PlayAnimation(PlayerAnimatorIds.DefendState, GuardFadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            ApplyPushback(deltaTime);

            if (released && Time.time - guardStartTime >= Player.Config.MinimumGuardTime)
            {
                Machine.ChangeState(Player.Locomotion);
            }
        }

        public override void OnDefendPressed()
        {
            released = false;
        }

        public override void OnDefendReleased()
        {
            released = true;
        }

        public override void OnCrouchOrDodgePressed() => TryStartCrouchOrDodge();

        public override HitResult HandleHit(in HitInfo hit)
        {
            if (!hit.IsFrom(Player.transform, Player.FacingDirection))
            {
                return TakeFullHit(hit);
            }

            if (Time.time - guardStartTime <= Player.Config.PerfectDefendWindow)
            {
                Player.PlayAnimation(PlayerAnimatorIds.PerfectDefendState, ReactionFadeDuration);
                return HitResult.PerfectBlocked;
            }

            Player.Defeated.Setup(hit);
            Player.Health.TakeDamage(hit.Damage * Player.Config.BlockDamageMultiplier);
            if (Player.Health.IsDead)
            {
                // Blocked chip damage finished the player off: the defeated state has taken over.
                return HitResult.Blocked;
            }

            Player.PlayAnimation(PlayerAnimatorIds.DefendHitState, ReactionFadeDuration);
            pushbackRemaining = Player.Config.BlockPushback;
            pushbackDirection = hit.KnockbackDirection;
            return HitResult.Blocked;
        }

        private void ApplyPushback(float deltaTime)
        {
            if (pushbackRemaining <= 0f)
            {
                return;
            }

            float speed = Player.Config.BlockPushback / PushbackDuration;
            float step = Mathf.Min(pushbackRemaining, speed * deltaTime);
            pushbackRemaining -= step;
            Player.Move(new Vector3(pushbackDirection * step, 0f, 0f));
        }
    }
}
