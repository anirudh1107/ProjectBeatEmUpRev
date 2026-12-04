using System.Collections;
using Core;
using Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// In-game pause menu: Resume, Save and Load (not available yet) and Exit to the main menu. Pause (Esc / Start)
    /// opens it: the game is paused, the last frame is captured and blurred behind the menu. Pause or Cancel
    /// closes it again (or backs out of the exit dialog).
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        private enum State
        {
            Closed,
            Capturing,
            Open,
        }

        [Tooltip("Source of the Pause button. Found on the player if left empty.")]
        [SerializeField] private PlayerInputBehavior input;

        [Header("Layout")]
        [Tooltip("Fades the whole menu, background included.")]
        [SerializeField] private CanvasGroup root;

        [Tooltip("Shows the blurred screenshot of the game.")]
        [SerializeField] private RawImage background;

        [SerializeField] private MenuPanel mainPanel;
        [SerializeField] private ConfirmDialog confirmDialog;

        [Header("Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button exitButton;

        [Header("Blur")]
        [Tooltip("Material using Hidden/UI/GaussianBlur.")]
        [SerializeField] private Material blurMaterial;

        [Tooltip("Times the screenshot is halved before blurring.")]
        [SerializeField, Range(0, 4)] private int downsampleSteps = 2;

        [SerializeField, Range(0, 8)] private int blurIterations = 3;
        [SerializeField, Min(0f)] private float blurSpread = 1.5f;

        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

        [Header("Exit")]
        [Tooltip("Scene loaded by Exit. It must be in the build settings.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [SerializeField] private string exitMessage = "Return to the main menu?\nUnsaved progress will be lost.";
        [SerializeField] private string exitConfirmText = "EXIT";

        public bool IsOpen => state != State.Closed;

        private State state;
        private RenderTexture blurredFrame;
        private MenuCancelListener cancelListener;
        private int lastInputFrame = -1;

        private void Awake()
        {
            cancelListener = new MenuCancelListener(OnCancel);

            if (input == null)
            {
                GameObject playerObject = GameObject.FindWithTag(PlayerTag);
                if (playerObject != null)
                {
                    input = playerObject.GetComponent<PlayerInputBehavior>();
                }
            }

            if (input == null)
            {
                Debug.LogError("PauseMenu couldn't find the player's input.", this);
            }

            resumeButton.onClick.AddListener(Close);
            exitButton.onClick.AddListener(OnExit);

            // No save system yet.
            saveButton.interactable = false;
            loadButton.interactable = false;

            root.alpha = 0f;
            root.blocksRaycasts = false;
            background.texture = null;
        }

        private void OnEnable()
        {
            cancelListener.Enable();
            if (input != null)
            {
                input.PausePressed += OnPausePressed;
            }
        }

        private void OnDisable()
        {
            cancelListener.Disable();
            if (input != null)
            {
                input.PausePressed -= OnPausePressed;
            }
        }

        private void OnDestroy()
        {
            ReleaseFrame();

            // Never leave the game paused behind a destroyed menu (a scene change resumes it first).
            if (state != State.Closed && !SceneTransition.IsLoading)
            {
                GamePause.Resume();
            }
        }

        /// <summary>Pauses the game and opens the menu.</summary>
        public void Open()
        {
            if (state != State.Closed || SceneTransition.IsLoading || GamePause.IsPaused)
            {
                return;
            }

            state = State.Capturing;
            root.alpha = 0f;
            GamePause.Pause();
            StartCoroutine(CaptureAndShow());
        }

        /// <summary>Closes the menu and resumes the game.</summary>
        public void Close()
        {
            if (state != State.Open || SceneTransition.IsLoading)
            {
                return;
            }

            state = State.Closed;
            root.blocksRaycasts = false;
            confirmDialog.Hide();
            mainPanel.Hide();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            GamePause.Resume();
        }

        private IEnumerator CaptureAndShow()
        {
            // Capture once the frame is fully drawn (game and HUD), while the menu is still invisible.
            yield return new WaitForEndOfFrame();

            ReleaseFrame();
            RenderTexture capture = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(capture);
            blurredFrame = ScreenBlur.Blur(capture, blurMaterial, downsampleSteps, blurIterations, blurSpread);
            RenderTexture.ReleaseTemporary(capture);

            background.texture = blurredFrame;
            // The capture comes back upside down where UVs start at the top (Direct3D, Metal, Vulkan).
            background.uvRect = SystemInfo.graphicsUVStartsAtTop ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);

            state = State.Open;
            root.blocksRaycasts = true;
            mainPanel.Show();
        }

        private void Update()
        {
            float target = state == State.Open ? 1f : 0f;
            float step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
            root.alpha = Mathf.MoveTowards(root.alpha, target, step);

            if (state == State.Closed && root.alpha <= 0f && blurredFrame != null)
            {
                ReleaseFrame();
            }
        }

        private void OnPausePressed()
        {
            if (!TryConsumeInput())
            {
                return;
            }

            if (state == State.Closed)
            {
                Open();
            }
            else
            {
                Back();
            }
        }

        private void OnCancel()
        {
            if (state == State.Open && TryConsumeInput())
            {
                Back();
            }
        }

        /// <summary>Esc is both Pause and Cancel, so only the first of them counts each frame.</summary>
        private bool TryConsumeInput()
        {
            if (SceneTransition.IsLoading || lastInputFrame == Time.frameCount)
            {
                return false;
            }

            lastInputFrame = Time.frameCount;
            return true;
        }

        private void Back()
        {
            if (state != State.Open)
            {
                return;
            }

            if (confirmDialog.IsOpen)
            {
                confirmDialog.Cancel();
            }
            else
            {
                Close();
            }
        }

        private void OnExit()
        {
            mainPanel.SetInteractable(false);
            confirmDialog.Open(exitMessage, exitConfirmText, ExitToMainMenu, () => mainPanel.SetInteractable(true));
        }

        private void ExitToMainMenu()
        {
            SceneTransition.Load(mainMenuSceneName);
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
