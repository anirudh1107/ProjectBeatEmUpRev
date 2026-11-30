using Combat;
using UnityEngine;

namespace Enemies.States
{
    /// <summary>Flinch from a normal hit: plays the hurt reaction and slides back, then returns to the default state.</summary>
    public class EnemyHurtState : EnemyState
    {
        private static readonly int HurtStateHash = Animator.StringToHash("Hurt");

        private const float FadeDuration = 0.03f;

        private float stunDuration;
        private float slideDistance;
        private int slideDirection;
        private float slideRemaining;
        private float elapsed;

        public EnemyHurtState(EnemyController enemy) : base(enemy)
        {
        }

        public void Setup(in HitInfo hit)
        {
            stunDuration = hit.Attack.HitStunDuration;
            slideDistance = hit.Attack.KnockbackDistance;
            slideDirection = hit.KnockbackDirection;
        }

        public override void Enter()
        {
            elapsed = 0f;
            slideRemaining = slideDistance;
            Enemy.StopMoving();
            Enemy.PlayAnimation(HurtStateHash, FadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            elapsed += deltaTime;

            if (slideRemaining > 0f)
            {
                float speed = slideDistance / Enemy.Config.HurtSlideDuration;
                float step = Mathf.Min(slideRemaining, speed * deltaTime);
                slideRemaining -= step;
                Enemy.Move(new Vector3(slideDirection * step, 0f, 0f));
            }

            if (elapsed >= stunDuration)
            {
                Enemy.PlayLocomotion(0.1f);
                Machine.ChangeState(Enemy.DefaultState);
            }
        }
    }
}
