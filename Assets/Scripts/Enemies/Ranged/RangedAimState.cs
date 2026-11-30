using Enemies.Feedback;
using Enemies.States;
using UnityEngine;

namespace Enemies.Ranged
{
    /// <summary>
    /// Holds the wind-up pose and shows the warning plus an aim line along its lane. The enemy can't move
    /// while aiming, which gives the player the chance to hit it and cancel the throw.
    /// </summary>
    public class RangedAimState : EnemyState<RangedEnemy>
    {
        private static readonly int AimStateHash = Animator.StringToHash("Aim");

        private const float AimFadeDuration = 0.12f;

        private float elapsed;

        public RangedAimState(RangedEnemy owner) : base(owner)
        {
        }

        public override void Enter()
        {
            RangedEnemyConfig config = Owner.RangedConfig;
            elapsed = 0f;

            Owner.StopMoving();
            Owner.FaceTarget();
            Owner.PlayAnimation(AimStateHash, AimFadeDuration, config.WindUpTime);

            if (Owner.Alert != null)
            {
                Owner.Alert.Show(AlertKind.Ranged, config.AimDuration);
                Owner.Alert.ShowAimLine(Owner.GetLaunchPoint(), new Vector3(Owner.FacingDirection, 0f, 0f), config.AimLineLength);
            }
        }

        public override void Exit()
        {
            if (Owner.Alert != null)
            {
                Owner.Alert.Hide();
            }
        }

        public override void Tick(float deltaTime)
        {
            RangedEnemyConfig config = Owner.RangedConfig;
            Owner.StopMoving();
            elapsed += deltaTime;

            float progress = config.AimDuration > 0f ? elapsed / config.AimDuration : 1f;
            if (Owner.Alert != null)
            {
                Owner.Alert.SetAimProgress(progress);
            }

            if (progress >= 1f)
            {
                Machine.ChangeState(Owner.Throw);
            }
        }
    }
}
