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

        public void RestoreFull()
        {
            Current = maxHealth;
        }
    }
}
