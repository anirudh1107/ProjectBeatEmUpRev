using Combat;
using UnityEngine;

namespace Enemies.States
{
    /// <summary>
    /// Knocked into the air by a knockout (or fatal) hit: flies along an arc, lies on the floor, then gets up.
    /// The enemy can't be hit while launched or down. If its health is gone it dies instead of getting up.
    /// </summary>
    public class EnemyLaunchedState : EnemyState
    {
        private static readonly int KnockedDownStateHash = Animator.StringToHash("KnockedDown");

        private const float FadeDuration = 0.05f;
        private const float GetUpFadeDuration = 0.4f;

        private enum Phase
        {
            Airborne,
            Down,
            GettingUp
        }

        private Vector3 launchVelocity;
        private Vector3 velocity;
        private Phase phase;
        private float timer;

        public EnemyLaunchedState(EnemyController enemy) : base(enemy)
        {
        }

        public void Setup(in HitInfo hit)
        {
            EnemyConfig config = Enemy.Config;
            float height = Mathf.Max(hit.Attack.LaunchHeight, config.MinimumLaunchHeight);
            float verticalSpeed = Mathf.Sqrt(2f * config.Gravity * height);
            float airTime = 2f * verticalSpeed / config.Gravity;
            float horizontalSpeed = hit.KnockbackDirection * hit.Attack.KnockbackDistance / airTime;
            launchVelocity = new Vector3(horizontalSpeed, verticalSpeed, 0f);
        }

        public override void Enter()
        {
            velocity = launchVelocity;
            phase = Phase.Airborne;
            Enemy.StopMoving();
            Enemy.PlayAnimation(KnockedDownStateHash, FadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            switch (phase)
            {
                case Phase.Airborne:
                    TickAirborne(deltaTime);
                    break;
                case Phase.Down:
                    timer -= deltaTime;
                    if (timer <= 0f)
                    {
                        if (Enemy.Health.IsDead)
                        {
                            Machine.ChangeState(Enemy.DeadState);
                            return;
                        }

                        phase = Phase.GettingUp;
                        timer = Enemy.Config.GetUpDuration;
                        Enemy.PlayLocomotion(GetUpFadeDuration);
                    }

                    break;
                case Phase.GettingUp:
                    timer -= deltaTime;
                    if (timer <= 0f)
                    {
                        Machine.ChangeState(Enemy.DefaultState);
                    }

                    break;
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }

        private void TickAirborne(float deltaTime)
        {
            velocity.y -= Enemy.Config.Gravity * deltaTime;
            Enemy.Move(velocity * deltaTime);

            Vector3 position = Enemy.transform.position;
            if (velocity.y < 0f && (Enemy.IsGrounded || position.y <= Enemy.GroundY + 0.01f))
            {
                if (position.y < Enemy.GroundY)
                {
                    position.y = Enemy.GroundY;
                    Enemy.transform.position = position;
                }

                phase = Phase.Down;
                timer = Enemy.Config.DownDuration;
            }
        }
    }
}
