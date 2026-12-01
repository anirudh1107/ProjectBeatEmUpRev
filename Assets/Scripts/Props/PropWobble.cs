using UnityEngine;

namespace Props
{
    /// <summary>
    /// Hit feedback for props: a short shake plus a tilt away from the hit that settles back. Put it on the visual
    /// child so colliders on the root stay still.
    /// </summary>
    public class PropWobble : MonoBehaviour
    {
        [Tooltip("Time the wobble takes to settle, in seconds.")]
        [SerializeField, Min(0.01f)] private float duration = 0.35f;

        [Tooltip("Largest position jitter, in units.")]
        [SerializeField, Min(0f)] private float shakeDistance = 0.05f;

        [Tooltip("Largest tilt away from the hit, in degrees.")]
        [SerializeField, Min(0f)] private float tiltAngle = 9f;

        [Tooltip("Rocking speed of the tilt, in swings per second.")]
        [SerializeField, Min(0f)] private float tiltFrequency = 7f;

        public bool IsPlaying => elapsed < duration;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector3 tiltAxis;
        private float strength;
        private float elapsed = float.MaxValue;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        /// <summary>
        /// Starts a wobble. <paramref name="direction"/> is the world direction of the push (+X or -X),
        /// <paramref name="intensity"/> scales the effect (1 = normal).
        /// </summary>
        public void Play(float direction, float intensity = 1f)
        {
            // Tilt around the depth axis so the top leans along the push.
            Vector3 worldAxis = Vector3.forward * (direction >= 0f ? -1f : 1f);
            tiltAxis = transform.parent != null ? transform.parent.InverseTransformDirection(worldAxis) : worldAxis;
            strength = Mathf.Max(intensity, 0f);
            elapsed = 0f;
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                transform.localPosition = restPosition;
                transform.localRotation = restRotation;
                return;
            }

            float fade = 1f - elapsed / duration;
            fade *= fade;

            Vector3 jitter = Random.insideUnitSphere * (shakeDistance * strength * fade);
            jitter.y = Mathf.Abs(jitter.y) * 0.5f;
            float angle = Mathf.Sin(elapsed * tiltFrequency * Mathf.PI * 2f + Mathf.PI * 0.5f) * tiltAngle * strength * fade;

            transform.localPosition = restPosition + jitter;
            transform.localRotation = Quaternion.AngleAxis(angle, tiltAxis) * restRotation;
        }
    }
}
