using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>Idle and walking: 8-way movement on the X/Z plane. Every action starts from here.</summary>
    public class LocomotionState : PlayerState
    {
        private const float IdleFadeDuration = 0.15f;

        private bool hasEnteredBefore;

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
        }

        public override void Exit()
        {
            Player.SetWalking(false);
        }

        public override void Tick(float deltaTime)
        {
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

        public override void OnDodge() => TryStartDodge();

        public override void OnSpecial() => TryStartSpecial();
    }
}
