using Combat;
using Core;
using Enemies;
using Player.Combat;
using Player.States;
using UnityEngine;
using UnityEngine.Events;

namespace Player
{
    /// <summary>
    /// The player's state machine context. Owns the components and tunables the states share,
    /// and forwards input, animation events and incoming hits to the active <see cref="PlayerState"/>.
    /// Buttons: North = Punch, West = Kick, East = Defend (hold), South = Crouch (hold) or Dodge (see
    /// <see cref="PlayerCombatConfig.CrouchReplacesDodge"/>), Special = special attack.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputBehavior), typeof(Health))]
    [RequireComponent(typeof(Hitbox))]
    public class PlayerController : MonoBehaviour, IDamageable, IScriptedCharacter
    {
        private static readonly Quaternion FacingRightRotation = Quaternion.Euler(0f, 90f, 0f);
        private static readonly Quaternion FacingLeftRotation = Quaternion.Euler(0f, -90f, 0f);

        [Header("Movement")]
        [Tooltip("Speed along the stage (X axis), in units per second.")]
        [SerializeField, Min(0f)] private float horizontalSpeed = 4f;

        [Tooltip("Speed into / out of the floor (Z axis), in units per second.")]
        [SerializeField, Min(0f)] private float depthSpeed = 2.5f;

        [Tooltip("Stick values below this on an axis are treated as zero.")]
        [SerializeField, Range(0f, 1f)] private float inputDeadZone = 0.2f;

        [Header("Combat")]
        [Tooltip("Attacks, combo routes, defend and dodge tuning.")]
        [SerializeField] private PlayerCombatConfig combatConfig;

        [Header("References")]
        [Tooltip("Animator of the character model. Found in children if left empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Relay on the animator object that forwards animation events. Found on the animator if left empty.")]
        [SerializeField] private AnimationEventRelay animationEventRelay;

