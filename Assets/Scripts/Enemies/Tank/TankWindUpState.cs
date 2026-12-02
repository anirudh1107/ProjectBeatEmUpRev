using Enemies.Feedback;
using Enemies.States;
using UnityEngine;

namespace Enemies.Tank
{
    /// <summary>
    /// Braces facing the player behind a warning line along the lane, then charges. The direction is locked when
    /// the wind-up starts, so the player can step out of the lane or get ready to dodge.
    /// </summary>
    public class TankWindUpState : EnemyState<TankEnemy>
    {
        private static readonly int WindUpStateHash = Animator.StringToHash("ChargeWindUp");

        private const float FadeDuration = 0.12f;

        private float elapsed;

        public TankWindUpState(TankEnemy owner) : base(owner)
        {
        }

        public override bool IsAttacking => true;

        public override void Enter()
        {
            TankEnemyConfig config = Owner.TankConfig;
            elapsed = 0f;

            Owner.StopMoving();
            Owner.FaceTarget();
            Owner.PlayAnimation(WindUpStateHash, FadeDuration);

            if (Owner.Alert != null)
            {
                Vector3 position = Owner.transform.position;
                Vector3 origin = new Vector3(position.x, position.y + config.AimLineHeight, position.z);
                Owner.Alert.Show(AlertKind.Ranged, config.WindUpDuration);
                Owner.Alert.ShowAimLine(origin, new Vector3(Owner.FacingDirection, 0f, 0f), config.AimLineLength);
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
            TankEnemyConfig config = Owner.TankConfig;
            Owner.StopMoving();
            elapsed += deltaTime;

            float progress = config.WindUpDuration > 0f ? elapsed / config.WindUpDuration : 1f;
            if (Owner.Alert != null)
            {
                Owner.Alert.SetAimProgress(progress);
            }

            if (progress >= 1f)
            {
                Machine.ChangeState(Owner.Charge);
            }
        }
    }
}
