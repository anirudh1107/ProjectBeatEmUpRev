using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// A horizontal meter made of a filled <see cref="Image"/>. When the value drops, an optional lighter "chip"
    /// image behind the fill catches up after a short delay so losses read clearly. Runs on unscaled time.
    /// </summary>
    public class HudBar : MonoBehaviour
    {
        [SerializeField] private Image fill;

        [Tooltip("Optional bar behind the fill that trails it when the value drops.")]
        [SerializeField] private Image chip;

        [Tooltip("Time before the chip bar starts catching up, in seconds.")]
        [SerializeField, Min(0f)] private float chipDelay = 0.4f;

        [Tooltip("How fast the chip bar catches up, in fill amount per second.")]
        [SerializeField, Min(0.01f)] private float chipSpeed = 0.8f;

        [Tooltip("Time a Flash takes to fade back to the fill's own color, in seconds.")]
        [SerializeField, Min(0.01f)] private float flashDuration = 0.35f;

        public float Value { get; private set; } = 1f;

        private float chipTimer;
        private Color fillColor;
        private Color flashColor;
        private float flashTimer;

        private void Awake()
        {
            if (fill != null)
            {
                fillColor = fill.color;
            }
        }

        /// <summary>Briefly tints the fill with <paramref name="color"/>, fading back (e.g. when the bar fills up).</summary>
        public void Flash(Color color)
        {
            if (fill == null)
            {
                return;
            }

            flashColor = color;
            flashTimer = flashDuration;
            fill.color = color;
        }

        /// <summary>Sets the bar to <paramref name="normalized"/> (0-1). A drop leaves the chip to catch up.</summary>
        public void SetValue(float normalized)
        {
            float value = Mathf.Clamp01(normalized);
            bool dropped = value < Value;
            Value = value;

            if (fill != null)
            {
                fill.fillAmount = value;
            }

            if (chip == null)
            {
                return;
            }

            if (dropped)
            {
                chipTimer = chipDelay;
            }
            else
            {
                chip.fillAmount = value;
            }
        }

        /// <summary>Sets the bar and the chip to <paramref name="normalized"/> (0-1) right away.</summary>
        public void SetInstant(float normalized)
        {
            Value = Mathf.Clamp01(normalized);
            chipTimer = 0f;

            if (fill != null)
            {
                fill.fillAmount = Value;
            }

            if (chip != null)
            {
                chip.fillAmount = Value;
            }
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.unscaledDeltaTime;
                fill.color = Color.Lerp(fillColor, flashColor, Mathf.Clamp01(flashTimer / flashDuration));
            }

            if (chip == null || Mathf.Approximately(chip.fillAmount, Value))
            {
                return;
            }

            if (chipTimer > 0f)
            {
                chipTimer -= Time.unscaledDeltaTime;
                return;
            }

            chip.fillAmount = Mathf.MoveTowards(chip.fillAmount, Value, chipSpeed * Time.unscaledDeltaTime);
        }
    }
}
