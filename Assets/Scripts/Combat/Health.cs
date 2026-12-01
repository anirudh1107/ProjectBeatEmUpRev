using UnityEngine;
using UnityEngine.Events;

namespace Combat
{
    /// <summary>Hit points for any character. Raises events when damaged and when it reaches zero.</summary>
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        public float Max => maxHealth;

        public float Current { get; private set; }

        public bool IsDead => Current <= 0f;

        /// <summary>Raised with the damage actually taken.</summary>
        public event UnityAction<float> Damaged;

        public event UnityAction Died;

        /// <summary>Raised with the health actually restored.</summary>
        public event UnityAction<float> Healed;

        public bool IsFull => Current >= maxHealth;

        /// <summary>Restores up to <paramref name="amount"/>, capped at <see cref="Max"/>. Returns the amount restored.</summary>
        public float Heal(float amount)
        {
            if (amount <= 0f || IsDead || IsFull)
            {
                return 0f;
            }

            float restored = Mathf.Min(amount, maxHealth - Current);
            Current += restored;
            Healed?.Invoke(restored);
            return restored;
        }

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return;
            }

            float taken = Mathf.Min(amount, Current);
            Current -= taken;
            Damaged?.Invoke(taken);

            if (IsDead)
            {
                Died?.Invoke();
            }
        }

        /// <summary>Takes damage but always leaves at least 1 point (e.g. bounces off props and screen edges).</summary>
        public void TakeNonLethalDamage(float amount)
        {
            float allowed = Mathf.Min(amount, Current - 1f);
            if (allowed > 0f)
            {
                TakeDamage(allowed);
            }
        }

        public void RestoreFull()
        {
            Current = maxHealth;
        }
    }
}
