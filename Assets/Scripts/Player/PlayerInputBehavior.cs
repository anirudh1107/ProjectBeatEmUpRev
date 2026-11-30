using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Player
{
    /// <summary>
    /// Reads the player's input from the Player action map and exposes it as events.
    /// Move gives a 2D vector; the four action buttons match the controller face buttons
    /// (keyboard I / J / K / L = North / West / South / East).
    /// </summary>
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputBehavior : MonoBehaviour
    {
        private const string MoveActionName = "Move";
        private const string ActionNorthName = "ActionNorth";
        private const string ActionWestName = "ActionWest";
        private const string ActionSouthName = "ActionSouth";
        private const string ActionEastName = "ActionEast";

        public Vector2 MoveInput { get; private set; }

        /// <summary>True while the East button is held (used for hold-to-guard).</summary>
        public bool IsActionEastHeld { get; private set; }

        public event UnityAction<Vector2> MoveChanged;
        public event UnityAction ActionNorthPressed;
        public event UnityAction ActionWestPressed;
        public event UnityAction ActionSouthPressed;
        public event UnityAction ActionEastPressed;
        public event UnityAction ActionEastReleased;

        private PlayerInput playerInput;
        private InputAction moveAction;
        private InputAction actionNorth;
        private InputAction actionWest;
        private InputAction actionSouth;
        private InputAction actionEast;

        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            InputActionAsset actions = playerInput.actions;

            moveAction = actions.FindAction(MoveActionName, true);
            actionNorth = actions.FindAction(ActionNorthName, true);
            actionWest = actions.FindAction(ActionWestName, true);
            actionSouth = actions.FindAction(ActionSouthName, true);
            actionEast = actions.FindAction(ActionEastName, true);
        }

        private void OnEnable()
        {
            moveAction.performed += OnMove;
            moveAction.canceled += OnMove;
            actionNorth.performed += OnActionNorth;
            actionWest.performed += OnActionWest;
            actionSouth.performed += OnActionSouth;
            actionEast.performed += OnActionEast;
            actionEast.canceled += OnActionEastCanceled;
        }

        private void OnDisable()
        {
            moveAction.performed -= OnMove;
            moveAction.canceled -= OnMove;
            actionNorth.performed -= OnActionNorth;
            actionWest.performed -= OnActionWest;
            actionSouth.performed -= OnActionSouth;
            actionEast.performed -= OnActionEast;
            actionEast.canceled -= OnActionEastCanceled;

            SetMoveInput(Vector2.zero);
            IsActionEastHeld = false;
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            SetMoveInput(context.ReadValue<Vector2>());
        }

        private void SetMoveInput(Vector2 value)
        {
            if (MoveInput == value)
            {
                return;
            }

            MoveInput = value;
            MoveChanged?.Invoke(MoveInput);
        }

        private void OnActionNorth(InputAction.CallbackContext context) => ActionNorthPressed?.Invoke();

        private void OnActionWest(InputAction.CallbackContext context) => ActionWestPressed?.Invoke();

        private void OnActionSouth(InputAction.CallbackContext context) => ActionSouthPressed?.Invoke();

        private void OnActionEast(InputAction.CallbackContext context)
        {
            IsActionEastHeld = true;
            ActionEastPressed?.Invoke();
        }

        private void OnActionEastCanceled(InputAction.CallbackContext context)
        {
            IsActionEastHeld = false;
            ActionEastReleased?.Invoke();
        }
    }
}
