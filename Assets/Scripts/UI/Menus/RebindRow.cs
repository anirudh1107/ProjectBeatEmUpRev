using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// One line of the controls list: the action's name, its keyboard key and its gamepad button.
    /// Pressing either button asks the <see cref="ControlsSettingsTab"/> to listen for a new one.
    /// </summary>
    public class RebindRow : MonoBehaviour
    {
        public const string KeyboardGroup = "Keyboard&Mouse";
        public const string GamepadGroup = "Gamepad";

        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private Button keyboardButton;
        [SerializeField] private TMP_Text keyboardLabel;
        [SerializeField] private Button gamepadButton;
        [SerializeField] private TMP_Text gamepadLabel;

        [SerializeField] private string listeningKeyboardText = "Press a key";
        [SerializeField] private string listeningGamepadText = "Press a button";
        [SerializeField] private string unboundText = "—";

        public InputAction Action { get; private set; }

        public int KeyboardBindingIndex { get; private set; } = -1;

        public int GamepadBindingIndex { get; private set; } = -1;

        public Button KeyboardButton => keyboardButton;

        public Button GamepadButton => gamepadButton;

        private RebindEntry entry;

        public void Setup(ControlsSettingsTab owner, RebindEntry rebindEntry, InputAction action)
        {
            entry = rebindEntry;
            Action = action;
            nameLabel.text = entry.Label;

            KeyboardBindingIndex = FindBindingIndex(action, KeyboardGroup, entry.CompositePart);
            GamepadBindingIndex = entry.GamepadRebindable ? FindBindingIndex(action, GamepadGroup, entry.CompositePart) : -1;

            keyboardButton.onClick.AddListener(() => owner.StartRebind(this, false));
            gamepadButton.onClick.AddListener(() => owner.StartRebind(this, true));
            keyboardButton.interactable = KeyboardBindingIndex >= 0;
            gamepadButton.interactable = GamepadBindingIndex >= 0;
            Refresh();
        }

        /// <summary>Binding index used for the keyboard (false) or gamepad (true) column, or -1.</summary>
        public int GetBindingIndex(bool gamepad)
        {
            return gamepad ? GamepadBindingIndex : KeyboardBindingIndex;
        }

        public Button GetButton(bool gamepad)
        {
            return gamepad ? gamepadButton : keyboardButton;
        }

        public void Refresh()
        {
            keyboardLabel.text = GetDisplayText(KeyboardBindingIndex, null);
            gamepadLabel.text = GetDisplayText(GamepadBindingIndex, entry.FixedGamepadLabel);
        }

        public void ShowListening(bool gamepad)
        {
            TMP_Text label = gamepad ? gamepadLabel : keyboardLabel;
            label.text = gamepad ? listeningGamepadText : listeningKeyboardText;
        }

        private string GetDisplayText(int bindingIndex, string fallback)
        {
            if (bindingIndex < 0)
            {
                return string.IsNullOrEmpty(fallback) ? unboundText : fallback;
            }

            string text = Action.GetBindingDisplayString(bindingIndex);
            return string.IsNullOrEmpty(text) ? unboundText : text.ToUpperInvariant();
        }

        /// <summary>
        /// First binding of <paramref name="action"/> in <paramref name="group"/>. With a composite part name
        /// (e.g. "up") only parts of a composite with that name match; otherwise only plain bindings do.
        /// </summary>
        public static int FindBindingIndex(InputAction action, string group, string compositePart)
        {
            bool wantsPart = !string.IsNullOrEmpty(compositePart);
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || binding.isPartOfComposite != wantsPart)
                {
                    continue;
                }

                if (wantsPart && !string.Equals(binding.name, compositePart, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (IsInGroup(binding, group))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool IsInGroup(InputBinding binding, string group)
        {
            if (string.IsNullOrEmpty(binding.groups))
            {
                return false;
            }

            foreach (string name in binding.groups.Split(InputBinding.Separator))
            {
                if (name == group)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