        [Tooltip("The player's hurtbox, lowered while crouching. Found in children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;

        /// <summary>Snapped move direction: each axis is -1, 0 or 1 (x = stage X, y = depth Z).</summary>
        public Vector2 MoveDirection { get; private set; }

        /// <summary>1 when facing right (+X), -1 when facing left (-X).</summary>
        public int FacingDirection { get; private set; } = 1;

        public bool IsMoving => MoveDirection != Vector2.zero;

        public float HorizontalSpeed => horizontalSpeed;

        public float DepthSpeed => depthSpeed;

        public PlayerCombatConfig Config => combatConfig;

        public PlayerInputBehavior InputBehavior { get; private set; }

        public Health Health { get; private set; }

        /// <summary>Meter that pays for special attacks. Null if the player has none.</summary>
        public SpecialMeter SpecialMeter { get; private set; }

        public Hitbox Hitbox { get; private set; }

        public ComboTracker Combo { get; private set; }

        public PlayerStateMachine StateMachine { get; private set; }

        public LocomotionState Locomotion { get; private set; }

        public AttackState Attack { get; private set; }

        public DefendState Defend { get; private set; }

        public DodgeState Dodge { get; private set; }

        public CrouchState Crouch { get; private set; }

        /// <summary>True while the hurtbox is lowered for a crouch.</summary>
        public bool IsCrouching { get; private set; }

        public HitStunState HitStun { get; private set; }

        public SpecialAttackState Special { get; private set; }

        /// <summary>Driven by a cutscene: input and hits are ignored.</summary>
        public ScriptedState Scripted { get; private set; }

        /// <summary>Health reached zero: the player is down for good and ignores input and hits.</summary>
        public DefeatedState Defeated { get; private set; }

        public bool IsDefeated => StateMachine.CurrentState == Defeated;

        /// <summary>Raised when the player takes a full hit (not a block, perfect defend or dodge).</summary>
        public event UnityAction<HitInfo> HitTaken;

        /// <summary>Raised when the special button is pressed without enough special meter.</summary>
        public event UnityAction SpecialDenied;

        private CharacterController characterController;
        private bool isWalking;
        private CapsuleCollider hurtboxCapsule;
        private float standingHurtboxHeight;
        private Vector3 standingHurtboxCenter;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            InputBehavior = GetComponent<PlayerInputBehavior>();
            Health = GetComponent<Health>();
            SpecialMeter = GetComponent<SpecialMeter>();
            Hitbox = GetComponent<Hitbox>();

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

            if (combatConfig == null)
            {
                Debug.LogError("PlayerController needs a PlayerCombatConfig.", this);
            }

            if (hurtbox == null)
            {
                hurtbox = GetComponentInChildren<Hurtbox>();
            }

            hurtboxCapsule = hurtbox != null ? hurtbox.GetComponent<CapsuleCollider>() : null;
            if (hurtboxCapsule != null)
            {
                standingHurtboxHeight = hurtboxCapsule.height;
                standingHurtboxCenter = hurtboxCapsule.center;
            }

            FacingDirection = Vector3.Dot(transform.forward, Vector3.right) >= 0f ? 1 : -1;
            GroundY = transform.position.y;

            Combo = new ComboTracker(combatConfig);
            StateMachine = new PlayerStateMachine();
            Locomotion = new LocomotionState(this);
            Attack = new AttackState(this);
            Defend = new DefendState(this);
            Dodge = new DodgeState(this);
            Crouch = new CrouchState(this);
            HitStun = new HitStunState(this);
            Special = new SpecialAttackState(this);
            Scripted = new ScriptedState(this);
            Defeated = new DefeatedState(this);
            StateMachine.Initialize(Locomotion);
        }

        private void OnEnable()
        {
            InputBehavior.MoveChanged += OnMoveChanged;
            InputBehavior.ActionNorthPressed += OnPunchPressed;
            InputBehavior.ActionWestPressed += OnKickPressed;
            InputBehavior.ActionEastPressed += OnDefendPressed;
            InputBehavior.ActionEastReleased += OnDefendReleased;
            InputBehavior.ActionSouthPressed += OnCrouchOrDodgePressed;
            InputBehavior.ActionSouthReleased += OnCrouchOrDodgeReleased;
            InputBehavior.SpecialPressed += OnSpecialPressed;
            Health.Died += OnDied;
            GameOver.Triggered += OnGameOver;

            if (animationEventRelay != null)
            {
                animationEventRelay.HitboxOnRaised += OnHitboxOn;
                animationEventRelay.HitboxOffRaised += OnHitboxOff;
                animationEventRelay.ComboWindowRaised += OnComboWindow;
                animationEventRelay.ActionEndRaised += OnActionEnd;
            }

            OnMoveChanged(InputBehavior.MoveInput);
        }

        private void OnDisable()
        {
            InputBehavior.MoveChanged -= OnMoveChanged;
            InputBehavior.ActionNorthPressed -= OnPunchPressed;
            InputBehavior.ActionWestPressed -= OnKickPressed;
            InputBehavior.ActionEastPressed -= OnDefendPressed;
            InputBehavior.ActionEastReleased -= OnDefendReleased;
            InputBehavior.ActionSouthPressed -= OnCrouchOrDodgePressed;
            InputBehavior.ActionSouthReleased -= OnCrouchOrDodgeReleased;
            InputBehavior.SpecialPressed -= OnSpecialPressed;
            Health.Died -= OnDied;
            GameOver.Triggered -= OnGameOver;

            if (animationEventRelay != null)
            {
                animationEventRelay.HitboxOnRaised -= OnHitboxOn;
                animationEventRelay.HitboxOffRaised -= OnHitboxOff;
                animationEventRelay.ComboWindowRaised -= OnComboWindow;
                animationEventRelay.ActionEndRaised -= OnActionEnd;
            }

            MoveDirection = Vector2.zero;
            SetWalking(false);
        }

        private void Update()
        {
            StateMachine.CurrentState.Tick(Time.deltaTime);
        }

        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (Health.IsDead)
            {
                return HitResult.Ignored;
            }

            return StateMachine.CurrentState.HandleHit(hit);
        }

