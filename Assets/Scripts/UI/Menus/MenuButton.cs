using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// Look of a menu item. The selected item turns the accent color, slides right and shows its accent bar.
    /// Hovering with the mouse selects the item, so mouse, keyboard and gamepad share one highlight.
    /// Set the Selectable's own transition to None. Runs on unscaled time so it works while the game is paused.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class MenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] private TMP_Text label;

        [Tooltip("Accent bar, scaled on X from 0 (hidden) to 1 (shown). Set its pivot to the left edge.")]
        [SerializeField] private RectTransform indicator;

        [Tooltip("Optional background that brightens while selected.")]
        [SerializeField] private Graphic background;

        [Tooltip("Moved right by Selected Offset while selected. Usually the label.")]
        [SerializeField] private RectTransform content;

        [SerializeField] private float selectedOffset = 14f;

        [Header("Colors")]
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.7f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.82f, 0.15f, 1f);

        [Tooltip("Label color while marked active (e.g. the open tab) but not selected.")]
        [SerializeField] private Color activeColor = Color.white;

        [SerializeField] private Color disabledColor = new Color(1f, 1f, 1f, 0.22f);
        [SerializeField] private Color backgroundNormal = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color backgroundSelected = new Color(1f, 1f, 1f, 0.06f);

        [Tooltip("How fast the highlight blends in and out.")]
        [SerializeField, Min(0.01f)] private float transitionSpeed = 14f;

        /// <summary>Marks the item as active (e.g. the open tab): it keeps its accent bar while not selected.</summary>
        public bool IsActive { get; private set; }

        private Selectable selectable;
        private Vector2 contentBasePosition;
        private bool isSelected;
        private float highlight;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (content != null)
            {
                contentBasePosition = content.anchoredPosition;
            }
        }

        private void OnEnable()
        {
            isSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            highlight = isSelected ? 1f : 0f;
            Apply();
        }

        private void OnDisable()
        {
            isSelected = false;
            highlight = 0f;
            Apply();
        }

        public void SetActive(bool active)
        {
            IsActive = active;
            Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            isSelected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectable.IsInteractable() && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }

        private void Update()
        {
            float target = isSelected && selectable.IsInteractable() ? 1f : 0f;
            if (Mathf.Approximately(highlight, target))
            {
                Apply();
                return;
            }

            highlight = Mathf.MoveTowards(highlight, target, transitionSpeed * Time.unscaledDeltaTime);
            Apply();
        }

        private void Apply()
        {
            if (selectable == null)
            {
                return;
            }

            bool interactable = selectable.IsInteractable();
            float eased = 1f - (1f - highlight) * (1f - highlight);

            if (label != null)
            {
                Color restColor = IsActive ? activeColor : normalColor;
                label.color = interactable ? Color.Lerp(restColor, selectedColor, eased) : disabledColor;
            }

            if (indicator != null)
            {
                float width = Mathf.Max(eased, IsActive ? 1f : 0f);
                indicator.localScale = new Vector3(width, 1f, 1f);
            }

            if (background != null)
            {
                background.color = Color.Lerp(backgroundNormal, backgroundSelected, eased);
            }

            if (content != null)
            {
                content.anchoredPosition = contentBasePosition + new Vector2(selectedOffset * eased, 0f);
            }
        }
    }
}
