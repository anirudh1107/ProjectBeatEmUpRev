using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace UI.Menus
{
    /// <summary>
    /// Calls back when the UI map's Cancel action is pressed (Esc, gamepad B), so a menu can go back a step.
    /// </summary>
    public sealed class MenuCancelListener
    {
        private const string CancelActionPath = "UI/Cancel";

        private readonly UnityAction onCancel;
        private InputAction action;

        public MenuCancelListener(UnityAction cancelled)
        {
            onCancel = cancelled;
        }

        public void Enable()
        {
            if (action == null)
            {
                action = InputSystem.actions != null ? InputSystem.actions.FindAction(CancelActionPath) : null;
                if (action == null)
                {
                    Debug.LogWarning($"No '{CancelActionPath}' action in the project-wide input actions.");
                    return;
                }
            }

            action.performed += OnPerformed;
            if (!action.enabled)
            {
                action.Enable();
            }
        }

        public void Disable()
        {
            if (action != null)
            {
                action.performed -= OnPerformed;
            }
        }

        private void OnPerformed(InputAction.CallbackContext context)
        {
            onCancel?.Invoke();
        }
    }
}
