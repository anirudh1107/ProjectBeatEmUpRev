using Combat;
using UnityEngine;

namespace Enemies.States
{
    /// <summary>
    /// The enemy is driven by a script (a cutscene): no AI, hits are ignored, and it walks to given points and
    /// plays given animations. Unlike <see cref="EnemyController.MoveTowards"/>, walking faces the direction of travel
    /// and ignores spacing.
    /// </summary>
    public class EnemyScriptedState : EnemyState
    {
        private const float ArriveDistance = 0.05f;
        private const float LocomotionFadeDuration = 0.15f;
        private const float MaxAnimationTime = 5f;
        private const float StallTimeout = 0.4f;
        private const float MinStepSqr = 0.000001f;

        /// <summary>True while walking towards the move target.</summary>
        public bool IsMoving { get; private set; }

        /// <summary>True while a one-shot animation is playing.</summary>
        public bool IsPlayingAnimation { get; private set; }

        private Vector3 moveTarget;
        private float speedScale = 1f;
        private int animationHash;
        private float animationElapsed;
        private float stalledTime;

        public EnemyScriptedState(EnemyController enemy) : base(enemy)
        {
        }

        public override void Enter()
        {
            IsMoving = false;
            IsPlayingAnimation = false;
            Enemy.CancelActions();
            Enemy.SetAttackSpeed(1f);
            Enemy.StopMoving();
            Enemy.PlayLocomotion(LocomotionFadeDuration);
        }

        public override void Exit()
        {
            IsMoving = false;
            IsPlayingAnimation = false;
            Enemy.StopMoving();
        }

        public void WalkTo(Vector3 point, float scale)
        {
            moveTarget = point;
            speedScale = Mathf.Max(scale, 0.01f);
            stalledTime = 0f;
            IsMoving = true;
            StopAnimation();
        }

        /// <summary>Stops walking or any one-shot animation, and stands idle.</summary>
        public void Stop()
        {
            IsMoving = false;
            Enemy.StopMoving();
            StopAnimation();
        }

        public void PlayOnce(int stateHash, float fadeDuration)
        {
            IsMoving = false;
            animationHash = stateHash;
            animationElapsed = 0f;
            IsPlayingAnimation = true;
            Enemy.SetLocomotion(Vector3.zero);
            Enemy.PlayAnimation(stateHash, fadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            if (IsPlayingAnimation)
            {
                animationElapsed += deltaTime;
                if (Enemy.HasAnimationFinished(animationHash) || animationElapsed >= MaxAnimationTime)
                {
                    StopAnimation();
                }

                return;
            }

            if (IsMoving)
            {
                TickMove(deltaTime);
            }
            else
            {
                Enemy.StopMoving();
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }

        private void TickMove(float deltaTime)
        {
            Vector3 offset = moveTarget - Enemy.transform.position;
            offset.y = 0f;
            if (Mathf.Abs(offset.x) <= ArriveDistance && Mathf.Abs(offset.z) <= ArriveDistance)
            {
                Stop();
                return;
            }

            float speedX = AxisDirection(offset.x) * Enemy.Config.HorizontalSpeed * speedScale;
            float speedZ = AxisDirection(offset.z) * Enemy.Config.DepthSpeed * speedScale;
            float stepX = speedX * deltaTime;
            float stepZ = speedZ * deltaTime;
            stepX = Mathf.Abs(stepX) > Mathf.Abs(offset.x) ? offset.x : stepX;
            stepZ = Mathf.Abs(stepZ) > Mathf.Abs(offset.z) ? offset.z : stepZ;

            if (stepX != 0f)
            {
                Enemy.SetFacing(stepX > 0f ? 1 : -1);
            }

            Vector3 before = Enemy.transform.position;
            Enemy.Move(new Vector3(stepX, 0f, stepZ));
            Enemy.SetLocomotion(new Vector3(speedX, 0f, speedZ));

            // Blocked by the world: give up rather than walk on the spot forever.
            Vector3 moved = Enemy.transform.position - before;
            moved.y = 0f;
            stalledTime = moved.sqrMagnitude < MinStepSqr ? stalledTime + deltaTime : 0f;
            if (stalledTime >= StallTimeout)
            {
                Debug.LogWarning($"Scripted walk of '{Enemy.name}' is blocked short of {moveTarget}; stopping. " +
                    "Route the path around obstacles (props block characters).", Enemy);
                Stop();
            }
        }

        private static float AxisDirection(float offset)
        {
            return Mathf.Abs(offset) <= ArriveDistance ? 0f : Mathf.Sign(offset);
        }

        private void StopAnimation()
        {
            if (!IsPlayingAnimation)
            {
                return;
            }

            IsPlayingAnimation = false;
            Enemy.PlayLocomotion(LocomotionFadeDuration);
        }
    }
}
