using UnityEngine;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// The title screen: New Game, Load (hidden until there is a save system), Settings and Exit. New Game loads the first stage,
    /// Exit asks for confirmation and quits. Cancel (Esc, gamepad B) backs out of the settings and the dialog.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private MenuPanel mainPanel;
        [SerializeField] private SettingsMenu settingsMenu;
        [SerializeField] private ConfirmDialog confirmDialog;

        [Header("Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        [Header("Flow")]
        [Tooltip("Scene loaded by New Game. It must be in the build settings.")]
        [SerializeField] private string gameSceneName = "Stage_01_NeonStreet";

        [SerializeField] private string quitMessage = "Quit the game?";
        [SerializeField] private string quitConfirmText = "QUIT";

        private MenuCancelListener cancelListener;

        private void Awake()
        {
            cancelListener = new MenuCancelListener(OnCancel);

            newGameButton.onClick.AddListener(OnNewGame);
            settingsButton.onClick.AddListener(OnSettings);
            exitButton.onClick.AddListener(OnExit);

            // No save system in the demo: hide Load so keyboard / gamepad navigation skips it.
            loadButton.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            cancelListener.Enable();
            settingsMenu.Closed += OnSettingsClosed;
        }

        private void OnDisable()
        {
            cancelListener.Disable();
            settingsMenu.Closed -= OnSettingsClosed;
        }

        private void Start()
        {
            mainPanel.Show();
        }

        private void OnNewGame()
        {
            if (SceneTransition.IsLoading)
            {
                return;
            }

            mainPanel.SetInteractable(false);
            SceneTransition.Load(gameSceneName);
        }

        private void OnSettings()
        {
            mainPanel.Hide();
            settingsMenu.Show();
        }

        private void OnSettingsClosed()
        {
            mainPanel.Show();
        }

        private void OnExit()
        {
            mainPanel.SetInteractable(false);
            confirmDialog.Open(quitMessage, quitConfirmText, Quit, () => mainPanel.SetInteractable(true));
        }

        private void OnCancel()
        {
            if (SceneTransition.IsLoading)
            {
                return;
            }

            if (confirmDialog.IsOpen)
            {
                confirmDialog.Cancel();
            }
            else if (settingsMenu.IsOpen)
            {
                settingsMenu.Close();
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
