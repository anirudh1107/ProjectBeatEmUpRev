using Combat;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Test target for player combat. Flinches on light and medium hits, is launched and knocked down by
    /// knockout hits, and never dies (health refills after it gets up). When attacking is enabled it
    /// throws a punch at the player every few seconds so defend and dodge can be tested; a perfect
    /// defend staggers it.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(Hitbox))]
    public class TrainingDummy : MonoBehaviour, IDamageable
    {
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private static readonly int HurtStateHash = Animator.StringToHash("Hurt");
        private static readonly int StaggerStateHash = Animator.StringToHash("Stagger");
        private static readonly int KnockedDownStateHash = Animator.StringToHash("KnockedDown");

        private static readonly Quaternion FacingRightRotation = Quaternion.Euler(0f, 90f, 0f);
        private static readonly Quaternion FacingLeftRotation = Quaternion.Euler(0f, -90f, 0f);

        private const float FadeDuration = 0.05f;
        private const float GetUpFadeDuration = 0.4f;
        private const float KnockbackSlideDuration = 0.15f;
        private const float AttackSafetyTimeout = 4f;

        private enum DummyState
        {
            Idle,
            Attacking,
            Hurt,
            Staggered,
            Airborne,
            Down,
            GettingUp
        }

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationEventRelay animationEventRelay;

        [Tooltip("Who to face and attack. Uses the object tagged Player if left empty.")]
        [SerializeField] private Transform target;

        [Header("Attacking")]
        [SerializeField] private bool attackEnabled;
        [SerializeField] private AttackData attack;
        [SerializeField, Min(0.1f)] private float attackInterval = 2.5f;

        [Tooltip("Only attacks when the target is within this X distance.")]
        [SerializeField, Min(0f)] private float attackRange = 1.8f;

        [Header("Reactions")]
        [Tooltip("How long a perfect defend staggers the dummy, in seconds.")]
        [SerializeField, Min(0f)] private float staggerDuration = 1f;

        [SerializeField, Min(0.1f)] private float gravity = 25f;

        [Tooltip("Time spent lying down after a knockout, in seconds.")]
        [SerializeField, Min(0f)] private float downDuration = 1.2f;

        [SerializeField, Min(0f)] private float getUpDuration = 0.5f;

        private CharacterController characterController;
        private Health health;
        private Hitbox hitbox;
        private DummyState state = DummyState.Idle;
        private float stateTimer;
        private float attackTimer;
        private float groundY;
        private Vector3 airVelocity;
        private float slideRemaining;
        private float slideSpeed;
        private int slideDirection;
        private int facingDirection = 1;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            hitbox = GetComponent<Hitbox>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;

                if (animationEventRelay == null)
                {
                    animationEventRelay = animator.GetComponent<AnimationEventRelay>();
                }
            }

            if (target == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            groundY = transform.position.y;
            attackTimer = attackInterval;
            facingDirection = Vector3.Dot(transform.forward, Vector3.right) >= 0f ? 1 : -1;
        }

        private void OnEnable()
        {
            hitbox.TargetHit += OnTargetHit;

            if (animationEventRelay != null)
            {
                animationEventRelay.HitboxOnRaised += OnHitboxOn;
                animationEventRelay.HitboxOffRaised += OnHitboxOff;
                animationEventRelay.ActionEndRaised += OnActionEnd;
            }
        }

        private void OnDisable()
        {
            hitbox.TargetHit -= OnTargetHit;

            if (animationEventRelay != null)
            {
                animationEventRelay.HitboxOnRaised -= OnHitboxOn;
                animationEventRelay.HitboxOffRaised -= OnHitboxOff;
                animationEventRelay.ActionEndRaised -= OnActionEnd;
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            stateTimer -= deltaTime;
            ApplySlide(deltaTime);

            switch (state)
            {
                case DummyState.Idle:
                    TickIdle(deltaTime);
                    break;
                case DummyState.Attacking:
                    if (stateTimer <= 0f || HasAttackFinished())
                    {
                        EnterIdle(FadeDuration);
                    }

                    break;
                case DummyState.Hurt:
                case DummyState.Staggered:
                    if (stateTimer <= 0f)
                    {
                        EnterIdle(FadeDuration);
                    }

                    break;
                case DummyState.Airborne:
                    TickAirborne(deltaTime);
                    break;
                case DummyState.Down:
                    if (stateTimer <= 0f)
                    {
                        state = DummyState.GettingUp;
                        stateTimer = getUpDuration;
                        Play(IdleStateHash, GetUpFadeDuration);
                    }

                    break;
                case DummyState.GettingUp:
                    if (stateTimer <= 0f)
                    {
                        health.RestoreFull();
                        EnterIdle(0f);
                    }

                    break;
            }
        }

        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (state == DummyState.Airborne || state == DummyState.Down || state == DummyState.GettingUp)
            {
                return HitResult.Ignored;
            }

            hitbox.Deactivate();
            health.TakeDamage(hit.Damage);
            FaceTowards(hit.Attacker.position.x);

            if (hit.IsKnockout || health.IsDead)
            {
                Launch(hit);
            }
            else
            {
                state = DummyState.Hurt;
                stateTimer = hit.Attack.HitStunDuration;
                StartSlide(hit.KnockbackDirection, hit.Attack.KnockbackDistance);
                Play(HurtStateHash, FadeDuration);
            }

            return HitResult.Hit;
        }

        private void TickIdle(float deltaTime)
        {
            if (target == null)
            {
                return;
            }

            FaceTowards(target.position.x);

            if (!attackEnabled || attack == null)
            {
                return;
            }

            attackTimer -= deltaTime;
            if (attackTimer <= 0f && Mathf.Abs(target.position.x - transform.position.x) <= attackRange)
            {
                state = DummyState.Attacking;
                stateTimer = AttackSafetyTimeout;
                Play(attack.AnimatorStateHash, FadeDuration);
            }
        }

        private void TickAirborne(float deltaTime)
        {
            airVelocity.y -= gravity * deltaTime;
            characterController.Move(airVelocity * deltaTime);

            bool falling = airVelocity.y < 0f;
            if (falling && (characterController.isGrounded || transform.position.y <= groundY))
            {
                Vector3 position = transform.position;
                position.y = groundY;
                transform.position = position;

                state = DummyState.Down;
                stateTimer = downDuration;
            }
        }

        private void Launch(in HitInfo hit)
        {
            float height = Mathf.Max(hit.Attack.LaunchHeight, 0.3f);
            float verticalSpeed = Mathf.Sqrt(2f * gravity * height);
            float airTime = 2f * verticalSpeed / gravity;

            airVelocity = new Vector3(hit.KnockbackDirection * hit.Attack.KnockbackDistance / airTime, verticalSpeed, 0f);
            slideRemaining = 0f;
            state = DummyState.Airborne;
            Play(KnockedDownStateHash, FadeDuration);
        }

        private void EnterIdle(float fadeDuration)
        {
            hitbox.Deactivate();
            state = DummyState.Idle;
            attackTimer = attackInterval;
            Play(IdleStateHash, fadeDuration);
        }

        private void StartSlide(int direction, float distance)
        {
            slideDirection = direction;
            slideRemaining = distance;
            slideSpeed = distance / KnockbackSlideDuration;
        }

        private void ApplySlide(float deltaTime)
        {
            if (slideRemaining <= 0f)
            {
                return;
            }

            float step = Mathf.Min(slideRemaining, slideSpeed * deltaTime);
            slideRemaining -= step;
            characterController.Move(new Vector3(slideDirection * step, 0f, 0f));
        }

        private void FaceTowards(float targetX)
        {
            float side = targetX - transform.position.x;
            if (Mathf.Abs(side) < 0.01f)
            {
                return;
            }

            int direction = side > 0f ? 1 : -1;
            if (direction == facingDirection)
            {
                return;
            }

            facingDirection = direction;
            transform.rotation = facingDirection > 0 ? FacingRightRotation : FacingLeftRotation;
        }

        private bool HasAttackFinished()
        {
            if (animator == null || animator.IsInTransition(0))
            {
                return false;
            }

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            return info.shortNameHash == attack.AnimatorStateHash && info.normalizedTime >= 1f;
        }

        private void Play(int stateHash, float fadeDuration)
        {
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(stateHash, fadeDuration, 0, 0f);
            }
        }

        private void OnHitboxOn(int stateHash)
        {
            if (state == DummyState.Attacking && stateHash == attack.AnimatorStateHash)
            {
                hitbox.Activate(attack);
            }
        }

        private void OnHitboxOff(int stateHash)
        {
            if (state == DummyState.Attacking && stateHash == attack.AnimatorStateHash)
            {
                hitbox.Deactivate();
            }
        }

        private void OnActionEnd(int stateHash)
        {
            if (state == DummyState.Attacking && stateHash == attack.AnimatorStateHash)
            {
                EnterIdle(FadeDuration);
            }
        }

        private void OnTargetHit(IDamageable damageable, HitResult result)
        {
            if (result != HitResult.PerfectBlocked)
            {
                return;
            }

            hitbox.Deactivate();
            state = DummyState.Staggered;
            stateTimer = staggerDuration;
            Play(StaggerStateHash, FadeDuration);
        }
    }
}
