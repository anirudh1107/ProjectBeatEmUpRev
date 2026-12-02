using Combat;
using Enemies.States;
using UnityEngine;

namespace Enemies.Tank
{
    /// <summary>
    /// Heavy charger with lots of health. Lines up in the player's lane at a distance, braces behind a warning line,
    /// then rushes straight along the lane. A hit knocks the player back; a dodged charge that runs into a knockback
    /// prop or the edge of the zone leaves the tank dazed and open to a beating.
    /// </summary>
    public class TankEnemy : EnemyController
    {
        [SerializeField] private TankEnemyConfig config;

        public override EnemyConfig Config => config;

        public TankEnemyConfig TankConfig => config;

        public TankApproachState Approach { get; private set; }

        public TankWindUpState WindUp { get; private set; }

        public TankChargeState Charge { get; private set; }

        public TankRecoverState Recover { get; private set; }

        public override EnemyState DefaultState => Approach;

        /// <summary>Time after which the next wind-up may start.</summary>
        public float NextChargeTime { get; set; }

        /// <summary>Number of charges that ended in a daze (prop, zone edge or perfect defend).</summary>
        public int DazeCount { get; private set; }

        protected override void CreateStates()
        {
            Approach = new TankApproachState(this);
            WindUp = new TankWindUpState(this);
            Charge = new TankChargeState(this);
            Recover = new TankRecoverState(this);
        }

        /// <summary>Ends the current charge in a daze.</summary>
        public void Daze(float duration)
        {
            DazeCount++;
            NextChargeTime = Time.time + duration + config.ChargeCooldown;
            DazedState.Setup(duration);
            StateMachine.ChangeState(DazedState);
        }

        protected override void OnTargetHit(IDamageable target, HitResult result)
        {
            if (StateMachine.CurrentState != Charge)
            {
                return;
            }

            switch (result)
            {
                case HitResult.PerfectBlocked:
                    Daze(config.PerfectDefendDazeDuration);
                    break;
                case HitResult.Hit:
                case HitResult.Blocked:
                    Charge.Connect();
                    break;
            }
        }
    }
}
