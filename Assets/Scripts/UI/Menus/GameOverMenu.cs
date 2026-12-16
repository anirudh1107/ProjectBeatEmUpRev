using System.Collections;
using Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// The Game Over screen. When the run ends (<see cref="GameOver.Triggered"/>) it waits a short beat so the
    /// defeat reads, pauses the game, then fades in over a blurred capture of the last frame with Retry (reloads
    /// the current stage) and Main Menu. Retry is selected first. The pause menu can't open while it shows.
    /// </summary>
    public class GameOverMenu : MonoBehaviour
    {
        [Header("Layout")]
        [Tooltip("Fades the whole screen, background included.")]
        [SerializeField] private CanvasGroup root;

        [Tooltip("Shows the blurred capture of the game.")]
        [SerializeField] private RawImage background;

        [SerializeField] private MenuPanel panel;

        [Header("Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Timing")]
        [Tooltip("Real seconds between the end of the run and the screen appearing, so the defeat can be seen.")]
        [SerializeField, Min(0f)] private float showDelay = 1.25f;

        [SerializeField, Min(0f)] private float fadeDuration = 0.35f;

        [Header("Blur")]
        [Tooltip("Material using Hidden/UI/GaussianBlur.")]
        [SerializeField] private Material blurMaterial;

        [SerializeField, Range(0, 4)] private int downsampleSteps = 2;
        [SerializeField, Range(0, 8)] private int blurIterations = 3;
        [SerializeField, Min(0f)] private float blurSpread = 1.5f;

        [Header("Scenes")]
        [Tooltip("Scene loaded by Main Menu. It must be in the build settings.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        public bool IsShowing { get; private set; }

        private RenderTexture blurredFrame;
        private bool choiceMade;

        private void Awake()
        {
            retryButton.onClick.AddListener(OnRetry);
            mainMenuButton.onClick.AddListener(OnMainMenu);

            root.alpha = 0f;
            root.blocksRaycasts = false;
            background.texture = null;
        }

        private void OnEnable()
        {
            GameOver.Triggered += OnGameOver;
        }

        private void OnDisable()
        {
            GameOver.Triggered -= OnGameOver;
        }

        private void OnDestroy()
        {
            ReleaseFrame();
        }

        private void Update()
        {
            if (!IsShowing)
            {
                return;
            }

            float step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
            root.alpha = Mathf.MoveTowards(root.alpha, 1f, step);
        }

        private void OnGameOver(string reason)
        {
            StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            yield return new WaitForSecondsRealtime(showDelay);

            // A scene change may already be on its way (e.g. the stage was left during the beat).
            if (SceneTransition.IsLoading)
            {
                yield break;
            }

            GamePause.Pause();

            // Capture the frozen frame before the screen is visible.
            yield return new WaitForEndOfFrame();
            ReleaseFrame();
            blurredFrame = ScreenBlur.CaptureScreen(blurMaterial, downsampleSteps, blurIterations, blurSpread);
            background.texture = blurredFrame;
            background.uvRect = ScreenBlur.CaptureUvRect;

            IsShowing = true;
            root.blocksRaycasts = true;
            panel.Show();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
            }
        }

        private void OnRetry()
        {
            if (!TryChoose())
            {
                return;
            }

            SceneTransition.Load(SceneManager.GetActiveScene().name);
        }

        private void OnMainMenu()
        {
            if (!TryChoose())
            {
                return;
            }

            SceneTransition.Load(mainMenuSceneName);
        }

        /// <summary>Only the first choice counts; the panel stops taking input while the scene changes.</summary>
        private bool TryChoose()
        {
            if (choiceMade || SceneTransition.IsLoading)
            {
                return false;
            }

            choiceMade = true;
            panel.SetInteractable(false);
            return true;
        }

        private void ReleaseFrame()
        {
            if (blurredFrame == null)
            {
                return;
            }

            if (background != null && background.texture == blurredFrame)
            {
                background.texture = null;
            }

            RenderTexture.ReleaseTemporary(blurredFrame);
            blurredFrame = null;
        }
    }
}
