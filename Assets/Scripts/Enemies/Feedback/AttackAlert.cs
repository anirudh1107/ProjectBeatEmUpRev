using Combat;
using UnityEngine;

namespace Enemies.Feedback
{
    /// <summary>
    /// Warns the player that an attack is coming: a pulsing "!" above the enemy's head, colored by
    /// attack kind, plus an optional aim line along the lane for ranged attacks. Kick warnings use their own color
    /// and can show the icon upside down, so a low attack reads differently from a punch at a glance.
    /// </summary>
    public class AttackAlert : MonoBehaviour
    {
        [Header("Icon")]
        [Tooltip("Root of the \"!\" visual. Kept facing the camera while shown.")]
        [SerializeField] private Transform icon;

        [SerializeField] private Renderer[] iconRenderers;
        [SerializeField] private Material meleeMaterial;
        [SerializeField] private Material rangedMaterial;

        [Tooltip("Material for kick (low attack) warnings. Uses the melee material if left empty.")]
        [SerializeField] private Material kickMaterial;

        [Tooltip("Shows the icon upside down for kicks, as a \"low\" cue on top of the color.")]
        [SerializeField] private bool flipIconForKicks = true;

        [Tooltip("How much the icon grows at the top of each pulse (0.3 = 30%).")]
        [SerializeField, Min(0f)] private float pulseAmount = 0.3f;

        [Tooltip("Pulses per second.")]
        [SerializeField, Min(0f)] private float pulseFrequency = 4f;

        [Header("Aim line (ranged)")]
        [SerializeField] private LineRenderer aimLine;
        [SerializeField] private Color aimStartColor = new Color(1f, 0.85f, 0.1f, 0.6f);
        [SerializeField] private Color aimEndColor = new Color(1f, 0.1f, 0.05f, 0.95f);
        [SerializeField, Min(0f)] private float aimStartWidth = 0.02f;
        [SerializeField, Min(0f)] private float aimEndWidth = 0.08f;

        public bool IsShowing { get; private set; }

        private Vector3 iconBaseScale = Vector3.one;
        private float hideTime = float.PositiveInfinity;
        private float shownAt;
        private Camera viewCamera;
        private bool iconFlipped;

        private static readonly Quaternion FlipRotation = Quaternion.Euler(0f, 0f, 180f);

        /// <summary>The alert kind that warns about <paramref name="attack"/>: kicks get their own, punches the melee one.</summary>
        public static AlertKind KindFor(AttackData attack)
        {
            return attack != null && attack.IsKick ? AlertKind.Kick : AlertKind.Melee;
        }

        /// <summary>The kind of the alert shown last.</summary>
        public AlertKind CurrentKind { get; private set; }

        private void Awake()
        {
            if (icon != null)
            {
                iconBaseScale = icon.localScale;
            }

            HideImmediate();
        }

        /// <summary>Shows the warning icon. It hides itself after <paramref name="duration"/> seconds (0 = until hidden).</summary>
        public void Show(AlertKind kind, float duration)
        {
            Material material = kind switch
            {
                AlertKind.Ranged => rangedMaterial,
                AlertKind.Kick => kickMaterial != null ? kickMaterial : meleeMaterial,
                _ => meleeMaterial
            };

            CurrentKind = kind;
            iconFlipped = kind == AlertKind.Kick && flipIconForKicks;
            if (material != null)
            {
                foreach (Renderer iconRenderer in iconRenderers)
                {
                    iconRenderer.sharedMaterial = material;
                }
            }

            if (icon != null)
            {
                icon.gameObject.SetActive(true);
            }

            IsShowing = true;
            shownAt = Time.time;
            hideTime = duration > 0f ? Time.time + duration : float.PositiveInfinity;
        }

        /// <summary>Shows the aim line from <paramref name="origin"/> along <paramref name="direction"/>.</summary>
        public void ShowAimLine(Vector3 origin, Vector3 direction, float length)
        {
            if (aimLine == null)
            {
                return;
            }

            aimLine.useWorldSpace = true;
            aimLine.positionCount = 2;
            aimLine.SetPosition(0, origin);
            aimLine.SetPosition(1, origin + direction.normalized * length);
            aimLine.enabled = true;
            SetAimProgress(0f);
        }

        /// <summary>Moves the aim line from its start look (0) to its about-to-fire look (1).</summary>
        public void SetAimProgress(float progress)
        {
            if (aimLine == null)
            {
                return;
            }

            float t = Mathf.Clamp01(progress);
            Color color = Color.Lerp(aimStartColor, aimEndColor, t);
            float width = Mathf.Lerp(aimStartWidth, aimEndWidth, t);
            aimLine.startColor = color;
            aimLine.endColor = new Color(color.r, color.g, color.b, color.a * 0.25f);
            aimLine.startWidth = width;
            aimLine.endWidth = width * 0.5f;
        }

        public void Hide()
        {
            HideImmediate();
        }

        private void HideImmediate()
        {
            IsShowing = false;
            hideTime = float.PositiveInfinity;

            if (icon != null)
            {
                icon.gameObject.SetActive(false);
                icon.localScale = iconBaseScale;
            }

            if (aimLine != null)
            {
                aimLine.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (!IsShowing)
            {
                return;
            }

            if (Time.time >= hideTime)
            {
                HideImmediate();
                return;
            }

            if (icon == null)
            {
                return;
            }

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            if (viewCamera != null)
            {
                icon.rotation = iconFlipped ? viewCamera.transform.rotation * FlipRotation : viewCamera.transform.rotation;
            }

            float pulse = 1f + pulseAmount * (0.5f + 0.5f * Mathf.Sin((Time.time - shownAt) * pulseFrequency * Mathf.PI * 2f));
            icon.localScale = iconBaseScale * pulse;
        }
    }
}
