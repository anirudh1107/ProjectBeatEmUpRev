using Combat;
using Player;
using Player.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// The player's HUD in the top-left corner: portrait, name, score, health bar, special meter and the
    /// hit combo counter. Listens to the player's components and only updates when they raise events.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("Found by the Player tag if left empty.")]
        [SerializeField] private PlayerController player;

        [Header("Portrait")]
        [SerializeField] private Image portrait;

        [Tooltip("Sprite shown in the portrait slot. Leave empty to show the placeholder color.")]
        [SerializeField] private Sprite portraitSprite;

        [SerializeField] private Color placeholderColor = new Color(0.12f, 0.12f, 0.16f, 1f);

        [Header("Name")]
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private string playerName = "PLAYER";

        [Header("Score")]
        [SerializeField] private TMP_Text scoreLabel;

        [Tooltip("Format of the score number, e.g. D6 pads it to 6 digits.")]
        [SerializeField] private string scoreFormat = "D6";

        [Tooltip("Time the displayed score takes to roll up to a new total, in seconds.")]
        [SerializeField, Min(0f)] private float scoreRollDuration = 0.4f;

        [Header("Meters")]
        [SerializeField] private HudBar healthBar;
        [SerializeField] private HudBar specialBar;

        [Tooltip("Flash on the health bar when health is restored.")]
        [SerializeField] private Color healFlashColor = new Color(0.55f, 1f, 0.55f, 1f);

        [Tooltip("Flash on the special meter when it gains points.")]
        [SerializeField] private Color specialFlashColor = new Color(0.75f, 0.95f, 1f, 1f);

        [Tooltip("Flash on the special meter when a special is pressed without enough meter.")]
        [SerializeField] private Color specialDeniedColor = new Color(1f, 0.25f, 0.2f, 1f);

        [Header("Combo")]
        [SerializeField] private ComboCounterDisplay comboCounter;

        private Health health;
        private PlayerScore score;
        private SpecialMeter specialMeter;
        private HitComboCounter hitCombo;

        private int targetScore;
        private float displayedScore;
        private float scoreRollSpeed;

        private void Awake()
        {
            if (player == null)
            {
                GameObject playerObject = GameObject.FindWithTag(PlayerTag);
                if (playerObject != null)
                {
                    player = playerObject.GetComponent<PlayerController>();
                }
            }

            if (player == null)
            {
                Debug.LogError("PlayerHud couldn't find the player.", this);
                return;
            }

            // Fetched directly: PlayerController.Awake may not have run yet.
            health = player.GetComponent<Health>();
            score = player.GetComponent<PlayerScore>();
            specialMeter = player.GetComponent<SpecialMeter>();
            hitCombo = player.GetComponent<HitComboCounter>();
        }

        private void OnEnable()
        {
            if (player == null)
            {
                return;
            }

            health.Damaged += OnDamaged;
            health.Healed += OnHealed;
            health.Died += OnDied;
            player.SpecialDenied += OnSpecialDenied;

            if (score != null)
            {
                score.PointsChanged += OnPointsChanged;
            }

            if (specialMeter != null)
            {
                specialMeter.Changed += OnSpecialChanged;
            }

            if (hitCombo != null)
            {
                hitCombo.CountIncreased += OnComboIncreased;
                hitCombo.ComboBroken += OnComboBroken;
            }
        }

        private void OnDisable()
        {
            if (player == null)
            {
                return;
            }

            health.Damaged -= OnDamaged;
            health.Healed -= OnHealed;
            health.Died -= OnDied;
            player.SpecialDenied -= OnSpecialDenied;

            if (score != null)
            {
                score.PointsChanged -= OnPointsChanged;
            }

            if (specialMeter != null)
            {
                specialMeter.Changed -= OnSpecialChanged;
            }

            if (hitCombo != null)
            {
                hitCombo.CountIncreased -= OnComboIncreased;
                hitCombo.ComboBroken -= OnComboBroken;
            }
        }

        private void Start()
        {
            SetPortrait(portraitSprite);

            if (nameLabel != null)
            {
                nameLabel.text = playerName;
            }

            if (player == null)
            {
                return;
            }

            if (healthBar != null)
            {
                healthBar.SetInstant(health.Current / health.Max);
            }

            if (specialBar != null)
            {
                specialBar.SetInstant(specialMeter != null ? specialMeter.Normalized : 0f);
            }

            targetScore = score != null ? score.Points : 0;
            displayedScore = targetScore;
            DrawScore();

            if (comboCounter != null)
            {
                comboCounter.Hide();
            }
        }

        /// <summary>Puts a sprite in the portrait slot. Null shows the placeholder color.</summary>
        public void SetPortrait(Sprite sprite)
        {
            portraitSprite = sprite;
            if (portrait == null)
            {
                return;
            }

            portrait.sprite = sprite;
            portrait.color = sprite != null ? Color.white : placeholderColor;
            portrait.preserveAspect = sprite != null;
        }

        private void Update()
        {
            if (displayedScore >= targetScore)
            {
                return;
            }

            displayedScore = Mathf.Min(displayedScore + scoreRollSpeed * Time.unscaledDeltaTime, targetScore);
            DrawScore();
        }

        private void OnDamaged(float amount)
        {
            if (healthBar != null)
            {
                healthBar.SetValue(health.Current / health.Max);
            }
        }

        private void OnHealed(float amount)
        {
            if (healthBar != null)
            {
                healthBar.SetValue(health.Current / health.Max);
                healthBar.Flash(healFlashColor);
            }
        }

        private void OnDied()
        {
            if (healthBar != null)
            {
                healthBar.SetValue(0f);
            }
        }

        private void OnPointsChanged(int points)
        {
            targetScore = points;
            float remaining = targetScore - displayedScore;
            if (scoreRollDuration <= 0f || remaining <= 0f)
            {
                displayedScore = targetScore;
                DrawScore();
                return;
            }

            scoreRollSpeed = remaining / scoreRollDuration;
        }

        private void OnSpecialChanged(float current, float max)
        {
            if (specialBar == null)
            {
                return;
            }

            bool gained = current / max > specialBar.Value;
            specialBar.SetValue(current / max);
            if (gained)
            {
                specialBar.Flash(specialFlashColor);
            }
        }

        private void OnSpecialDenied()
        {
            if (specialBar != null)
            {
                specialBar.Flash(specialDeniedColor);
            }
        }

        private void OnComboIncreased(int count)
        {
            if (comboCounter != null)
            {
                comboCounter.ShowCount(count);
            }
        }

        private void OnComboBroken()
        {
            if (comboCounter != null)
            {
                comboCounter.Hide();
            }
        }

        private void DrawScore()
        {
            if (scoreLabel != null)
            {
                scoreLabel.text = Mathf.FloorToInt(displayedScore).ToString(scoreFormat);
            }
        }
    }
}
