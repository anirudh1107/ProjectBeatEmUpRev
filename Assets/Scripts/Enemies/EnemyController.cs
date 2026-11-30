using Combat;
using Core.States;
using Enemies.Feedback;
using Enemies.States;
using UnityEngine;
using UnityEngine.Events;

namespace Enemies
{
    /// <summary>
    /// Base for all enemies and the context of their state machine. Owns movement, facing, animation,
    /// hit reactions (hurt, launch, death) and forwards animation events and hits to the active state.
    /// Subclasses add their own states and pick the state to return to after a hit.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(Hitbox))]
    public abstract class EnemyController : MonoBehaviour, IDamageable
    {
        private static readonly int MoveForwardHash = Animator.StringToHash("MoveForward");
        private static readonly int MoveSideHash = Animator.StringToHash("MoveSide");
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
        private static readonly int LocomotionStateHash = Animator.StringToHash("Locomotion");

        private static readonly Quaternion FacingRightRotation = Quaternion.Euler(0f, 90f, 0f);
        private static readonly Quaternion FacingLeftRotation = Quaternion.Euler(0f, -90f, 0f);

        private const float LocomotionDamping = 0.08f;
        private const string PlayerTag = "Player";

        [Header("References")]
        [Tooltip("Animator of the model. Found in children if left empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Relay on the animator object. Found on the animator if left empty.")]
        [SerializeField] private AnimationEventRelay animationEventRelay;

        [SerializeField] private AttackAlert attackAlert;

        [Tooltip("Optional stars shown while dazed.")]
        [SerializeField] private DazedEffect dazedEffect;

