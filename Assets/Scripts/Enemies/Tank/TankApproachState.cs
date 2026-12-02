using Core;
using Enemies.States;
using UnityEngine;

namespace Enemies.Tank
{
    /// <summary>
    /// Walks to a spot in the player's lane at the charge distance, staying on screen. Starts the wind-up once
    /// lined up, at a good distance and off cooldown.
    /// </summary>
    public class TankApproachState : EnemyState<TankEnemy>
    {
        public TankApproachState(TankEnemy owner) : base(owner)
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

            TankEnemyConfig config = Owner.TankConfig;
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
            bool onScreen = !hasView
                || (position.x >= viewMinX + config.ScreenMargin * 0.5f && position.x <= viewMaxX - config.ScreenMargin * 0.5f);
            bool canCharge = distanceZ <= config.AlignTolerance
                && distanceX >= config.MinChargeStartDistance
                && distanceX <= config.MaxChargeStartDistance
                && onScreen;

            if (canCharge && Time.time >= Owner.NextChargeTime)
            {
                Machine.ChangeState(Owner.WindUp);
            }
        }
    }
}
