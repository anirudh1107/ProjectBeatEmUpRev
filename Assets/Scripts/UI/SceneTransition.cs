using System.Collections;
using Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Fades the screen to black, loads a scene and fades back in. The overlay survives the scene change and
    /// removes itself when done. Before loading, a paused game is resumed, the game over state is cleared and
    /// time scale is reset to normal, so the new scene always starts a fresh run.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        private const int SortingOrder = 1000;
        private const float DefaultFadeDuration = 0.35f;

        /// <summary>True from the start of the fade out until the new scene has faded in.</summary>
        public static bool IsLoading { get; private set; }

        private CanvasGroup canvasGroup;

        /// <summary>Starts loading <paramref name="sceneName"/>. Ignored while another load is running.</summary>
        public static void Load(string sceneName, float fadeDuration = DefaultFadeDuration)
        {
            if (IsLoading)
            {
                return;
            }

            GameObject root = new GameObject(nameof(SceneTransition), typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
            DontDestroyOnLoad(root);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.SetParent(root.transform, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = Color.black;

            SceneTransition transition = root.AddComponent<SceneTransition>();
            transition.canvasGroup = root.GetComponent<CanvasGroup>();
            transition.canvasGroup.alpha = 0f;
            transition.canvasGroup.blocksRaycasts = true;
            transition.StartCoroutine(transition.Run(sceneName, fadeDuration));
        }

        private IEnumerator Run(string sceneName, float fadeDuration)
        {
            IsLoading = true;

            yield return Fade(0f, 1f, fadeDuration);

            GamePause.Resume();
            GameOver.Reset();
            Time.timeScale = 1f;

            AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
            if (loading == null)
            {
                Debug.LogError($"SceneTransition couldn't load '{sceneName}'. Is it in the build settings?");
            }
            else
            {
                while (!loading.isDone)
                {
                    yield return null;
                }
            }

            // Let the new scene run its first frame before revealing it.
            yield return null;
            yield return Fade(1f, 0f, fadeDuration);

            IsLoading = false;
            Destroy(gameObject);
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            canvasGroup.alpha = to;
        }

        private void OnDestroy()
        {
            IsLoading = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            IsLoading = false;
        }
    }
}
