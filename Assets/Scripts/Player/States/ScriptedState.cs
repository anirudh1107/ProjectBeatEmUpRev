using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// The player is driven by a script (a cutscene): input is ignored, hits are ignored, and the player walks to
    /// given points and plays given animations.
    /// </summary>
    public class ScriptedState : PlayerState
    {
        private const float ArriveDistance = 0.05f;
        private const float IdleFadeDuration = 0.15f;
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

        public ScriptedState(PlayerController player) : base(player)
        {
        }

        public override void Enter()
        {
            IsMoving = false;
            IsPlayingAnimation = false;
            Player.Hitbox.Deactivate();
            Player.SetWalking(false);
            Player.PlayAnimation(PlayerAnimatorIds.IdleState, IdleFadeDuration);
        }

        public override void Exit()
        {
            IsMoving = false;
            IsPlayingAnimation = false;
            Player.SetWalking(false);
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
            Player.SetWalking(false);
            StopAnimation();
        }

        public void PlayOnce(int stateHash, float fadeDuration)
        {
            IsMoving = false;
            Player.SetWalking(false);
            animationHash = stateHash;
            animationElapsed = 0f;
            IsPlayingAnimation = true;
            Player.PlayAnimation(stateHash, fadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            if (IsPlayingAnimation)
            {
                animationElapsed += deltaTime;
                if (Player.HasAnimationFinished(animationHash) || animationElapsed >= MaxAnimationTime)
                {
                    StopAnimation();
                }

                return;
            }

            if (IsMoving)
            {
                TickMove(deltaTime);
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }

        private void TickMove(float deltaTime)
        {
            Vector3 offset = moveTarget - Player.transform.position;
            offset.y = 0f;
            if (Mathf.Abs(offset.x) <= ArriveDistance && Mathf.Abs(offset.z) <= ArriveDistance)
            {
                Stop();
                return;
            }

            // Each axis moves at its own speed (like player input), and stops exactly on the target.
            float stepX = AxisDirection(offset.x) * Player.HorizontalSpeed * speedScale * deltaTime;
            float stepZ = AxisDirection(offset.z) * Player.DepthSpeed * speedScale * deltaTime;
            stepX = Mathf.Abs(stepX) > Mathf.Abs(offset.x) ? offset.x : stepX;
            stepZ = Mathf.Abs(stepZ) > Mathf.Abs(offset.z) ? offset.z : stepZ;

            Vector3 before = Player.transform.position;
            Player.Move(new Vector3(stepX, 0f, stepZ));
            Player.UpdateFacing(stepX);
            Player.SetWalking(true);

            // Blocked (a wall, or the horizontal limits): give up rather than walk on the spot forever.
            Vector3 moved = Player.transform.position - before;
            moved.y = 0f;
            stalledTime = moved.sqrMagnitude < MinStepSqr ? stalledTime + deltaTime : 0f;
            if (stalledTime >= StallTimeout)
            {
                Debug.LogWarning($"Scripted walk of '{Player.name}' is blocked short of {moveTarget}; stopping. " +
                    "Route the path around obstacles or inside the cutscene bounds.", Player);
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
            Player.PlayAnimation(PlayerAnimatorIds.IdleState, IdleFadeDuration);
        }
    }
}
