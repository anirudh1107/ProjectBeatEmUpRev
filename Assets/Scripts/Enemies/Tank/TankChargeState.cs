using System.Collections.Generic;
using Combat;
using Core;
using Enemies.States;
using UnityEngine;

namespace Enemies.Tank
{
    /// <summary>
    /// Rushes straight along the lane with the charge hitbox live. Hitting the player ends it in a skid; running into
    /// a knockback prop (barrel) or the edge of the zone leaves the tank dazed. Breakable props in the way are
    /// smashed, and other enemies it runs through are dazed (once each, no damage, bosses skipped) without slowing
    /// it down. A charge that hits nothing skids to a stop after its max distance.
    /// </summary>
    public class TankChargeState : EnemyState<TankEnemy>
    {
        private static readonly int ChargeStateHash = Animator.StringToHash("Charge");

        private const float FadeDuration = 0.08f;
        private const int MaxOverlaps = 8;
        private const float BlockedMoveRatio = 0.3f;
        private const int BlockedFramesToStop = 2;

        private readonly Collider[] overlaps = new Collider[MaxOverlaps];
        private HashSet<IImpactReceiver> touching = new HashSet<IImpactReceiver>();
        private HashSet<IImpactReceiver> touchingNow = new HashSet<IImpactReceiver>();
        private readonly HashSet<EnemyController> stunned = new HashSet<EnemyController>();

        private int direction;
        private float travelled;
        private bool skidding;
        private float skidTimer;
        private int blockedFrames;

        public TankChargeState(TankEnemy owner) : base(owner)
        {
        }

        /// <summary>True while rushing (not once it starts skidding to a stop).</summary>
        public override bool IsAttacking => !skidding;

        /// <summary>True while skidding to a stop after a hit or at the end of the charge.</summary>
        public bool IsSkidding => skidding;

        public override void Enter()
        {
            direction = Owner.FacingDirection;
            travelled = 0f;
            skidding = false;
            blockedFrames = 0;
            stunned.Clear();

            // Props the tank already stands next to don't count as crashes.
            touching.Clear();
            FindTouchingProps(touching);

            Owner.StopMoving();
            Owner.SetAttackSpeed(1f);
            Owner.PlayAnimation(ChargeStateHash, FadeDuration);
            Owner.Hitbox.Activate(Owner.TankConfig.ChargeAttack);
        }

        public override void Exit()
        {
            Owner.CancelActions();
        }

        /// <summary>Called when the charge hits the player: the tank skids to a stop.</summary>
        public void Connect()
        {
            StartSkid();
        }

        public override void Tick(float deltaTime)
        {
            TankEnemyConfig config = Owner.TankConfig;

            if (skidding)
            {
                skidTimer -= deltaTime;
                float speed = config.ChargeSpeed * Mathf.Clamp01(skidTimer / config.SkidDuration);
                Owner.Move(new Vector3(direction * speed * deltaTime, 0f, 0f));

                if (skidTimer <= 0f)
                {
                    Machine.ChangeState(Owner.Recover);
                }

                return;
            }

            float step = config.ChargeSpeed * deltaTime;
            float startX = Owner.transform.position.x;
            Owner.Move(new Vector3(direction * step, 0f, 0f));
            float moved = Mathf.Abs(Owner.transform.position.x - startX);
            travelled += moved;
            StunEnemiesInPath();

            if (CheckPropCrash() || ReachedZoneEdge() || IsBlocked(moved, step))
            {
                Owner.Daze(config.WallDazeDuration);
                return;
            }

            if (travelled >= config.MaxChargeDistance)
            {
                StartSkid();
            }
        }

        private void StartSkid()
        {
            if (skidding)
            {
                return;
            }

            skidding = true;
            skidTimer = Owner.TankConfig.SkidDuration;
            Owner.Hitbox.Deactivate();
        }

        /// <summary>
        /// Dazes the other enemies whose bodies the tank is passing through. Characters don't collide, so they never
        /// slow the charge. Each one is dazed once per charge; bosses keep their super armor.
        /// </summary>
        private void StunEnemiesInPath()
        {
            Vector3 position = Owner.transform.position;
            float stunDuration = Owner.TankConfig.ChargeStunDuration;
            IReadOnlyList<EnemyController> enemies = EnemyController.Active;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || enemy == Owner || enemy.Config.IsBoss || stunned.Contains(enemy))
                {
                    continue;
                }

                Vector3 offset = enemy.transform.position - position;
                offset.y = 0f;
                float reach = Owner.BodyRadius + enemy.BodyRadius;
                if (offset.sqrMagnitude > reach * reach)
                {
                    continue;
                }

                // Counted even when a shield blocks it, so the bubble only flashes once.
                stunned.Add(enemy);
                enemy.TryDaze(stunDuration, position);
            }
        }

        /// <summary>Reports the crash to props ahead that the tank just ran into. True if one stops it (a knockback prop).</summary>
        private bool CheckPropCrash()
        {
            touchingNow.Clear();
            FindTouchingProps(touchingNow);

            bool stopped = false;
            Vector3 position = Owner.transform.position;
            foreach (IImpactReceiver receiver in touchingNow)
            {
                if (touching.Contains(receiver) || !(receiver is Component component))
                {
                    continue;
                }

                // Only props in front of the tank count, not ones it has already passed.
                if ((component.transform.position.x - position.x) * direction < 0f)
                {
                    continue;
                }

                Vector3 velocity = new Vector3(direction * Owner.TankConfig.ChargeSpeed, 0f, 0f);
                Vector3 point = new Vector3(position.x + direction * Owner.BodyRadius, position.y + 1f, position.z);
                ImpactResponse response = receiver.ReceiveBodyImpact(new BodyImpact(Owner.transform, velocity, point));
                if (response.Bounce)
                {
                    Owner.Health.TakeNonLethalDamage(response.BounceDamage);
                    stopped = true;
                }
            }

            (touching, touchingNow) = (touchingNow, touching);
            return stopped;
        }

        private void FindTouchingProps(HashSet<IImpactReceiver> found)
        {
            LayerMask layers = Owner.Config.ImpactLayers;
            if (layers == 0)
            {
                return;
            }

            Owner.GetBodyCapsule(out Vector3 bottom, out Vector3 top, out float radius);
            Physics.SyncTransforms();
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, layers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                IImpactReceiver receiver = overlaps[i].GetComponentInParent<IImpactReceiver>();
                if (receiver != null)
                {
                    found.Add(receiver);
                }
            }
        }

        /// <summary>True when the body reaches the screen edge it's charging towards (the end of the zone while fighting).</summary>
        private bool ReachedZoneEdge()
        {
            ScreenBounds screen = ScreenBounds.Current;
            Vector3 position = Owner.transform.position;
            if (screen == null || !screen.TryGetXRange(position.z, out float minX, out float maxX))
            {
                return false;
            }

            float radius = Owner.BodyRadius;
            return direction > 0 ? position.x + radius >= maxX : position.x - radius <= minX;
        }

        /// <summary>True when something solid (a wall, a prop's body) keeps stopping the charge.</summary>
        private bool IsBlocked(float moved, float step)
        {
            blockedFrames = moved < step * BlockedMoveRatio ? blockedFrames + 1 : 0;
            return blockedFrames >= BlockedFramesToStop;
        }
    }
}
