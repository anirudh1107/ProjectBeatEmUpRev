using Core;
using Enemies.States;
using UnityEngine;

namespace Enemies.Ranged
{
    /// <summary>
    /// Moves to a spot in the player's lane at the preferred distance (backing away if the player is too close),
    /// staying on screen. Starts aiming once lined up, in range and off cooldown.
    /// </summary>
    public class RangedRepositionState : EnemyState<RangedEnemy>
    {
        public RangedRepositionState(RangedEnemy owner) : base(owner)
        {
        }

        public override void Tick(float deltaTime)
        {
            Transform target = Owner.Target;
            if (target == null)
            {
                Owner.StopMoving();
                return;
            }

            RangedEnemyConfig config = Owner.RangedConfig;
            Vector3 position = Owner.transform.position;
            Vector2 depthRange = config.FloorDepthRange;

            float goalX = target.position.x + Owner.SideOfTarget * config.PreferredDistance;
            float goalZ = Mathf.Clamp(target.position.z, depthRange.x, depthRange.y);

            bool hasView = CameraViewUtility.TryGetVisibleXRange(Camera.main, position.z, out float viewMinX, out float viewMaxX);
            if (hasView)
            {
                goalX = Mathf.Clamp(goalX, viewMinX + config.ScreenMargin, viewMaxX - config.ScreenMargin);
            }

            Owner.MoveTowards(new Vector3(goalX, Owner.GroundY, goalZ) + Owner.GetSeparationOffset(), deltaTime);

            float distanceX = Owner.DistanceToTargetX;
            float distanceZ = Mathf.Abs(target.position.z - position.z);
            bool onScreen = !hasView || (position.x >= viewMinX + config.ScreenMargin * 0.5f && position.x <= viewMaxX - config.ScreenMargin * 0.5f);
            bool canThrow = distanceZ <= config.AlignTolerance
                && distanceX >= config.MinDistance
                && distanceX <= config.MaxThrowDistance
                && onScreen;

            if (canThrow && Time.time >= Owner.NextThrowTime)
            {
                Machine.ChangeState(Owner.Aim);
            }
        }
    }
}
