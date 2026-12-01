using Combat;

namespace Enemies.States
{
    /// <summary>The enemy is defeated: the body lies still, blinks, then is removed.</summary>
    public class EnemyDeadState : EnemyState
    {
        private const float BlinkInterval = 0.08f;

        private float timer;
        private float blinkTimer;
        private bool visible;

        public EnemyDeadState(EnemyController enemy) : base(enemy)
        {
        }

        public override void Enter()
        {
            timer = Enemy.Config.CorpseDuration;
            blinkTimer = BlinkInterval;
            visible = true;

            Enemy.CancelActions();
            Enemy.SetHurtboxEnabled(false);
            Enemy.SetCollisionEnabled(false);

            // Normally dropped on landing; this covers deaths that skip the launch.
            Enemy.SpawnDeathDrop();
        }

        public override void Tick(float deltaTime)
        {
            timer -= deltaTime;

            if (timer <= Enemy.Config.BlinkDuration)
            {
                blinkTimer -= deltaTime;
                if (blinkTimer <= 0f)
                {
                    blinkTimer = BlinkInterval;
                    visible = !visible;
                    Enemy.SetVisible(visible);
                }
            }

            if (timer <= 0f)
            {
                Enemy.Despawn();
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }
    }
}
