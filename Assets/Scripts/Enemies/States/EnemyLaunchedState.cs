using System.Collections.Generic;
using Combat;
using Core;
using UnityEngine;

namespace Enemies.States
{
    /// <summary>
    /// Knocked into the air by a knockout (or fatal) hit: flies along an arc, lies on the floor, then gets up.
    /// The enemy can't be hit while launched or down. If its health is gone it dies instead of getting up.
    /// While airborne the body crashes into props (<see cref="IImpactReceiver"/>) and bounces off knockback props
    /// and the screen edges. Bounce damage never kills.
    /// </summary>
    public class EnemyLaunchedState : EnemyState
    {
        private static readonly int KnockedDownStateHash = Animator.StringToHash("KnockedDown");

        private const float FadeDuration = 0.05f;
        private const float GetUpFadeDuration = 0.4f;
        private const int MaxImpactOverlaps = 8;

        // A body that comes to rest on something above the floor slides off; this is the fallback snap time.
        private const float MaxPerchTime = 1f;
        private const float PerchFallSpeed = 2f;
        private const int PerchStuckFrames = 3;

        private enum Phase
        {
            Airborne,
            Down,
            GettingUp
        }

        private readonly Collider[] overlaps = new Collider[MaxImpactOverlaps];
        private HashSet<IImpactReceiver> touching = new HashSet<IImpactReceiver>();
        private HashSet<IImpactReceiver> touchingNow = new HashSet<IImpactReceiver>();

        private Vector3 launchVelocity;
        private Vector3 velocity;
        private Phase phase;
        private float timer;
        private int bouncesUsed;
        private float perchTime;
        private int stuckFrames;
        private bool perchReversed;

        public EnemyLaunchedState(EnemyController enemy) : base(enemy)
        {
        }

        /// <summary>Number of bounces (props and screen edges) in the current launch.</summary>
        public int BounceCount => bouncesUsed;

        public void Setup(in HitInfo hit)
        {
            EnemyConfig config = Enemy.Config;
            float height = Mathf.Max(hit.Attack.LaunchHeight, config.MinimumLaunchHeight);
            float verticalSpeed = Mathf.Sqrt(2f * config.Gravity * height);
            float airTime = 2f * verticalSpeed / config.Gravity;
            float horizontalSpeed = hit.KnockbackDirection * hit.Attack.KnockbackDistance / airTime;
            launchVelocity = new Vector3(horizontalSpeed, verticalSpeed, 0f);
        }

