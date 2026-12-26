using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Idle and walking: 8-way movement on the X/Z plane. Every action starts from here. Coming back here with the
    /// crouch button still held (after an attack, a hit or a guard) goes straight back into the crouch.
    /// </summary>
    public class LocomotionState : PlayerState
    {
        private const float IdleFadeDuration = 0.15f;

        private bool hasEnteredBefore;
        private bool checkHeldCrouch;

        public LocomotionState(PlayerController player) : base(player)
        {
        }

        public override void Enter()
        {
            // The animator already starts in Idle, so only cross-fade when returning from another state.
            if (hasEnteredBefore)
            {
                Player.PlayAnimation(PlayerAnimatorIds.IdleState, IdleFadeDuration);
            }

            hasEnteredBefore = true;
            checkHeldCrouch = true;
        }

        public override void Exit()
        {
            Player.SetWalking(false);
        }

        public override void Tick(float deltaTime)
        {
            if (checkHeldCrouch)
            {
                checkHeldCrouch = false;
                if (Player.Config.CrouchReplacesDodge && Player.InputBehavior.IsActionSouthHeld)
                {
                    Machine.ChangeState(Player.Crouch);
                    return;
                }
            }

            Vector2 direction = Player.MoveDirection;
            Vector3 velocity = new Vector3(direction.x * Player.HorizontalSpeed, 0f, direction.y * Player.DepthSpeed);

            if (velocity != Vector3.zero)
            {
                Player.Move(velocity * deltaTime);
            }

            Player.UpdateFacing(direction.x);
            Player.SetWalking(Player.IsMoving);
        }

        public override void OnPunch() => StartAttack(AttackType.Punch);

        public override void OnKick() => StartAttack(AttackType.Kick);

        public override void OnDefendPressed() => StartDefend();

        public override void OnCrouchOrDodgePressed() => TryStartCrouchOrDodge();

        public override void OnSpecial() => TryStartSpecial();
    }
}
