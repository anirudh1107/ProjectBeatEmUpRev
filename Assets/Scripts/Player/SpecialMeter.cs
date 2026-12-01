using UnityEngine;
using UnityEngine.Events;

namespace Player
{
    /// <summary>
    /// The player's special (mana) meter. Experience collectables fill it through <see cref="Add"/>;
    /// special moves will drain it through <see cref="TrySpend"/>.
    /// </summary>
    public class SpecialMeter : MonoBehaviour
    {
        private const float DebugAmount = 25f;

        [SerializeField, Min(1f)] private float maxValue = 100f;

        [SerializeField, Min(0f)] private float startValue;

        public float Max => maxValue;

        public float Current { get; private set; }

        public float Normalized => Current / maxValue;

        public bool IsFull => Current >= maxValue;

        /// <summary>Raised with the current and max values whenever the meter changes.</summary>
        public event UnityAction<float, float> Changed;

        private void Awake()
        {
            Current = Mathf.Clamp(startValue, 0f, maxValue);
        }

        public void Add(float amount)
        {
            if (amount <= 0f || IsFull)
            {
                return;
            }

            Current = Mathf.Min(Current + amount, maxValue);
            Changed?.Invoke(Current, maxValue);
        }

        /// <summary>Spends <paramref name="amount"/> if the meter holds enough. Returns false otherwise.</summary>
        public bool TrySpend(float amount)
        {
            if (amount < 0f || Current < amount)
            {
                return false;
            }

            Current -= amount;
            Changed?.Invoke(Current, maxValue);
            return true;
        }

        [ContextMenu("Debug: Add 25")]
        private void DebugAdd()
        {
            Add(DebugAmount);
        }

        [ContextMenu("Debug: Spend 25")]
        private void DebugSpend()
        {
            TrySpend(DebugAmount);
        }
    }
}
