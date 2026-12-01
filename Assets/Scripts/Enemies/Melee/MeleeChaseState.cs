using Enemies.States;
using UnityEngine;

namespace Enemies.Melee
{
    /// <summary>
    /// Walks into the player's lane, stopping at attack range on its chosen side of the player.
    /// Once in range (and not crowded) it pauses briefly, then starts the attack warning when its cooldown allows.
    /// When one side of the player is busier than the other, the farthest enemy on the busy side flanks to the
    /// other side, stepping out of the lane while it passes the player.
    /// </summary>
    public class MeleeChaseState : EnemyState<MeleeEnemy>
    {
        private const float MinSideRethink = 0.8f;
        private const float MaxSideRethink = 1.2f;
        private const float EngageMargin = 1.5f;
        private const float EngageDepth = 1.5f;
        private const float DetourDepth = 0.9f;

        private float thinkTimer;
        private float sideTimer;
        private int side;

        public MeleeChaseState(MeleeEnemy owner) : base(owner)
        {
        }

        public override void Enter()
        {
            thinkTimer = Owner.MeleeConfig.RandomThinkPause();
            side = Owner.SideOfTarget;
            sideTimer = 0f;
        }

        public override void Tick(float deltaTime)
        {
            Transform target = Owner.Target;
            if (target == null)
            {
                Owner.StopMoving();
                return;
            }

            sideTimer -= deltaTime;
            if (sideTimer <= 0f)
            {
                side = ChooseSide(target);
                sideTimer = Random.Range(MinSideRethink, MaxSideRethink);
            }

            MeleeEnemyConfig config = Owner.MeleeConfig;
            Vector3 position = Owner.transform.position;
            float distanceX = Mathf.Abs(target.position.x - position.x);
            float distanceZ = Mathf.Abs(target.position.z - position.z);
            bool onChosenSide = Owner.SideOfTarget == side;
            bool inRange = distanceX <= config.AttackRange + config.ArriveDistance && distanceZ <= config.LaneTolerance;

            // A crowded enemy makes room first (the spacing shifts its goal), so enemies don't attack from one spot.
            if (inRange && onChosenSide && !Owner.IsCrowded)
            {
                Owner.StopMoving();
                Owner.ApplySpacing(deltaTime);
                Owner.FaceTarget();

                thinkTimer -= deltaTime;
                if (thinkTimer <= 0f && Time.time >= Owner.NextAttackTime)
                {
                    Machine.ChangeState(Owner.Telegraph);
                }

                return;
            }

            Vector3 goal = new Vector3(target.position.x + side * config.AttackRange, Owner.GroundY, target.position.z);
            if (!onChosenSide)
            {
                // Flanking: pass the player off the lane instead of walking through them.
                float detour = position.z >= target.position.z ? 1f : -1f;
                goal.z = target.position.z + detour * DetourDepth;
            }

            Owner.MoveTowards(goal + Owner.GetSeparationOffset(), deltaTime);
        }

        /// <summary>
        /// Keeps the current side unless it holds more engaged melee enemies than the other side and this enemy is
        /// the farthest of them from the player; then it switches, so enemies spread around the player.
        /// </summary>
        private int ChooseSide(Transform target)
        {
            int current = Owner.SideOfTarget;
            int sameSide = 0;
            int otherSide = 0;
            bool someoneFarther = false;
            float myDistance = Mathf.Abs(Owner.transform.position.x - target.position.x);

            foreach (EnemyController other in EnemyController.Active)
            {
                if (other == Owner || !(other is MeleeEnemy) || other.Health.IsDead
                    || other.StateMachine.CurrentState == other.LaunchedState)
                {
                    continue;
                }

                Vector3 offset = other.transform.position - target.position;
                if (Mathf.Abs(offset.x) > Owner.MeleeConfig.AttackRange + EngageMargin || Mathf.Abs(offset.z) > EngageDepth)
                {
                    continue;
                }

                if ((offset.x >= 0f ? 1 : -1) == current)
                {
                    sameSide++;
                    someoneFarther |= Mathf.Abs(offset.x) > myDistance;
                }
                else
                {
                    otherSide++;
                }
            }

            // With this enemy counted, its side holds sameSide + 1; switching helps only if that beats otherSide + 1.
            return sameSide > otherSide && !someoneFarther ? -current : current;
        }
    }
}
