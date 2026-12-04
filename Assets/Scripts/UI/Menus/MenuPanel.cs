using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// A screen of a menu. Fades in and out on unscaled time and owns the keyboard / gamepad selection while
    /// it's open and interactable: it selects its default item, remembers the last selected one for when the
    /// panel is shown again, and picks the selection back up if a mouse click clears it.
    /// Save hidden panels inactive; <see cref="Show"/> activates them.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MenuPanel : MonoBehaviour
    {
        [Tooltip("Item selected when the panel opens.")]
        [SerializeField] private Selectable defaultSelection;

        [SerializeField, Min(0f)] private float fadeDuration = 0.15f;

        public bool IsOpen { get; private set; }

        /// <summary>True while the panel is open and accepts input (not covered by a dialog).</summary>
        public bool IsInteractable => IsOpen && acceptsInput;

        private CanvasGroup canvasGroup;
        private GameObject lastSelected;
        private bool acceptsInput = true;
        private float targetAlpha;

        protected virtual void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            ApplyInteractivity();
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            IsOpen = true;
            acceptsInput = true;
            targetAlpha = 1f;
            ApplyInteractivity();
            RestoreSelection();
        }

        public virtual void Hide()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            targetAlpha = 0f;
            ApplyInteractivity();

            if (fadeDuration <= 0f)
            {
                canvasGroup.alpha = 0f;
                gameObject.SetActive(false);
            }
        }

        /// <summary>Stops or restarts input, e.g. while a dialog covers the panel. Restarting restores the selection.</summary>
        public void SetInteractable(bool value)
        {
            acceptsInput = value;
            ApplyInteractivity();
            if (IsInteractable)
            {
                RestoreSelection();
            }
        }

        /// <summary>Selects the last selected item if it can still be used, otherwise the default item.</summary>
        public void RestoreSelection()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            GameObject target = IsUsable(lastSelected) ? lastSelected : null;
            if (target == null && defaultSelection != null)
            {
                target = defaultSelection.gameObject;
            }

            if (target != null)
            {
                eventSystem.SetSelectedGameObject(target);
            }
        }

        protected virtual void Update()
        {
            float step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, step);

            if (!IsOpen)
            {
                if (canvasGroup.alpha <= 0f)
                {
                    gameObject.SetActive(false);
                }

                return;
            }

            if (IsInteractable)
            {
                TrackSelection();
            }
        }

        private void TrackSelection()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            GameObject current = eventSystem.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy && current.transform.IsChildOf(transform))
            {
                lastSelected = current;
            }
            else if (current == null || !current.activeInHierarchy)
            {
                RestoreSelection();
            }
        }

        private bool IsUsable(GameObject candidate)
        {
            if (candidate == null || !candidate.activeInHierarchy)
            {
                return false;
            }

            Selectable selectable = candidate.GetComponent<Selectable>();
            return selectable != null && selectable.interactable;
        }

        private void ApplyInteractivity()
        {
            if (canvasGroup == null)
            {
                return;
            }

            bool interactable = IsInteractable;
            canvasGroup.interactable = interactable;
            canvasGroup.blocksRaycasts = interactable;
        }
    }
}
