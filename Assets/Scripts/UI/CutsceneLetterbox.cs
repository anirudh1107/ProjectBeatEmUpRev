using UnityEngine;

namespace UI
{
    /// <summary>
    /// Cinematic black bars that slide in at the top and bottom of the screen during cutscenes, while the gameplay
    /// HUD fades out. Runs on unscaled time.
    /// </summary>
    public class CutsceneLetterbox : MonoBehaviour
    {
        [Tooltip("Bar anchored to the top edge of the screen.")]
        [SerializeField] private RectTransform topBar;

        [Tooltip("Bar anchored to the bottom edge of the screen.")]
        [SerializeField] private RectTransform bottomBar;

        [Tooltip("Height of each bar when fully shown, in pixels (at the canvas reference resolution).")]
        [SerializeField, Min(0f)] private float barHeight = 110f;

        [Tooltip("Time to slide the bars in or out, in seconds.")]
        [SerializeField, Min(0f)] private float transitionDuration = 0.4f;

        [Tooltip("HUD groups faded out while the bars are shown.")]
        [SerializeField] private CanvasGroup[] hiddenGroups = new CanvasGroup[0];

        /// <summary>True while the bars are shown (or sliding in).</summary>
        public bool IsShown { get; private set; }

        private float amount;

        private void Awake()
        {
            Apply();
        }

        public void Show()
        {
            IsShown = true;
        }

        public void Hide()
        {
            IsShown = false;
        }

        private void Update()
        {
            float target = IsShown ? 1f : 0f;
            if (Mathf.Approximately(amount, target))
            {
                return;
            }

            float step = transitionDuration > 0f ? Time.unscaledDeltaTime / transitionDuration : 1f;
            amount = Mathf.MoveTowards(amount, target, step);
            Apply();
        }

        private void Apply()
        {
            float eased = amount * amount * (3f - 2f * amount);
            SetHeight(topBar, barHeight * eased);
            SetHeight(bottomBar, barHeight * eased);

            foreach (CanvasGroup group in hiddenGroups)
            {
                if (group != null)
                {
                    group.alpha = 1f - eased;
                }
            }
        }

        private static void SetHeight(RectTransform bar, float height)
        {
            if (bar == null)
            {
                return;
            }

            Vector2 size = bar.sizeDelta;
            size.y = height;
            bar.sizeDelta = size;
        }
    }
}