        private void OnDied()
        {
            if (!IsDefeated)
            {
                StateMachine.ChangeState(Defeated);
            }
        }

        /// <summary>The run ended for another reason (e.g. a timer): stand idle and stop taking input or hits.</summary>
        private void OnGameOver(string reason)
        {
            if (!Health.IsDead)
            {
                BeginScripted();
            }
        }

        /// <summary>Called by the states when a hit lands on the player in full.</summary>
        public void NotifyHitTaken(in HitInfo hit)
        {
            HitTaken?.Invoke(hit);
        }

        /// <summary>Called by the states when a special is pressed without enough meter.</summary>
        public void NotifySpecialDenied()
        {
            SpecialDenied?.Invoke();
        }

        /// <summary>True while the player is fenced into an X range (e.g. during an encounter).</summary>
        public bool HasHorizontalLimits { get; private set; }

        public Vector2 HorizontalLimits { get; private set; }

        /// <summary>Height of the floor the player stands on. Ground movement always pulls back to it.</summary>
        public float GroundY { get; private set; }

        /// <summary>Moves along the floor (X/Z). Any height is pulled back to <see cref="GroundY"/>.</summary>
        public void Move(Vector3 delta)
        {
            delta.y = GroundY - transform.position.y;

            if (HasHorizontalLimits)
            {
                float x = transform.position.x;
                float targetX = Mathf.Clamp(x + delta.x, HorizontalLimits.x, HorizontalLimits.y);
                delta.x = targetX - x;
            }

            characterController.Move(delta);
        }

        /// <summary>
        /// Shortens a forward step (along <see cref="FacingDirection"/>) so the player stops at arm's length from the
        /// nearest standing enemy ahead in the lane: characters don't collide with each other.
        /// </summary>
        public float LimitStepTowardEnemies(float step)
        {
            Vector3 position = transform.position;
            foreach (EnemyController enemy in EnemyController.Active)
            {
                if (enemy == null || enemy.Health.IsDead || enemy.StateMachine.CurrentState == enemy.LaunchedState)
                {
                    continue;
                }

                float minGap = BodyRadius + enemy.BodyRadius;
                Vector3 offset = enemy.transform.position - position;
                float ahead = offset.x * FacingDirection;
                if (Mathf.Abs(offset.z) > minGap || ahead <= 0f)
                {
                    continue;
                }

                step = Mathf.Clamp(step, 0f, Mathf.Max(ahead - minGap, 0f));
            }

            return step;
        }

        /// <summary>Keeps the player between <paramref name="minX"/> and <paramref name="maxX"/> until cleared.</summary>
        public void SetHorizontalLimits(float minX, float maxX)
        {
            HorizontalLimits = new Vector2(Mathf.Min(minX, maxX), Mathf.Max(minX, maxX));
            HasHorizontalLimits = true;
        }

        public void ClearHorizontalLimits()
        {
            HasHorizontalLimits = false;
        }

        /// <summary>
        /// Lowers the hurtbox so its top sits at <see cref="PlayerCombatConfig.CrouchHurtboxTop"/> (high attacks pass
        /// over), or restores the standing hurtbox.
        /// </summary>
        public void SetCrouching(bool crouching)
        {
            if (IsCrouching == crouching || hurtboxCapsule == null)
            {
                return;
            }

            IsCrouching = crouching;
            if (!crouching)
            {
                hurtboxCapsule.height = standingHurtboxHeight;
                hurtboxCapsule.center = standingHurtboxCenter;
                return;
            }

            // Work in the hurtbox's local space; a capsule is never shorter than its diameter.
            Transform box = hurtboxCapsule.transform;
            float scaleY = Mathf.Abs(box.lossyScale.y);
            float top = (transform.position.y + combatConfig.CrouchHurtboxTop - box.position.y) / scaleY;
            float height = Mathf.Max(top, hurtboxCapsule.radius * 2f);
            hurtboxCapsule.height = height;
            hurtboxCapsule.center = new Vector3(standingHurtboxCenter.x, top - height * 0.5f, standingHurtboxCenter.z);
        }

