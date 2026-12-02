using Core;
using Enemies.States;
using UnityEngine;

namespace Enemies.Mage
{
    /// <summary>
    /// Channels the shield onto an ally: the tether grows towards it, and when the cast completes the ally is shielded.
    /// Hitting the mage (any hit reaction) cancels the cast, as does the ally becoming invalid.
    /// </summary>
    public class MageCastState : EnemyState<MageEnemy>
    {
        private static readonly int CastStateHash = Animator.StringToHash("Cast");

        private const float FadeDuration = 0.12f;

        private EnemyController ally;
        private float elapsed;
        private bool completed;

        public MageCastState(MageEnemy owner) : base(owner)
        {
        }

        /// <summary>Sets the ally to shield the next time this state is entered.</summary>
        public void Setup(EnemyController target)
        {
            ally = target;
        }

        public override void Enter()
        {
            elapsed = 0f;
            completed = false;

            Owner.StopMoving();
            Owner.FaceTowards(ally != null ? ally.transform.position.x : Owner.transform.position.x);
            Owner.PlayAnimation(CastStateHash, FadeDuration);
            EffectSpawner.Spawn(Owner.MageConfig.CastEffectPrefab, Owner.CastPoint);
        }

        public override void Exit()
        {
            if (completed)
            {
                return;
            }

            // Cancelled (hit, or the ally was lost): hide the half-grown tether and wait before trying again.
            Owner.NextCastTime = Time.time + Owner.MageConfig.RecastDelay;
            if (Owner.Ward == null)
            {
                Owner.HideTether();
            }
        }

        public override void Tick(float deltaTime)
        {
            MageEnemyConfig config = Owner.MageConfig;
            Owner.StopMoving();

            if (!Owner.CanShield(ally))
            {
                Owner.PlayLocomotion(0.15f);
                Machine.ChangeState(Owner.Support);
                return;
            }

            elapsed += deltaTime;
            float progress = config.CastDuration > 0f ? elapsed / config.CastDuration : 1f;
            Owner.ShowTether(ally, progress);

            if (progress >= 1f)
            {
                completed = true;
                Owner.ShieldWard(ally);
                Owner.PlayLocomotion(0.15f);
                Machine.ChangeState(Owner.Support);
            }
        }
    }
}
