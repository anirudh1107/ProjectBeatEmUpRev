using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Shows the player's hit count ("12 HITS"). The number pops on every hit, and the counter disappears
    /// as soon as the combo is broken. Runs on unscaled time so slow motion doesn't affect it.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ComboCounterDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text countLabel;

        [Tooltip("Optional text next to the number, e.g. \"HITS\".")]
        [SerializeField] private TMP_Text hitsLabel;

        [SerializeField] private string singularText = "HIT";
        [SerializeField] private string pluralText = "HITS";

        [Tooltip("The counter stays hidden until the combo reaches this many hits.")]
        [SerializeField, Min(1)] private int minimumHitsToShow = 1;

        [Tooltip("Scale the number jumps to on each hit before settling back.")]
        [SerializeField, Min(1f)] private float popScale = 1.4f;

        [SerializeField, Min(0.01f)] private float popDuration = 0.12f;

        public int Count { get; private set; }

        private CanvasGroup canvasGroup;
        private float popElapsed;
        private bool isPopping;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            Hide();
        }

        /// <summary>Updates the number and pops it. Hidden while below the minimum.</summary>
        public void ShowCount(int count)
        {
            Count = count;
            if (count < minimumHitsToShow)
            {
                Hide();
                return;
            }

            if (countLabel != null)
            {
                countLabel.text = count.ToString();
            }

            if (hitsLabel != null)
            {
                hitsLabel.text = count == 1 ? singularText : pluralText;
            }

            canvasGroup.alpha = 1f;
            popElapsed = 0f;
            isPopping = true;
            SetCountScale(popScale);
        }

        /// <summary>Resets to zero and hides the counter immediately.</summary>
        public void Hide()
        {
            Count = 0;
            isPopping = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }

            SetCountScale(1f);
        }

        private void Update()
        {
            if (!isPopping)
            {
                return;
            }

            popElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(popElapsed / popDuration);
            float eased = 1f - (1f - t) * (1f - t);
            SetCountScale(Mathf.Lerp(popScale, 1f, eased));

            if (t >= 1f)
            {
                isPopping = false;
            }
        }

        private void SetCountScale(float scale)
        {
            if (countLabel != null)
            {
                countLabel.rectTransform.localScale = Vector3.one * scale;
            }
        }
    }
}
