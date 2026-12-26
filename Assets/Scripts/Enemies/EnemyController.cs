using System.Collections.Generic;
using Combat;
using Core;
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
    public abstract class EnemyController : MonoBehaviour, IDamageable, IScriptedCharacter
    {
        private static readonly int MoveForwardHash = Animator.StringToHash("MoveForward");
        private static readonly int MoveSideHash = Animator.StringToHash("MoveSide");
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
        private static readonly int LocomotionStateHash = Animator.StringToHash("Locomotion");

        private static readonly Quaternion FacingRightRotation = Quaternion.Euler(0f, 90f, 0f);
        private static readonly Quaternion FacingLeftRotation = Quaternion.Euler(0f, -90f, 0f);

        private const float LocomotionDamping = 0.08f;
        private const string PlayerTag = "Player";

        /// <summary>Height above <see cref="GroundY"/> still counted as standing on the floor (controller skin).</summary>
        public const float FloorTolerance = 0.15f;

        private const float DepthSpacingWeight = 2f;
        private const float IdleSpacingFactor = 0.5f;
        private const float CrowdedOffset = 0.2f;
        private const float DefaultTargetRadius = 0.3f;

        private static readonly List<EnemyController> active = new List<EnemyController>();

        /// <summary>Every enemy currently enabled in the scene.</summary>
        public static IReadOnlyList<EnemyController> Active => active;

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

        /// <summary>Driven by a cutscene: no AI, hits are ignored.</summary>
        public EnemyScriptedState ScriptedState { get; private set; }

        /// <summary>The state the enemy goes back to after hit reactions.</summary>
        public abstract EnemyState DefaultState { get; }

        private CharacterController characterController;
        private Renderer[] renderers;
        private ShieldBubble shieldBubble;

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
            ScriptedState = new EnemyScriptedState(this);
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

            // A cutscene may already have taken control of a freshly spawned enemy.
            if (StateMachine.CurrentState == null)
            {
                StateMachine.Initialize(DefaultState);
            }
        }

        protected virtual void OnEnable()
        {
            active.Add(this);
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
            active.Remove(this);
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
            if (GameOver.IsOver)
            {
                StandDown();
            }

            StateMachine.Tick(Time.deltaTime);
        }

        /// <summary>
        /// The run is over: stop the AI and stand idle. Bodies that are dead or flying finish first; a launched
        /// enemy stands down once it is back on its feet. Checked every frame so late spawns stand down too.
        /// </summary>
        private void StandDown()
        {
            if (IsScripted || Health.IsDead || IsLaunched || StateMachine.CurrentState == null)
            {
                return;
            }

            BeginScripted();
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

            // A shield stops every hit (combos, knockouts, specials) until its caster removes it.
            if (IsShielded && !Health.IsDead)
            {
                if (shieldBubble != null)
                {
                    shieldBubble.Flash(hit.Attacker.position);
                }

                return HitResult.Shielded;
            }

            return StateMachine.CurrentState.HandleHit(hit);
        }

        /// <summary>
        /// Dazes the enemy for <paramref name="duration"/> seconds without damage (e.g. run over by a charge).
        /// Dead, launched and scripted enemies are left alone, and a shield stops it like it stops a hit.
        /// Returns true if the enemy was dazed.
        /// </summary>
        public bool TryDaze(float duration, Vector3 from)
        {
            if (StateMachine.CurrentState == null || Health.IsDead || IsLaunched || IsScripted)
            {
                return false;
            }

            if (IsShielded)
            {
                if (shieldBubble != null)
                {
                    shieldBubble.Flash(from);
                }

                return false;
            }

            CancelActions();
            DazedState.Setup(duration);
            StateMachine.ChangeState(DazedState);
            return true;
        }

        /// <summary>The enemy that is shielding this one (e.g. a mage), or null.</summary>
        public EnemyController ShieldSource { get; private set; }

        /// <summary>True while a shield makes this enemy immune to hits.</summary>
        public bool IsShielded => ShieldSource != null;

        /// <summary>Raised when a shield is put on or taken off this enemy.</summary>
        public event UnityAction<EnemyController> ShieldChanged;

        /// <summary>Protects this enemy from all hits until <paramref name="source"/> clears it.</summary>
        public void SetShield(EnemyController source, ShieldBubble bubblePrefab)
        {
            if (source == null || Health.IsDead)
            {
                return;
            }

            ClearShieldVisual();
            ShieldSource = source;

            if (bubblePrefab != null)
            {
                shieldBubble = Instantiate(bubblePrefab, transform);
                shieldBubble.FitTo(BodyHeight);
            }

            ShieldChanged?.Invoke(this);
        }

        /// <summary>Removes the shield, but only if <paramref name="source"/> is the one that cast it.</summary>
        public void ClearShield(EnemyController source)
        {
            if (ShieldSource == null || ShieldSource != source)
            {
                return;
            }

            ShieldSource = null;
            ClearShieldVisual();
            ShieldChanged?.Invoke(this);
        }

        private void ClearShieldVisual()
        {
            if (shieldBubble != null)
            {
                Destroy(shieldBubble.gameObject);
                shieldBubble = null;
            }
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

        /// <summary>
        /// Moves along the floor. Any height is pulled back to <see cref="GroundY"/>: only airborne states change Y
        /// (through <see cref="MoveAirborne"/>).
        /// </summary>
        public void Move(Vector3 delta)
        {
            delta.y = GroundY - transform.position.y;
            MoveAirborne(delta);
        }

        /// <summary>Moves freely, including in Y. For airborne states (launches) only.</summary>
        public void MoveAirborne(Vector3 delta)
        {
            if (characterController.enabled)
            {
                characterController.Move(delta);
            }
        }

        /// <summary>True when the body is at floor height (within the controller's skin).</summary>
        public bool IsOnFloor => transform.position.y <= GroundY + FloorTolerance;

        /// <summary>Puts the body straight back on the floor, ignoring obstacles. Last resort for a stuck body.</summary>
        public void SnapToFloor()
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            Vector3 position = transform.position;
            position.y = GroundY;
            transform.position = position;
            characterController.enabled = wasEnabled;
        }

        /// <summary>
        /// Push away from nearby enemies, as a velocity (units per second). Characters don't collide with each
        /// other, so this keeps enemies from stacking on one spot. Differences in depth (Z) count double, so enemies
        /// in other lanes push less and mostly spread out along the lane.
        /// </summary>
        public Vector3 GetSeparationVelocity()
        {
            float radius = Config.SeparationRadius;
            if (radius <= 0f || !IsSpacingObstacle)
            {
                return Vector3.zero;
            }

            Vector3 push = Vector3.zero;
            Vector3 position = transform.position;
            int myIndex = active.IndexOf(this);

            for (int i = 0; i < active.Count; i++)
            {
                EnemyController other = active[i];
                if (other == this || other == null || !other.IsSpacingObstacle)
                {
                    continue;
                }

                float dx = position.x - other.transform.position.x;
                float dz = position.z - other.transform.position.z;
                float distance = Mathf.Sqrt(dx * dx + dz * DepthSpacingWeight * dz * DepthSpacingWeight);
                if (distance >= radius)
                {
                    continue;
                }

                Vector3 away = new Vector3(dx, 0f, dz * 0.5f);
                if (away.sqrMagnitude < 0.0001f)
                {
                    // Exactly on top of each other: split along X by list order.
                    away = new Vector3(myIndex < i ? -1f : 1f, 0f, 0f);
                }

                push += away.normalized * (1f - distance / radius);
            }

            float speed = Config.HorizontalSpeed * Config.SeparationStrength;
            return Vector3.ClampMagnitude(push * speed, speed);
        }

        /// <summary>
        /// How far to shift a movement goal away from nearby enemies (up to <see cref="EnemyConfig.SeparationRadius"/>).
        /// Shifting the goal, not just pushing, lets the walk and the spacing agree on where to stop.
        /// </summary>
        public Vector3 GetSeparationOffset()
        {
            float speed = Config.HorizontalSpeed * Config.SeparationStrength;
            return speed > 0f ? GetSeparationVelocity() / speed * Config.SeparationRadius : Vector3.zero;
        }

        /// <summary>True while another enemy is close enough that this one should make room first.</summary>
        public bool IsCrowded => GetSeparationOffset().sqrMagnitude > CrowdedOffset * CrowdedOffset;

        /// <summary>
        /// Shortens a forward step (along <see cref="FacingDirection"/>) so the body stops at arm's length from the
        /// target in its lane, instead of walking into it: characters don't collide with each other.
        /// </summary>
        public float LimitStepTowardTarget(float step)
        {
            if (Target == null)
            {
                return step;
            }

            float targetRadius = Target.TryGetComponent(out CharacterController targetBody)
                ? targetBody.radius * Mathf.Abs(Target.lossyScale.x)
                : DefaultTargetRadius;
            float minGap = BodyRadius + targetRadius;
            Vector3 offset = Target.position - transform.position;
            float ahead = offset.x * FacingDirection;
            if (Mathf.Abs(offset.z) > minGap || ahead <= 0f)
            {
                return step;
            }

            return Mathf.Clamp(step, 0f, Mathf.Max(ahead - minGap, 0f));
        }

        /// <summary>Drifts away from crowding enemies while standing still.</summary>
        public void ApplySpacing(float deltaTime)
        {
            Vector3 drift = GetSeparationVelocity() * IdleSpacingFactor;
            if (drift.sqrMagnitude > 0.0001f)
            {
                Move(drift * deltaTime);
            }
        }

        /// <summary>True while knocked into the air (launched or bouncing).</summary>
        public bool IsLaunched => StateMachine.CurrentState == LaunchedState;

        /// <summary>Alive, enabled and on the floor: counts for other enemies' spacing.</summary>
        private bool IsSpacingObstacle =>
            isActiveAndEnabled && characterController.enabled && !Health.IsDead
            && StateMachine.CurrentState != LaunchedState;

        /// <summary>True when the character controller touched the floor during its last move.</summary>
        public bool IsGrounded => characterController.enabled && characterController.isGrounded;

        /// <summary>Height of the body (the character controller's height, in world units).</summary>
        public float BodyHeight => characterController.height * Mathf.Abs(transform.lossyScale.y);

        /// <summary>Radius of the body (the character controller's radius, in world units).</summary>
        public float BodyRadius => characterController.radius * Mathf.Abs(transform.lossyScale.x);

        /// <summary>The body's capsule in world space: the centers of its two end spheres and its radius.</summary>
        public void GetBodyCapsule(out Vector3 bottom, out Vector3 top, out float radius)
        {
            float scale = Mathf.Abs(transform.lossyScale.y);
            radius = BodyRadius;
            Vector3 center = transform.position + characterController.center * scale;
            float halfSpine = Mathf.Max(characterController.height * scale * 0.5f - radius, 0f);
            bottom = center - Vector3.up * halfSpine;
            top = center + Vector3.up * halfSpine;
        }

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
            Vector3 velocity = new Vector3(vx, 0f, vz) + GetSeparationVelocity();
            velocity = Vector3.ClampMagnitude(velocity, Mathf.Max(Config.HorizontalSpeed, Config.DepthSpeed));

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

        public Transform Body => transform;

        public bool IsScripted => StateMachine.CurrentState == ScriptedState;

        public bool IsScriptedMoving => IsScripted && ScriptedState.IsMoving;

        public bool IsScriptedAnimationPlaying => IsScripted && ScriptedState.IsPlayingAnimation;

        public void BeginScripted()
        {
            if (StateMachine.CurrentState == null)
            {
                StateMachine.Initialize(ScriptedState);
            }
            else if (!IsScripted)
            {
                StateMachine.ChangeState(ScriptedState);
            }
        }

        public void EndScripted()
        {
            if (IsScripted)
            {
                StateMachine.ChangeState(DefaultState);
            }
        }

        public void ScriptedWalkTo(Vector3 point, float speedScale)
        {
            if (IsScripted)
            {
                ScriptedState.WalkTo(point, speedScale);
            }
        }

        public void ScriptedStop()
        {
            if (IsScripted)
            {
                ScriptedState.Stop();
            }
        }

        public void ScriptedTeleport(Vector3 position)
        {
            position.y = GroundY;
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.position = position;
            characterController.enabled = wasEnabled;
        }

        public void ScriptedFace(int direction)
        {
            SetFacing(direction);
        }

        public void ScriptedPlay(int stateHash, float fadeDuration)
        {
            if (IsScripted)
            {
                ScriptedState.PlayOnce(stateHash, fadeDuration);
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

        /// <summary>True once this enemy's death drop has been spawned.</summary>
        public bool HasDropped { get; private set; }

        /// <summary>
        /// Spawns this enemy's death drop (from <see cref="EnemyConfig.Drops"/>) on the floor under the body, hopping
        /// away from the target. Only the first call drops anything.
        /// </summary>
        public void SpawnDeathDrop()
        {
            if (HasDropped)
            {
                return;
            }

            HasDropped = true;
            Vector3 position = transform.position;
            int direction = Target != null && Target.position.x > position.x ? -1 : 1;
            Config.Drops.Spawn(new Vector3(position.x, GroundY, position.z), direction);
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
