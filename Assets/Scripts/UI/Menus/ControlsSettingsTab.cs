using System.Collections;
using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// The Controls tab of the settings: one <see cref="RebindRow"/> per entry, built at runtime. Pressing a key
    /// or button cell listens for a new one; a key already used by another listed action is swapped onto it.
    /// Rebinds are saved through <see cref="InputBindingStore"/> and apply to the project-wide actions.
    /// </summary>
    public class ControlsSettingsTab : MonoBehaviour
    {
        private const string PlayerMapName = "Player";
        private const string SubmitActionPath = "UI/Submit";

        [SerializeField] private RebindRow rowPrefab;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private Button resetButton;

        [Tooltip("Listening stops by itself after this many seconds without input.")]
        [SerializeField, Min(1f)] private float listenTimeout = 8f;

        [SerializeField] private List<RebindEntry> entries = new List<RebindEntry>
        {
            new RebindEntry("Move Up", "Move", "up", false, "Left Stick"),
            new RebindEntry("Move Down", "Move", "down", false, "Left Stick"),
            new RebindEntry("Move Left", "Move", "left", false, "Left Stick"),
            new RebindEntry("Move Right", "Move", "right", false, "Left Stick"),
            new RebindEntry("Punch", "ActionNorth"),
            new RebindEntry("Kick", "ActionWest"),
            new RebindEntry("Crouch", "ActionSouth"),
            new RebindEntry("Guard", "ActionEast"),
            new RebindEntry("Special", "Special"),
        };

        /// <summary>True while listening for a key, and for the frame after, so the cancel press doesn't close the menu.</summary>
        public bool IsBusy => IsRebinding || Time.frameCount - rebindEndFrame <= 1;

        public bool IsRebinding { get; private set; }

        private readonly List<RebindRow> rows = new List<RebindRow>();
        private InputActionRebindingExtensions.RebindingOperation operation;
        private int rebindEndFrame = -10;

        private void Awake()
        {
            BuildRows();
            if (resetButton != null)
            {
                resetButton.onClick.AddListener(ResetToDefaults);
            }
        }

        private void OnEnable()
        {
            RefreshAll();
        }

        private void OnDisable()
        {
            if (operation != null)
            {
                operation.Cancel();
            }
            else if (IsRebinding)
            {
                // Disabled while waiting for the confirm press to be released: the coroutine has stopped.
                IsRebinding = false;
                SetNavigation(true);
            }
        }

        private void BuildRows()
        {
            InputActionAsset actions = InputSystem.actions;
            InputActionMap map = actions != null ? actions.FindActionMap(PlayerMapName) : null;
            if (map == null || rowPrefab == null || rowContainer == null)
            {
                Debug.LogError("ControlsSettingsTab is missing the Player action map, the row prefab or the row container.", this);
                return;
            }

            foreach (RebindEntry entry in entries)
            {
                InputAction action = map.FindAction(entry.ActionName);
                if (action == null)
                {
                    Debug.LogWarning($"ControlsSettingsTab: no '{entry.ActionName}' action in the Player map.", this);
                    continue;
                }

                RebindRow row = Instantiate(rowPrefab, rowContainer);
                row.name = $"Row_{entry.Label}";
                row.Setup(this, entry, action);
                rows.Add(row);
            }
        }

        public void RefreshAll()
        {
            foreach (RebindRow row in rows)
            {
                row.Refresh();
            }
        }

        public void StartRebind(RebindRow row, bool gamepad)
        {
            int bindingIndex = row.GetBindingIndex(gamepad);
            if (IsRebinding || bindingIndex < 0)
            {
                return;
            }

            StartCoroutine(Rebind(row, gamepad, bindingIndex));
        }

        private IEnumerator Rebind(RebindRow row, bool gamepad, int bindingIndex)
        {
            IsRebinding = true;
            row.ShowListening(gamepad);
            SetNavigation(false);

            // Wait for the confirm press to be released, or it would become the new binding.
            InputAction submit = InputSystem.actions != null ? InputSystem.actions.FindAction(SubmitActionPath) : null;
            yield return null;
            while (submit != null && submit.IsPressed())
            {
                yield return null;
            }

            InputAction action = row.Action;
            string previousPath = action.bindings[bindingIndex].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();

            operation = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsHavingToMatchPath(gamepad ? "<Gamepad>" : "<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Gamepad>/start")
                .WithControlsExcluding("<Gamepad>/leftStick")
                .WithControlsExcluding("<Gamepad>/leftStick/*")
                .WithControlsExcluding("<Gamepad>/rightStick")
                .WithControlsExcluding("<Gamepad>/rightStick/*")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithTimeout(listenTimeout)
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op => FinishRebind(row, gamepad, bindingIndex, previousPath, wasEnabled, true))
                .OnCancel(op => FinishRebind(row, gamepad, bindingIndex, previousPath, wasEnabled, false))
                .Start();
        }

        private void FinishRebind(RebindRow row, bool gamepad, int bindingIndex, string previousPath, bool wasEnabled, bool completed)
        {
            operation?.Dispose();
            operation = null;

            InputAction action = row.Action;
            if (completed)
            {
                SwapDuplicate(row, gamepad, action.bindings[bindingIndex].effectivePath, previousPath);
                InputBindingStore.Save(action.actionMap.asset);
            }

            if (wasEnabled)
            {
                action.Enable();
            }

            IsRebinding = false;
            rebindEndFrame = Time.frameCount;
            SetNavigation(true);
            RefreshAll();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(row.GetButton(gamepad).gameObject);
            }
        }

        /// <summary>Gives <paramref name="previousPath"/> to any other listed binding in the same column that now shares <paramref name="newPath"/>.</summary>
        private void SwapDuplicate(RebindRow changedRow, bool gamepad, string newPath, string previousPath)
        {
            int changedIndex = changedRow.GetBindingIndex(gamepad);
            foreach (RebindRow row in rows)
            {
                int index = row.GetBindingIndex(gamepad);
                if (index < 0 || (row.Action == changedRow.Action && index == changedIndex))
                {
                    continue;
                }

                if (string.Equals(row.Action.bindings[index].effectivePath, newPath, System.StringComparison.OrdinalIgnoreCase))
                {
                    row.Action.ApplyBindingOverride(index, previousPath);
                }
            }
        }

        private void ResetToDefaults()
        {
            if (IsRebinding)
            {
                return;
            }

            InputBindingStore.ResetToDefaults(InputSystem.actions);
            RefreshAll();
        }

        private static void SetNavigation(bool enabled)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = enabled;
            }
        }
    }
}
