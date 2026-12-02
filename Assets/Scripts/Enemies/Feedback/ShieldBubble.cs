using Core;
using UnityEngine;

namespace Enemies.Feedback
{
    /// <summary>
    /// The see-through bubble around an enemy protected by a mage's shield. It pulses slowly and pops when a hit
    /// bounces off it. Spawned and removed by <see cref="EnemyController.SetShield"/> / <see cref="EnemyController.ClearShield"/>.
    /// </summary>
    public class ShieldBubble : MonoBehaviour
    {
        [Tooltip("Bubble mesh that pulses and flashes. Uses this object if left empty.")]
        [SerializeField] private Transform visual;

        [Tooltip("Bubble size compared to the body's height.")]
        [SerializeField, Min(0.1f)] private float sizeToHeight = 1.25f;

        [Tooltip("How much the bubble grows and shrinks while idle (0.04 = 4%).")]
        [SerializeField, Min(0f)] private float pulseAmount = 0.04f;

        [Tooltip("Idle pulses per second.")]
        [SerializeField, Min(0f)] private float pulseFrequency = 1.2f;

        [Tooltip("Extra size at the start of a hit flash (0.15 = 15%).")]
        [SerializeField, Min(0f)] private float flashScale = 0.15f;

        [SerializeField, Min(0.01f)] private float flashDuration = 0.25f;

        [Tooltip("Color multiplier at the start of a hit flash.")]
        [SerializeField, Min(1f)] private float flashBrightness = 3f;

        [Tooltip("Effect spawned where a hit bounces off.")]
        [SerializeField] private ParticleSystem hitEffectPrefab;

        [Tooltip("Time the bubble takes to grow in when it appears, in seconds.")]
        [SerializeField, Min(0.01f)] private float appearDuration = 0.2f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer bubbleRenderer;
        private MaterialPropertyBlock propertyBlock;
        private Color baseColor = Color.white;
        private Vector3 baseScale = Vector3.one;
        private float flashTimer;
        private float age;

        /// <summary>Times a hit has bounced off this bubble.</summary>
        public int FlashCount { get; private set; }

        private void Awake()
        {
            if (visual == null)
            {
                visual = transform;
            }

            bubbleRenderer = visual.GetComponentInChildren<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
            if (bubbleRenderer != null && bubbleRenderer.sharedMaterial != null && bubbleRenderer.sharedMaterial.HasProperty(BaseColorId))
            {
                baseColor = bubbleRenderer.sharedMaterial.GetColor(BaseColorId);
            }
        }

        /// <summary>Sizes the bubble around a body of the given height (world units) and centers it on the body.</summary>
        public void FitTo(float bodyHeight)
        {
            float size = bodyHeight * sizeToHeight;
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            baseScale = new Vector3(size / Mathf.Abs(parentScale.x), size / Mathf.Abs(parentScale.y), size / Mathf.Abs(parentScale.z));
            transform.localPosition = new Vector3(0f, bodyHeight * 0.5f / Mathf.Abs(parentScale.y), 0f);
            transform.localScale = baseScale * 0.01f;
            age = 0f;
        }

        /// <summary>Pops the bubble to show a hit bounced off.</summary>
        public void Flash(Vector3 hitFrom)
        {
            FlashCount++;
            flashTimer = flashDuration;

            Vector3 center = transform.position;
            Vector3 toward = hitFrom - center;
            toward.y = 0f;
            float radius = transform.lossyScale.x * 0.5f;
            Vector3 point = toward.sqrMagnitude > 0.0001f ? center + toward.normalized * radius : center;
            EffectSpawner.Spawn(hitEffectPrefab, point);
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float grow = Mathf.Clamp01(age / appearDuration);
            float pulse = 1f + pulseAmount * Mathf.Sin(age * pulseFrequency * Mathf.PI * 2f);

            float flash = 0f;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                flash = Mathf.Clamp01(flashTimer / flashDuration);
            }

            transform.localScale = baseScale * (grow * pulse * (1f + flashScale * flash));

            if (bubbleRenderer != null)
            {
                Color color = baseColor * Mathf.Lerp(1f, flashBrightness, flash);
                color.a = Mathf.Lerp(baseColor.a, Mathf.Min(1f, baseColor.a * 2.5f), flash);
                bubbleRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, color);
                bubbleRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
