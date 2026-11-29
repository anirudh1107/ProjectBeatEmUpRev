using UnityEngine;

namespace Player
{
    /// <summary>
    /// Moves the player on the X/Z plane in 8 directions using input from <see cref="PlayerInputBehavior"/>.
    /// X (along the stage) and Z (depth / lane) have separate speeds. Also drives facing and the walk animation.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputBehavior))]
    public class PlayerController : MonoBehaviour
    {
        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

        private static readonly Quaternion FacingRightRotation = Quaternion.Euler(0f, 90f, 0f);
        private static readonly Quaternion FacingLeftRotation = Quaternion.Euler(0f, -90f, 0f);

        [Header("Movement")]
        [Tooltip("Speed along the stage (X axis), in units per second.")]
        [SerializeField, Min(0f)] private float horizontalSpeed = 4f;

        [Tooltip("Speed into / out of the floor (Z axis), in units per second.")]
        [SerializeField, Min(0f)] private float depthSpeed = 2.5f;

        [Tooltip("Stick values below this on an axis are treated as zero.")]
        [SerializeField, Range(0f, 1f)] private float inputDeadZone = 0.2f;

        [Header("References")]
        [Tooltip("Animator of the character model. Found in children if left empty.")]
        [SerializeField] private Animator animator;

        /// <summary>Snapped move direction: each axis is -1, 0 or 1 (x = stage X, y = depth Z).</summary>
        public Vector2 MoveDirection { get; private set; }

        /// <summary>1 when facing right (+X), -1 when facing left (-X).</summary>
        public int FacingDirection { get; private set; } = 1;

        public bool IsMoving => MoveDirection != Vector2.zero;

        private CharacterController characterController;
        private PlayerInputBehavior inputBehavior;
        private bool isWalking;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            inputBehavior = GetComponent<PlayerInputBehavior>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            FacingDirection = Vector3.Dot(transform.forward, Vector3.right) >= 0f ? 1 : -1;
        }

        private void OnEnable()
        {
            inputBehavior.MoveChanged += OnMoveChanged;
            inputBehavior.ActionNorthPressed += OnActionNorth;
            inputBehavior.ActionWestPressed += OnActionWest;
            inputBehavior.ActionSouthPressed += OnActionSouth;
            inputBehavior.ActionEastPressed += OnActionEast;

            OnMoveChanged(inputBehavior.MoveInput);
        }

        private void OnDisable()
        {
            inputBehavior.MoveChanged -= OnMoveChanged;
            inputBehavior.ActionNorthPressed -= OnActionNorth;
            inputBehavior.ActionWestPressed -= OnActionWest;
            inputBehavior.ActionSouthPressed -= OnActionSouth;
            inputBehavior.ActionEastPressed -= OnActionEast;

            MoveDirection = Vector2.zero;
            SetWalking(false);
        }

        private void Update()
        {
            Vector2 direction = MoveDirection;
            Vector3 velocity = new Vector3(direction.x * horizontalSpeed, 0f, direction.y * depthSpeed);

            if (velocity != Vector3.zero)
            {
                characterController.Move(velocity * Time.deltaTime);
            }

            UpdateFacing(direction.x);
            SetWalking(IsMoving);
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

        private void UpdateFacing(float horizontalDirection)
        {
            if (horizontalDirection == 0f)
            {
                return;
            }

            int newFacing = horizontalDirection > 0f ? 1 : -1;
            if (newFacing == FacingDirection)
            {
                return;
            }

            FacingDirection = newFacing;
            transform.rotation = FacingDirection > 0 ? FacingRightRotation : FacingLeftRotation;
        }

        private void SetWalking(bool walking)
        {
            if (isWalking == walking || animator == null)
            {
                return;
            }

            isWalking = walking;
            animator.SetBool(IsWalkingHash, isWalking);
        }

        // Action button handlers: placeholders for combat / jump logic.
        private void OnActionNorth()
        {
        }

        private void OnActionWest()
        {
        }

        private void OnActionSouth()
        {
        }

        private void OnActionEast()
        {
        }
    }
}
