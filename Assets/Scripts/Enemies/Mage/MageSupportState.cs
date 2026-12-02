using Core;
using Enemies.States;
using UnityEngine;

namespace Enemies.Mage
{
    /// <summary>
    /// Keeps away from the player while supporting allies. Without a shielded ally it walks into casting range of
    /// the nearest one and starts a cast; with one it stays behind that ally, on the side away from the player.
    /// </summary>
    public class MageSupportState : EnemyState<MageEnemy>
    {
        public MageSupportState(MageEnemy owner) : base(owner)
        {
        }

        public override void Tick(float deltaTime)
        {
            Transform target = Owner.Target;
            MageEnemyConfig config = Owner.MageConfig;
            Vector3 position = Owner.transform.position;

            EnemyController ward = Owner.Ward;
            EnemyController candidate = ward == null ? Owner.FindWardCandidate() : null;
            EnemyController ally = ward != null ? ward : candidate;

            // Stand behind the ally (away from the player), or just keep away from the player.
            int away = target != null ? Owner.SideOfTarget : 1;
            float goalX;
            float goalZ;
            if (ally != null)
            {
                Vector3 allyPosition = ally.transform.position;
                int allyAway = target != null && allyPosition.x < target.position.x ? -1 : 1;
                goalX = allyPosition.x + allyAway * config.WardOffset;
                goalZ = allyPosition.z;
            }
            else
            {
                goalX = target != null ? target.position.x + away * (config.FleeDistance + config.WardOffset) : position.x;
                goalZ = position.z;
            }

            // Never closer to the player than the flee distance.
            if (target != null)
            {
                float fromPlayer = goalX - target.position.x;
                if (Mathf.Abs(fromPlayer) < config.FleeDistance)
                {
                    int side = Mathf.Abs(fromPlayer) > 0.01f ? (fromPlayer > 0f ? 1 : -1) : away;
                    goalX = target.position.x + side * config.FleeDistance;
                }
            }

            Vector2 depthRange = config.FloorDepthRange;
            goalZ = Mathf.Clamp(goalZ, depthRange.x, depthRange.y);

            bool hasView = CameraViewUtility.TryGetVisibleXRange(Camera.main, position.z, out float viewMinX, out float viewMaxX);
            if (hasView)
            {
                goalX = Mathf.Clamp(goalX, viewMinX + config.ScreenMargin, viewMaxX - config.ScreenMargin);
            }

            Owner.MoveTowards(new Vector3(goalX, Owner.GroundY, goalZ) + Owner.GetSeparationOffset(), deltaTime);

            if (candidate == null || Time.time < Owner.NextCastTime)
            {
                return;
            }

            bool inRange = (candidate.transform.position - position).magnitude <= config.CastRange;
            bool onScreen = !hasView
                || (position.x >= viewMinX + config.ScreenMargin * 0.5f && position.x <= viewMaxX - config.ScreenMargin * 0.5f);
            if (inRange && onScreen)
            {
                Owner.Cast.Setup(candidate);
                Machine.ChangeState(Owner.Cast);
            }
        }
    }
}