        [Tooltip("Hurtbox of this enemy. Found in children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;

        /// <summary>Raised just before the enemy is removed from the scene.</summary>
        public event UnityAction<EnemyController> Despawned;

        public abstract EnemyConfig Config { get; }

        public Transform Target { get; private set; }

        public Health Health { get; private set; }

        public Hitbox Hitbox { get; private set; }

        public AttackAlert Alert => attackAlert;

        public DazedEffect DazedEffect => dazedEffect;

        public Animator Animator => animator;

        /// <summary>1 when facing right (+X), -1 when facing left (-X).</summary>
        public int FacingDirection { get; private set; } = 1;

        /// <summary>Height of the floor the enemy stands on, used when landing from a launch.</summary>
        public float GroundY { get; private set; }

        public StateMachine<EnemyState> StateMachine { get; private set; }

        public EnemyHurtState HurtState { get; private set; }

        public EnemyLaunchedState LaunchedState { get; private set; }

        public EnemyDeadState DeadState { get; private set; }

        public EnemyDazedState DazedState { get; private set; }

        /// <summary>The state the enemy goes back to after hit reactions.</summary>
        public abstract EnemyState DefaultState { get; }

        private CharacterController characterController;
        private Renderer[] renderers;

        protected virtual void Awake()
        {
            characterController = GetComponent<CharacterController>();
            Health = GetComponent<Health>();
            Hitbox = GetComponent<Hitbox>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            // Only the character model blinks on death; alert and daze visuals are excluded.
            renderers = animator != null ? animator.GetComponentsInChildren<Renderer>() : new Renderer[0];

            if (animator != null)
            {
                animator.applyRootMotion = false;

                if (animationEventRelay == null)
                {
                    animationEventRelay = animator.GetComponent<AnimationEventRelay>();
                }
            }

            if (hurtbox == null)
            {
                hurtbox = GetComponentInChildren<Hurtbox>();
            }

            FacingDirection = Vector3.Dot(transform.forward, Vector3.right) >= 0f ? 1 : -1;
            transform.rotation = FacingDirection > 0 ? FacingRightRotation : FacingLeftRotation;
            GroundY = transform.position.y;

            StateMachine = new StateMachine<EnemyState>();
            HurtState = new EnemyHurtState(this);
            LaunchedState = new EnemyLaunchedState(this);
            DeadState = new EnemyDeadState(this);
            DazedState = new EnemyDazedState(this);
            CreateStates();
        }

        protected virtual void Start()
        {
            if (Target == null)
            {
                GameObject player = GameObject.FindWithTag(PlayerTag);
                if (player != null)
                {
                    Target = player.transform;
                }
            }

            StateMachine.Initialize(DefaultState);
        }

        protected virtual void OnEnable()
        {
            Hitbox.TargetHit += OnTargetHit;

            if (animationEventRelay != null)
            {
                animationEventRelay.HitboxOnRaised += OnHitboxOn;
                animationEventRelay.HitboxOffRaised += OnHitboxOff;
                animationEventRelay.ComboWindowRaised += OnComboWindow;
                animationEventRelay.ActionEndRaised += OnActionEnd;
                animationEventRelay.ProjectileReleaseRaised += OnProjectileRelease;
            }
        }

        protected virtual void OnDisable()
        {
            Hitbox.TargetHit -= OnTargetHit;

            if (animationEventRelay != null)
            {
                animationEventRelay.HitboxOnRaised -= OnHitboxOn;
                animationEventRelay.HitboxOffRaised -= OnHitboxOff;
                animationEventRelay.ComboWindowRaised -= OnComboWindow;
                animationEventRelay.ActionEndRaised -= OnActionEnd;
                animationEventRelay.ProjectileReleaseRaised -= OnProjectileRelease;
            }
        }

        private void Update()
        {
            StateMachine.Tick(Time.deltaTime);
        }

        /// <summary>Called by the spawner right after the enemy is created.</summary>
        public void Initialize(Transform target)
        {
            Target = target;
            GroundY = transform.position.y;
        }

        /// <summary>Creates the subclass's own states.</summary>
        protected abstract void CreateStates();

        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (StateMachine.CurrentState == null)
            {
                return HitResult.Ignored;
            }

            return StateMachine.CurrentState.HandleHit(hit);
        }

        /// <summary>Takes damage and reacts: a flinch, or a launch for knockout and fatal hits.</summary>
        public HitResult TakeFullHit(in HitInfo hit)
        {
            Health.TakeDamage(hit.Damage);

            // Super armor: light and medium hits during an attack only deal damage.
            bool armored = Config.SuperArmor && !hit.IsKnockout && !Health.IsDead
                && StateMachine.CurrentState != null && StateMachine.CurrentState.IsAttacking;
            if (armored)
            {
                return HitResult.Hit;
            }

            CancelActions();
            FaceTowards(hit.Attacker.position.x);

            if (hit.IsKnockout || Health.IsDead)
            {
                LaunchedState.Setup(hit);
                StateMachine.ChangeState(LaunchedState);
            }
            else
            {
                HurtState.Setup(hit);
                StateMachine.ChangeState(HurtState);
            }

            return HitResult.Hit;
        }

        /// <summary>Stops any attack in progress: hitbox off, alerts hidden.</summary>
        public void CancelActions()
        {
            Hitbox.Deactivate();
            if (attackAlert != null)
            {
                attackAlert.Hide();
            }
        }

        public void Move(Vector3 delta)
        {
            if (characterController.enabled)
            {
                characterController.Move(delta);
            }
        }

        /// <summary>True when the character controller touched the floor during its last move.</summary>
        public bool IsGrounded => characterController.enabled && characterController.isGrounded;

        public void FaceTowards(float targetX)
        {
            float side = targetX - transform.position.x;
            if (Mathf.Abs(side) > 0.01f)
            {
                SetFacing(side > 0f ? 1 : -1);
            }
        }

        public void FaceTarget()
        {
            if (Target != null)
            {
                FaceTowards(Target.position.x);
            }
        }

        public void SetFacing(int direction)
        {
            if (direction == 0 || direction == FacingDirection)
            {
                return;
            }

            FacingDirection = direction > 0 ? 1 : -1;
            transform.rotation = FacingDirection > 0 ? FacingRightRotation : FacingLeftRotation;
        }

        /// <summary>Feeds the locomotion blend tree with a world-space velocity (zero = idle).</summary>
        public void SetLocomotion(Vector3 worldVelocity)
        {
            if (animator == null)
            {
                return;
            }

            float maxSpeed = Mathf.Max(Config.HorizontalSpeed, Config.DepthSpeed, 0.01f);
            Vector3 local = transform.InverseTransformDirection(worldVelocity) / maxSpeed;
            animator.SetFloat(MoveForwardHash, Mathf.Clamp(local.z, -1f, 1f), LocomotionDamping, Time.deltaTime);
            animator.SetFloat(MoveSideHash, Mathf.Clamp(local.x, -1f, 1f), LocomotionDamping, Time.deltaTime);
        }

        /// <summary>
        /// Walks towards <paramref name="goal"/> on the X/Z plane, facing the target. Returns true once within
        /// the arrive distance on both axes.
        /// </summary>
        public bool MoveTowards(Vector3 goal, float deltaTime)
        {
            Vector3 delta = goal - transform.position;
            float arrive = Config.ArriveDistance;
            bool arrivedX = Mathf.Abs(delta.x) <= arrive;
            bool arrivedZ = Mathf.Abs(delta.z) <= arrive * 0.5f;

            float vx = arrivedX ? 0f : Mathf.Clamp(delta.x / arrive, -1f, 1f) * Config.HorizontalSpeed;
            float vz = arrivedZ ? 0f : Mathf.Clamp(delta.z / arrive, -1f, 1f) * Config.DepthSpeed;
            Vector3 velocity = new Vector3(vx, 0f, vz);

            Move(velocity * deltaTime);
            FaceTarget();
            SetLocomotion(velocity);
            return arrivedX && arrivedZ;
        }

        public void StopMoving()
        {
            SetLocomotion(Vector3.zero);
        }

        public void PlayLocomotion(float fadeDuration)
        {
            PlayAnimation(LocomotionStateHash, fadeDuration);
        }

        /// <summary>Cross-fades to an animator state, starting <paramref name="startTime"/> seconds into it.</summary>
        public void PlayAnimation(int stateHash, float fadeDuration, float startTime = 0f)
        {
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(stateHash, fadeDuration, 0, startTime);
            }
        }

