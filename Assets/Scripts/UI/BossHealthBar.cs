using Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Health bar at the top of the screen for a boss. The red fill drops right away; a lighter "chip" bar
    /// behind it catches up after a short delay so big hits read clearly.
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        [Tooltip("Root object shown while a boss is tracked.")]
        [SerializeField] private GameObject panel;

        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private Image fill;
        [SerializeField] private Image chip;

        [Tooltip("Time before the chip bar starts catching up, in seconds.")]
        [SerializeField, Min(0f)] private float chipDelay = 0.4f;

        [Tooltip("How fast the chip bar catches up, in fill amount per second.")]
        [SerializeField, Min(0.01f)] private float chipSpeed = 0.6f;

        public EnemyController Boss { get; private set; }

        private float chipTimer;

        private void Awake()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        public void Show(EnemyController boss)
        {
            Hide();
            if (boss == null)
            {
                return;
            }

            Boss = boss;
            Boss.Health.Damaged += OnDamaged;
            Boss.Health.Died += OnDied;
            Boss.Despawned += OnDespawned;

            if (nameLabel != null)
            {
                nameLabel.text = boss.Config.DisplayName;
            }

            SetFill(1f);
            if (chip != null)
            {
                chip.fillAmount = 1f;
            }

            if (panel != null)
            {
                panel.SetActive(true);
            }
        }

        public void Hide()
        {
            if (Boss != null)
            {
                Boss.Health.Damaged -= OnDamaged;
                Boss.Health.Died -= OnDied;
                Boss.Despawned -= OnDespawned;
                Boss = null;
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            Hide();
        }

        private void Update()
        {
            if (chip == null || fill == null)
            {
                return;
            }

            if (chipTimer > 0f)
            {
                chipTimer -= Time.unscaledDeltaTime;
                return;
            }

            chip.fillAmount = Mathf.MoveTowards(chip.fillAmount, fill.fillAmount, chipSpeed * Time.unscaledDeltaTime);
        }

        private void OnDamaged(float amount)
        {
            SetFill(Boss.Health.Current / Boss.Health.Max);
            chipTimer = chipDelay;
        }

        private void OnDied()
        {
            SetFill(0f);
        }

        private void OnDespawned(EnemyController enemy)
        {
            Hide();
        }

        private void SetFill(float amount)
        {
            if (fill != null)
            {
                fill.fillAmount = Mathf.Clamp01(amount);
            }
        }
    }
}
