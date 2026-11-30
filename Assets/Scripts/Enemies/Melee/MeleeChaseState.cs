using Enemies.States;
using UnityEngine;

namespace Enemies.Melee
{
    /// <summary>
    /// Walks into the player's lane, stopping at attack range on whichever side the enemy is on.
    /// Once in range it pauses briefly, then starts the attack warning when its cooldown allows.
    /// </summary>
    public class MeleeChaseState : EnemyState<MeleeEnemy>
    {
        private float thinkTimer;

        public MeleeChaseState(MeleeEnemy owner) : base(owner)
        {
        }

        public override void Enter()
        {
            thinkTimer = Owner.MeleeConfig.RandomThinkPause();
        }

        public override void Tick(float deltaTime)
        {
            Transform target = Owner.Target;
            if (target == null)
            {
                Owner.StopMoving();
                return;
            }

            MeleeEnemyConfig config = Owner.MeleeConfig;
            Vector3 position = Owner.transform.position;
            float distanceX = Mathf.Abs(target.position.x - position.x);
            float distanceZ = Mathf.Abs(target.position.z - position.z);
            bool inRange = distanceX <= config.AttackRange + config.ArriveDistance && distanceZ <= config.LaneTolerance;

            if (inRange)
            {
                Owner.StopMoving();
                Owner.FaceTarget();

                thinkTimer -= deltaTime;
                if (thinkTimer <= 0f && Time.time >= Owner.NextAttackTime)
                {
                    Machine.ChangeState(Owner.Telegraph);
                }

                return;
            }

            Vector3 goal = new Vector3(target.position.x + Owner.SideOfTarget * config.AttackRange, position.y, target.position.z);
            Owner.MoveTowards(goal, deltaTime);
        }
    }
}
