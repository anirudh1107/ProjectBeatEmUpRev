using Enemies.States;
using UnityEngine;

namespace Enemies.Tank
{
    /// <summary>Stands still for a moment after a charge (open to attack), then goes back to lining up.</summary>
    public class TankRecoverState : EnemyState<TankEnemy>
    {
        private float timer;

        public TankRecoverState(TankEnemy owner) : base(owner)
        {
        }

        public override void Enter()
        {
            timer = Owner.TankConfig.RecoverDuration;
            Owner.NextChargeTime = Time.time + timer + Owner.TankConfig.ChargeCooldown;
            Owner.StopMoving();
            Owner.PlayLocomotion(0.15f);
        }

        public override void Tick(float deltaTime)
        {
            Owner.StopMoving();
            Owner.ApplySpacing(deltaTime);
            timer -= deltaTime;

            if (timer <= 0f)
            {
                Machine.ChangeState(Owner.Approach);
            }
        }
    }
}
