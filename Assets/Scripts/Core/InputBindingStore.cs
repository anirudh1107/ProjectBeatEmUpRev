using UnityEngine;
using UnityEngine.InputSystem;

namespace Core
{
    /// <summary>
    /// Saves the player's key rebinds (binding overrides) in PlayerPrefs and applies them to an actions asset.
    /// The saved rebinds are applied to the project-wide actions before the first scene loads.
    /// </summary>
    public static class InputBindingStore
    {
        private const string PrefsKey = "settings.input.bindings";

        /// <summary>Replaces the overrides on <paramref name="actions"/> with the saved ones (none saved clears them).</summary>
        public static void Apply(InputActionAsset actions)
        {
            if (actions == null)
            {
                return;
            }

            actions.RemoveAllBindingOverrides();
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                actions.LoadBindingOverridesFromJson(json);
            }
        }

        /// <summary>Stores the current overrides of <paramref name="actions"/>.</summary>
        public static void Save(InputActionAsset actions)
        {
            if (actions == null)
            {
                return;
            }

            PlayerPrefs.SetString(PrefsKey, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        /// <summary>Removes every rebind from <paramref name="actions"/> and from the saved settings.</summary>
        public static void ResetToDefaults(InputActionAsset actions)
        {
            if (actions != null)
            {
                actions.RemoveAllBindingOverrides();
            }

            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnStartup()
        {
            Apply(InputSystem.actions);
        }
    }
}