        public override void Enter()
        {
            velocity = launchVelocity;
            phase = Phase.Airborne;
            bouncesUsed = 0;
            perchTime = 0f;
            stuckFrames = 0;
            perchReversed = false;
            touching.Clear();
            Enemy.StopMoving();
            Enemy.PlayAnimation(KnockedDownStateHash, FadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            switch (phase)
            {
                case Phase.Airborne:
                    TickAirborne(deltaTime);
                    break;
                case Phase.Down:
                    timer -= deltaTime;
                    if (timer <= 0f)
                    {
                        if (Enemy.Health.IsDead)
                        {
                            Machine.ChangeState(Enemy.DeadState);
                            return;
                        }

                        phase = Phase.GettingUp;
                        timer = Enemy.Config.GetUpDuration;
                        Enemy.PlayLocomotion(GetUpFadeDuration);
                    }

                    break;
                case Phase.GettingUp:
                    timer -= deltaTime;
                    if (timer <= 0f)
                    {
                        Machine.ChangeState(Enemy.DefaultState);
                    }

                    break;
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }

        private void TickAirborne(float deltaTime)
        {
            CheckPropImpacts();
            CheckScreenEdges();

            velocity.y -= Enemy.Config.Gravity * deltaTime;
            float previousX = Enemy.transform.position.x;
            Enemy.MoveAirborne(velocity * deltaTime);

            Vector3 position = Enemy.transform.position;
            if (velocity.y < 0f && Enemy.IsOnFloor)
            {
                if (position.y < Enemy.GroundY)
                {
                    position.y = Enemy.GroundY;
                    Enemy.transform.position = position;
                }

                Land();
                return;
            }

            // Resting on something above the floor (a prop's top): slide off instead of lying there.
            if (Enemy.IsGrounded)
            {
                SlideOffPerch(position.x - previousX, deltaTime);
            }
        }

        private void Land()
        {
            phase = Phase.Down;
            timer = Enemy.Config.DownDuration;

            // A defeated enemy drops its collectable where the body comes to rest.
            if (Enemy.Health.IsDead)
            {
                Enemy.SpawnDeathDrop();
            }
        }

        private void SlideOffPerch(float progressX, float deltaTime)
        {
            perchTime += deltaTime;
            if (perchTime >= MaxPerchTime)
            {
                Enemy.SnapToFloor();
                Land();
                return;
            }

            // Don't build up fall speed while supported.
            velocity.y = Mathf.Max(velocity.y, -PerchFallSpeed);

            float minSpeed = Enemy.Config.MinBounceSpeed;
            if (Mathf.Abs(velocity.x) < minSpeed)
            {
                // Keep going the way the body travels; it faces against its travel direction.
                float direction = Mathf.Abs(velocity.x) > 0.01f ? Mathf.Sign(velocity.x) : -Enemy.FacingDirection;
                velocity.x = direction * minSpeed;
            }

            if (Mathf.Abs(progressX) < 0.001f)
            {
                stuckFrames++;
                if (stuckFrames >= PerchStuckFrames && !perchReversed)
                {
                    velocity.x = -velocity.x;
                    perchReversed = true;
                    stuckFrames = 0;
                }
            }
            else
            {
                stuckFrames = 0;
            }
        }

        /// <summary>Reports a crash to every prop the body has just started touching.</summary>
        private void CheckPropImpacts()
        {
            touchingNow.Clear();

            LayerMask layers = Enemy.Config.ImpactLayers;
            if (layers != 0)
            {
                Enemy.GetBodyCapsule(out Vector3 bottom, out Vector3 top, out float radius);
                Physics.SyncTransforms();
                int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, layers,
                    QueryTriggerInteraction.Collide);

                Vector3 bodyCenter = (bottom + top) * 0.5f;
                for (int i = 0; i < count; i++)
                {
                    IImpactReceiver receiver = overlaps[i].GetComponentInParent<IImpactReceiver>();
                    if (receiver == null || !touchingNow.Add(receiver) || touching.Contains(receiver))
                    {
                        continue;
                    }

                    // Only the first contact counts; staying inside the prop's zone doesn't repeat it.
                    Vector3 point = overlaps[i].ClosestPoint(bodyCenter);
                    ImpactResponse response = receiver.ReceiveBodyImpact(new BodyImpact(Enemy.transform, velocity, point));
                    if (response.Bounce && receiver is Component component)
                    {
                        Bounce(AwayFrom(component.transform.position.x), response.BounceDamage);
                    }
                }
            }

            (touching, touchingNow) = (touchingNow, touching);
        }

        /// <summary>Bounces the body back in when it's about to leave the screen.</summary>
        private void CheckScreenEdges()
        {
            ScreenBounds screen = ScreenBounds.Current;
            if (screen == null)
            {
                return;
            }

            Vector3 position = Enemy.transform.position;
            if (!screen.TryGetXRange(position.z, out float minX, out float maxX))
            {
                return;
            }

            float radius = Enemy.BodyRadius;
            if (velocity.x < 0f && position.x - radius <= minX)
            {
                Bounce(1, Enemy.Config.ScreenEdgeBounceDamage);
            }
            else if (velocity.x > 0f && position.x + radius >= maxX)
            {
                Bounce(-1, Enemy.Config.ScreenEdgeBounceDamage);
            }
        }

        /// <summary>Direction along X that leads away from <paramref name="x"/>.</summary>
        private int AwayFrom(float x)
        {
            float side = Enemy.transform.position.x - x;
            if (Mathf.Abs(side) > 0.01f)
            {
                return side > 0f ? 1 : -1;
            }

            return velocity.x > 0f ? -1 : 1;
        }

        /// <summary>Sends the body flying along <paramref name="direction"/> and deals non-lethal damage.</summary>
        private void Bounce(int direction, float damage)
        {
            EnemyConfig config = Enemy.Config;
            float speed = Mathf.Max(Mathf.Abs(velocity.x) * config.BounceRestitution, config.MinBounceSpeed);
            velocity.x = direction * speed;

            if (bouncesUsed < config.MaxBounces)
            {
                velocity.y = Mathf.Max(velocity.y, Mathf.Sqrt(2f * config.Gravity * config.BounceLiftHeight));
            }

            bouncesUsed++;

            // Face away from the travel direction so the body still falls on its back.
            Enemy.SetFacing(-direction);
            Enemy.Health.TakeNonLethalDamage(damage);
        }
    }
}