        /// <summary>Half width of the player's collision capsule.</summary>
        public float BodyRadius => characterController.radius;

        /// <summary>Turns to face the direction of horizontal input. Zero input keeps the current facing.</summary>
        public void UpdateFacing(float horizontalDirection)
        {
            if (horizontalDirection == 0f)
            {
                return;
            }

            SetFacing(horizontalDirection > 0f ? 1 : -1);
        }

        public void SetFacing(int direction)
        {
            if (direction == FacingDirection || direction == 0)
            {
                return;
            }

            FacingDirection = direction > 0 ? 1 : -1;
            transform.rotation = FacingDirection > 0 ? FacingRightRotation : FacingLeftRotation;
        }

        public void SetWalking(bool walking)
        {
            if (isWalking == walking || animator == null)
            {
                return;
            }

            isWalking = walking;
            animator.SetBool(PlayerAnimatorIds.IsWalking, isWalking);
        }

        /// <summary>Cross-fades to an animator state from its start.</summary>
        public void PlayAnimation(int stateHash, float fadeDuration)
        {
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(stateHash, fadeDuration, 0, 0f);
            }
        }

        public void SetAttackSpeed(float speed)
        {
            if (animator != null)
            {
                animator.SetFloat(PlayerAnimatorIds.AttackSpeed, speed);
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

        public Transform Body => transform;

        public bool IsScripted => StateMachine.CurrentState == Scripted;

        public bool IsScriptedMoving => IsScripted && Scripted.IsMoving;

        public bool IsScriptedAnimationPlaying => IsScripted && Scripted.IsPlayingAnimation;

        public void BeginScripted()
        {
            if (!IsScripted && !IsDefeated)
            {
                StateMachine.ChangeState(Scripted);
            }
        }

        public void EndScripted()
        {
            if (IsScripted)
            {
                StateMachine.ChangeState(Locomotion);
            }
        }

        public void ScriptedWalkTo(Vector3 point, float speedScale)
        {
            if (IsScripted)
            {
                Scripted.WalkTo(point, speedScale);
            }
        }

        public void ScriptedStop()
        {
            if (IsScripted)
            {
                Scripted.Stop();
            }
        }

        public void ScriptedTeleport(Vector3 position)
        {
            position.y = GroundY;
            characterController.enabled = false;
            transform.position = position;
            characterController.enabled = true;
        }

        public void ScriptedFace(int direction)
        {
            SetFacing(direction);
        }

        public void ScriptedPlay(int stateHash, float fadeDuration)
        {
            if (IsScripted)
            {
                Scripted.PlayOnce(stateHash, fadeDuration);
            }
        }

        private void OnMoveChanged(Vector2 input)
        {
            MoveDirection = new Vector2(SnapAxis(input.x), SnapAxis(input.y));
        }

        private float SnapAxis(float value)
        {
            if (Mathf.Abs(value) < inputDeadZone)
            {
                return 0f;
            }

            return Mathf.Sign(value);
        }

        private void OnPunchPressed() => StateMachine.CurrentState.OnPunch();

        private void OnKickPressed() => StateMachine.CurrentState.OnKick();

        private void OnDefendPressed() => StateMachine.CurrentState.OnDefendPressed();

        private void OnDefendReleased() => StateMachine.CurrentState.OnDefendReleased();

        private void OnCrouchOrDodgePressed() => StateMachine.CurrentState.OnCrouchOrDodgePressed();

        private void OnCrouchOrDodgeReleased() => StateMachine.CurrentState.OnCrouchOrDodgeReleased();

        private void OnSpecialPressed() => StateMachine.CurrentState.OnSpecial();

        private void OnHitboxOn(int stateHash) => StateMachine.CurrentState.OnHitboxOn(stateHash);

        private void OnHitboxOff(int stateHash) => StateMachine.CurrentState.OnHitboxOff(stateHash);

        private void OnComboWindow(int stateHash) => StateMachine.CurrentState.OnComboWindow(stateHash);

        private void OnActionEnd(int stateHash) => StateMachine.CurrentState.OnActionEnd(stateHash);
    }
}
