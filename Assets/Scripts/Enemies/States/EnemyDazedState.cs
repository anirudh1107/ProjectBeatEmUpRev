using Combat;
using UnityEngine;

namespace Enemies.States
{
    /// <summary>
    /// Dazed after the player perfectly defended its attack: stars circle its head and it can't act.
    /// Normal hits make it flinch without ending the daze; knockout or fatal hits launch it.
    /// </summary>
    public class EnemyDazedState : EnemyState
    {
        private static readonly int DazedStateHash = Animator.StringToHash("Dazed");
        private static readonly int HurtStateHash = Animator.StringToHash("Hurt");

        private const float FadeDuration = 0.1f;
        private const float FlinchDuration = 0.25f;

        private float duration;
        private float timer;
        private float flinchTimer;

        public EnemyDazedState(EnemyController enemy) : base(enemy)
        {
        }

        public void Setup(float dazeDuration)
        {
            duration = dazeDuration;
        }

        public override void Enter()
        {
            timer = duration;
            flinchTimer = 0f;

            Enemy.CancelActions();
            Enemy.StopMoving();
            Enemy.PlayAnimation(DazedStateHash, FadeDuration);

            if (Enemy.DazedEffect != null)
            {
                Enemy.DazedEffect.Play();
            }
        }

        public override void Exit()
        {
            if (Enemy.DazedEffect != null)
            {
                Enemy.DazedEffect.Stop();
            }
        }

        public override void Tick(float deltaTime)
        {
            timer -= deltaTime;

            if (flinchTimer > 0f)
            {
                flinchTimer -= deltaTime;
                if (flinchTimer <= 0f)
                {
                    Enemy.PlayAnimation(DazedStateHash, FadeDuration);
                }
            }

            if (timer <= 0f)
            {
                Enemy.PlayLocomotion(0.2f);
                Machine.ChangeState(Enemy.DefaultState);
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            if (hit.IsKnockout || hit.Damage >= Enemy.Health.Current)
            {
                return Enemy.TakeFullHit(hit);
            }

            Enemy.Health.TakeDamage(hit.Damage);
            Enemy.PlayAnimation(HurtStateHash, 0.03f);
            flinchTimer = FlinchDuration;
            return HitResult.Hit;
        }
    }
}
