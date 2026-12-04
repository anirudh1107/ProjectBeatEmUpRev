using Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace Level
{
    /// <summary>
    /// Finisher effect for the last enemy of a wave: slows time and cuts to a close-up camera framing the
    /// attacker and the victim, then restores everything. Runs on real (unscaled) time.
    /// </summary>
    public class KillCam : MonoBehaviour
    {
        [Tooltip("Close-up camera, inactive until a finisher plays. It follows the focus point.")]
        [SerializeField] private CinemachineCamera killCamera;

        [Tooltip("Point the close-up camera follows: kept between attacker and victim.")]
        [SerializeField] private Transform focusPoint;

        [Tooltip("Brain whose blend and time settings are changed during the finisher. Found on the main camera if empty.")]
        [SerializeField] private CinemachineBrain brain;

        [Tooltip("Screen edges frozen at the gameplay view while the close-up plays. Uses ScreenBounds.Current if empty.")]
        [SerializeField] private ScreenBounds screenBounds;

        [SerializeField, Range(0.01f, 1f)] private float slowTimeScale = 0.2f;

        [Tooltip("Length of the finisher in real seconds.")]
        [SerializeField, Min(0f)] private float duration = 1.2f;

        [Tooltip("Blend time in and out of the close-up, in real seconds.")]
        [SerializeField, Min(0f)] private float blendTime = 0.2f;

        [Tooltip("Height of the focus point above the characters' feet.")]
        [SerializeField] private float focusHeight = 1.1f;

        public bool IsPlaying { get; private set; }

        private Transform victim;
        private Transform attacker;
        private UnityAction onFinished;
        private float timer;
        private float restoreTimer;
        private float defaultFixedDeltaTime;
        private CinemachineBlendDefinition savedBlend;
        private bool savedIgnoreTimeScale;
        private bool brainOverridden;

        private void Awake()
        {
            defaultFixedDeltaTime = Time.fixedDeltaTime;

            if (brain == null && Camera.main != null)
            {
                brain = Camera.main.GetComponent<CinemachineBrain>();
            }

            if (killCamera != null)
            {
                killCamera.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (screenBounds == null)
            {
                screenBounds = ScreenBounds.Current;
            }
        }

        private void OnDisable()
        {
            if (IsPlaying)
            {
                Finish();
            }

            RestoreBrain();
        }

        /// <summary>Plays the finisher on <paramref name="target"/>; <paramref name="finished"/> runs when it ends.</summary>
        public void Play(Transform target, Transform source, UnityAction finished)
        {
            if (IsPlaying)
            {
                Finish();
            }

            victim = target;
            attacker = source;
            onFinished = finished;
            timer = duration;
            IsPlaying = true;

            if (screenBounds != null)
            {
                screenBounds.Freeze();
            }

            OverrideBrain();
            UpdateFocus();

            if (killCamera != null)
            {
                killCamera.gameObject.SetActive(true);
                killCamera.Prioritize();
            }

            Time.timeScale = slowTimeScale;
            Time.fixedDeltaTime = defaultFixedDeltaTime * slowTimeScale;
        }

        private void LateUpdate()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (IsPlaying)
            {
                UpdateFocus();
                timer -= Time.unscaledDeltaTime;
                if (timer <= 0f)
                {
                    Finish();
                }
            }
            else if (restoreTimer > 0f)
            {
                // Keep the quick, unscaled blend until the camera has blended back.
                restoreTimer -= Time.unscaledDeltaTime;
                if (restoreTimer <= 0f)
                {
                    RestoreBrain();
                }
            }
        }

        private void UpdateFocus()
        {
            if (focusPoint == null)
            {
                return;
            }

            Vector3 a = attacker != null ? attacker.position : (victim != null ? victim.position : focusPoint.position);
            Vector3 b = victim != null ? victim.position : a;
            Vector3 middle = (a + b) * 0.5f;
            focusPoint.position = new Vector3(middle.x, Mathf.Min(a.y, b.y) + focusHeight, middle.z);
        }

        private void Finish()
        {
            IsPlaying = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = defaultFixedDeltaTime;

            if (screenBounds != null)
            {
                screenBounds.Unfreeze();
            }

            if (killCamera != null)
            {
                killCamera.gameObject.SetActive(false);
            }

            restoreTimer = blendTime + 0.1f;

            UnityAction callback = onFinished;
            onFinished = null;
            victim = null;
            attacker = null;
            callback?.Invoke();
        }

        private void OverrideBrain()
        {
            if (brain == null || brainOverridden)
            {
                return;
            }

            savedBlend = brain.DefaultBlend;
            savedIgnoreTimeScale = brain.IgnoreTimeScale;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendTime);
            brain.IgnoreTimeScale = true;
            brainOverridden = true;
        }

        private void RestoreBrain()
        {
            if (brain == null || !brainOverridden)
            {
                return;
            }

            brain.DefaultBlend = savedBlend;
            brain.IgnoreTimeScale = savedIgnoreTimeScale;
            brainOverridden = false;
        }
    }
}
