using Enemies.States;
using UnityEngine;

namespace Enemies.Ranged
{
    /// <summary>Plays the throw from the wind-up pose; the clip's ProjectileRelease event launches the bottle.</summary>
    public class RangedThrowState : EnemyState<RangedEnemy>
    {
        private static readonly int ThrowStateHash = Animator.StringToHash("Throw");

        private const float ThrowFadeDuration = 0.05f;
        private const float SafetyTimeout = 3f;

        private bool released;
        private float elapsed;

        public RangedThrowState(RangedEnemy owner) : base(owner)
        {
        }

        public override void Enter()
        {
            released = false;
            elapsed = 0f;
            Owner.StopMoving();
            Owner.PlayAnimation(ThrowStateHash, ThrowFadeDuration, Owner.RangedConfig.WindUpTime);
        }

        public override void Tick(float deltaTime)
        {
            Owner.StopMoving();
            elapsed += deltaTime;

            // Safety net in case an event is missing from the clip.
            if (elapsed > SafetyTimeout || Owner.HasAnimationFinished(ThrowStateHash))
            {
                Finish();
            }
        }

        public override void OnProjectileRelease(int stateHash)
        {
            if (stateHash != ThrowStateHash || released)
            {
                return;
            }

            released = true;
            Owner.LaunchProjectile();
        }

        public override void OnActionEnd(int stateHash)
        {
            if (stateHash == ThrowStateHash)
            {
                Finish();
            }
        }

        private void Finish()
        {
            Owner.NextThrowTime = Time.time + Owner.RangedConfig.ThrowCooldown;
            Owner.PlayLocomotion(0.15f);
            Machine.ChangeState(Owner.Reposition);
        }
    }
}
