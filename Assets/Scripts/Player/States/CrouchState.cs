using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Hold-to-crouch on the South button (when <see cref="Player.Combat.PlayerCombatConfig.CrouchReplacesDodge"/> is
    /// on). The hurtbox is lowered so punches and thrown bottles pass over; kicks still hit, for extra damage. The
    /// player can turn but not walk, and isn't invincible. Punch, kick, guard and special stand up into that action.
    /// </summary>
    public class CrouchState : PlayerState
    {
        private const float CrouchFadeDuration = 0.08f;

        public CrouchState(PlayerController player) : base(player)
        {
        }

        public override void Enter()
        {
            Player.SetWalking(false);
            Player.SetCrouching(true);
            Player.PlayAnimation(PlayerAnimatorIds.CrouchState, CrouchFadeDuration);
        }

        public override void Exit()
        {
            Player.SetCrouching(false);
        }

        public override void Tick(float deltaTime)
        {
            Player.UpdateFacing(Player.MoveDirection.x);
        }

        public override void OnCrouchOrDodgeReleased()
        {
            Machine.ChangeState(Player.Locomotion);
        }

        public override void OnPunch() => StartAttack(AttackType.Punch);

        public override void OnKick() => StartAttack(AttackType.Kick);

        public override void OnDefendPressed() => StartDefend();

        public override void OnSpecial() => TryStartSpecial();

        /// <summary>Anything that reaches the lowered hurtbox lands in full; kicks deal extra damage.</summary>
        public override HitResult HandleHit(in HitInfo hit)
        {
            float multiplier = hit.Attack.IsKick ? Player.Config.CrouchKickDamageMultiplier : 1f;
            return TakeFullHit(hit, multiplier);
        }
    }
}