        public void SetAttackSpeed(float speed)
        {
            if (animator != null)
            {
                animator.SetFloat(AttackSpeedHash, speed);
            }
        }

        /// <summary>True once the given state is fully playing and has reached the end of its clip.</summary>
        public bool HasAnimationFinished(int stateHash)
        {
            if (animator == null || animator.IsInTransition(0))
            {
                return false;
            }

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            return info.shortNameHash == stateHash && info.normalizedTime >= 1f;
        }

        /// <summary>X distance to the target (always positive).</summary>
        public float DistanceToTargetX => Target != null ? Mathf.Abs(Target.position.x - transform.position.x) : float.PositiveInfinity;

        /// <summary>Which side of the target the enemy stands on: 1 = right of it (+X), -1 = left of it.</summary>
        public int SideOfTarget
        {
            get
            {
                if (Target == null)
                {
                    return 1;
                }

                float side = transform.position.x - Target.position.x;
                return side >= 0f ? 1 : -1;
            }
        }

        public void SetHurtboxEnabled(bool isEnabled)
        {
            if (hurtbox != null)
            {
                hurtbox.gameObject.SetActive(isEnabled);
            }
        }

        public void SetCollisionEnabled(bool isEnabled)
        {
            characterController.enabled = isEnabled;
        }

        public void SetVisible(bool visible)
        {
            foreach (Renderer meshRenderer in renderers)
            {
                if (meshRenderer != null)
                {
                    meshRenderer.enabled = visible;
                }
            }
        }

        /// <summary>Removes the enemy from the scene.</summary>
        public void Despawn()
        {
            Despawned?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>Called when this enemy's hitbox reaches a target.</summary>
        protected virtual void OnTargetHit(IDamageable target, HitResult result)
        {
        }

        private void OnHitboxOn(int stateHash) => StateMachine.CurrentState?.OnHitboxOn(stateHash);

        private void OnHitboxOff(int stateHash) => StateMachine.CurrentState?.OnHitboxOff(stateHash);

        private void OnComboWindow(int stateHash) => StateMachine.CurrentState?.OnComboWindow(stateHash);

        private void OnActionEnd(int stateHash) => StateMachine.CurrentState?.OnActionEnd(stateHash);

        private void OnProjectileRelease(int stateHash) => StateMachine.CurrentState?.OnProjectileRelease(stateHash);
    }
}
