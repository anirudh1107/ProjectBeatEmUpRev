using System;
using UnityEngine;

namespace UI.Menus
{
    /// <summary>A line of the controls list: which action (or composite part) it rebinds and how it's labelled.</summary>
    [Serializable]
    public class RebindEntry
    {
        [SerializeField] private string label = "Action";

        [Tooltip("Action name in the Player map.")]
        [SerializeField] private string actionName = "ActionNorth";

        [Tooltip("Composite part to rebind (e.g. up / down / left / right for Move). Empty for plain actions.")]
        [SerializeField] private string compositePart;

        [SerializeField] private bool gamepadRebindable = true;

        [Tooltip("Shown in the gamepad column when it can't be rebound (e.g. Left Stick).")]
        [SerializeField] private string fixedGamepadLabel;

        public RebindEntry()
        {
        }

        public RebindEntry(string label, string actionName, string compositePart = "", bool gamepadRebindable = true, string fixedGamepadLabel = "")
        {
            this.label = label;
            this.actionName = actionName;
            this.compositePart = compositePart;
            this.gamepadRebindable = gamepadRebindable;
            this.fixedGamepadLabel = fixedGamepadLabel;
        }

        public string Label => label;

        public string ActionName => actionName;

        public string CompositePart => compositePart;

        public bool GamepadRebindable => gamepadRebindable;

        public string FixedGamepadLabel => fixedGamepadLabel;
    }
}
