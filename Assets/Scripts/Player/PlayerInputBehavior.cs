using Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Player
{
    /// <summary>
    /// Reads the player's input from the Player action map and exposes it as events.
    /// Move gives a 2D vector; the four action buttons match the controller face buttons
    /// (keyboard I / J / K / L = North / West / South / East). Special is R1 on the gamepad and E on the keyboard,
    /// Pause is Start / Esc. While the game is paused only Pause is reported; movement and guard read as released.
    /// South (crouch) stays held through a pause if the button is still down on resume.
    /// </summary>
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputBehavior : MonoBehaviour
    {
        private const string MoveActionName = "Move";
        private const string ActionNorthName = "ActionNorth";
        private const string ActionWestName = "ActionWest";
        private const string ActionSouthName = "ActionSouth";
        private const string ActionEastName = "ActionEast";
        private const string SpecialActionName = "Special";
        private const string PauseActionName = "Pause";

        public Vector2 MoveInput { get; private set; }

        /// <summary>True while the East button is held (used for hold-to-guard).</summary>
        public bool IsActionEastHeld { get; private set; }

        /// <summary>True while the South button is held (used for hold-to-crouch).</summary>
        public bool IsActionSouthHeld { get; private set; }

        public event UnityAction<Vector2> MoveChanged;
        public event UnityAction ActionNorthPressed;
        public event UnityAction ActionWestPressed;
        public event UnityAction ActionSouthPressed;
        public event UnityAction ActionSouthReleased;
        public event UnityAction ActionEastPressed;
        public event UnityAction ActionEastReleased;
        public event UnityAction SpecialPressed;
        public event UnityAction PausePressed;

        private PlayerInput playerInput;
        private InputAction moveAction;
        private InputAction actionNorth;
        private InputAction actionWest;
        private InputAction actionSouth;
        private InputAction actionEast;
        private InputAction specialAction;
        private InputAction pauseAction;

        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            InputActionAsset actions = playerInput.actions;

            // PlayerInput may use its own copy of the actions, so the saved rebinds are applied here too.
            if (actions != InputSystem.actions)
            {
                InputBindingStore.Apply(actions);
            }

            moveAction = actions.FindAction(MoveActionName, true);
            actionNorth = actions.FindAction(ActionNorthName, true);
            actionWest = actions.FindAction(ActionWestName, true);
            actionSouth = actions.FindAction(ActionSouthName, true);
            actionEast = actions.FindAction(ActionEastName, true);
            specialAction = actions.FindAction(SpecialActionName, true);
            pauseAction = actions.FindAction(PauseActionName, true);
        }

        private void OnEnable()
        {
            moveAction.performed += OnMove;
            moveAction.canceled += OnMove;
            actionNorth.performed += OnActionNorth;
            actionWest.performed += OnActionWest;
            actionSouth.performed += OnActionSouth;
            actionSouth.canceled += OnActionSouthCanceled;
            actionEast.performed += OnActionEast;
            actionEast.canceled += OnActionEastCanceled;
            specialAction.performed += OnSpecial;
            pauseAction.performed += OnPause;
            GamePause.PauseChanged += OnPauseChanged;
        }

        private void OnDisable()
        {
            moveAction.performed -= OnMove;
            moveAction.canceled -= OnMove;
            actionNorth.performed -= OnActionNorth;
            actionWest.performed -= OnActionWest;
            actionSouth.performed -= OnActionSouth;
            actionSouth.canceled -= OnActionSouthCanceled;
            actionEast.performed -= OnActionEast;
            actionEast.canceled -= OnActionEastCanceled;
            specialAction.performed -= OnSpecial;
            pauseAction.performed -= OnPause;
            GamePause.PauseChanged -= OnPauseChanged;

            SetMoveInput(Vector2.zero);
            IsActionEastHeld = false;
            IsActionSouthHeld = false;
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            if (GamePause.IsPaused)
            {
                return;
            }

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

        private void OnActionNorth(InputAction.CallbackContext context)
        {
            if (!GamePause.IsPaused)
            {
                ActionNorthPressed?.Invoke();
            }
        }

        private void OnActionWest(InputAction.CallbackContext context)
        {
            if (!GamePause.IsPaused)
            {
                ActionWestPressed?.Invoke();
            }
        }

        private void OnActionSouth(InputAction.CallbackContext context)
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IsActionSouthHeld = true;
            ActionSouthPressed?.Invoke();
        }

        private void OnActionSouthCanceled(InputAction.CallbackContext context)
        {
            if (!GamePause.IsPaused)
            {
                ReleaseSouth();
            }
        }

        private void ReleaseSouth()
        {
            if (!IsActionSouthHeld)
            {
                return;
            }

            IsActionSouthHeld = false;
            ActionSouthReleased?.Invoke();
        }

        private void OnSpecial(InputAction.CallbackContext context)
        {
            if (!GamePause.IsPaused)
            {
                SpecialPressed?.Invoke();
            }
        }

        private void OnPause(InputAction.CallbackContext context) => PausePressed?.Invoke();

        private void OnActionEast(InputAction.CallbackContext context)
        {
            if (!GamePause.IsPaused)
            {
                SetEastHeld(true);
            }
        }

        private void OnActionEastCanceled(InputAction.CallbackContext context)
        {
            if (!GamePause.IsPaused)
            {
                SetEastHeld(false);
            }
        }

        private void SetEastHeld(bool held)
        {
            if (IsActionEastHeld == held)
            {
                return;
            }

            IsActionEastHeld = held;
            if (held)
            {
                ActionEastPressed?.Invoke();
            }
            else
            {
                ActionEastReleased?.Invoke();
            }
        }

        /// <summary>
        /// Releases held input on pause and picks movement back up on resume. Guard needs a fresh press after
        /// resuming, since gamepad East is also the menu's back button. A crouch held through the pause carries on
        /// if South is still down on resume; a South press made in the menu (gamepad confirm) never starts one.
        /// </summary>
        private void OnPauseChanged(bool paused)
        {
            if (paused)
            {
                SetMoveInput(Vector2.zero);
                SetEastHeld(false);
                return;
            }

            SetMoveInput(moveAction.ReadValue<Vector2>());
            if (!actionSouth.IsPressed())
            {
                ReleaseSouth();
            }
        }
    }
}
