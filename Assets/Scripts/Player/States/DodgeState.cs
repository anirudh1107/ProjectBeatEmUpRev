using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Quick dash in the held direction (or backwards when no direction is held).
    /// The player can't be hit by any attack while dodging.
    /// </summary>
    public class DodgeState : PlayerState
    {
        private const float DodgeFadeDuration = 0.05f;

        private Vector3 direction;
        private float elapsed;
        private float travelled;
        private float readyTime;

        public DodgeState(PlayerController player) : base(player)
        {
        }

        /// <summary>False while the dodge is cooling down.</summary>
        public bool IsReady => Time.time >= readyTime;

        public override void Enter()
        {
            Vector2 input = Player.MoveDirection;
            if (input == Vector2.zero)
            {
                input = new Vector2(-Player.FacingDirection, 0f);
            }

            input.Normalize();
            direction = new Vector3(input.x, 0f, input.y * Player.Config.DodgeDepthScale);
            elapsed = 0f;
            travelled = 0f;

            Player.PlayAnimation(PlayerAnimatorIds.DodgeState, DodgeFadeDuration);
        }

        public override void Exit()
        {
            readyTime = Time.time + Player.Config.DodgeCooldown;
        }

        public override void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            float t = Mathf.Clamp01(elapsed / Player.Config.DodgeDuration);
            float eased = 1f - (1f - t) * (1f - t);
            float distance = eased * Player.Config.DodgeDistance;

            Player.Move(direction * (distance - travelled));
            travelled = distance;

            if (t >= 1f)
            {
                Machine.ChangeState(Player.Locomotion);
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Dodged;
        }
    }
}
