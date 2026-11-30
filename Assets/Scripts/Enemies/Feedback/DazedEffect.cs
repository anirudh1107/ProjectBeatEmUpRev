using UnityEngine;

namespace Enemies.Feedback
{
    /// <summary>Stars circling above the head of a dazed enemy.</summary>
    public class DazedEffect : MonoBehaviour
    {
        [Tooltip("Root object of the stars. Shown only while dazed.")]
        [SerializeField] private Transform starsRoot;

        [SerializeField] private Transform[] stars;
        [SerializeField, Min(0f)] private float radius = 0.3f;

        [Tooltip("Orbit speed in degrees per second.")]
        [SerializeField] private float orbitSpeed = 220f;

        [Tooltip("Each star's own spin in degrees per second.")]
        [SerializeField] private float spinSpeed = 360f;

        [SerializeField, Min(0f)] private float bobHeight = 0.04f;

        public bool IsPlaying { get; private set; }

        private float angle;

        private void Awake()
        {
            Stop();
        }

        public void Play()
        {
            IsPlaying = true;
            if (starsRoot != null)
            {
                starsRoot.gameObject.SetActive(true);
            }
        }

        public void Stop()
        {
            IsPlaying = false;
            if (starsRoot != null)
            {
                starsRoot.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!IsPlaying || stars == null || stars.Length == 0)
            {
                return;
            }

            angle += orbitSpeed * Time.deltaTime;
            float step = 360f / stars.Length;

            for (int i = 0; i < stars.Length; i++)
            {
                float a = (angle + step * i) * Mathf.Deg2Rad;
                float bob = Mathf.Sin(a * 2f) * bobHeight;
                stars[i].localPosition = new Vector3(Mathf.Cos(a) * radius, bob, Mathf.Sin(a) * radius);
                stars[i].Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
            }
        }
    }
}
