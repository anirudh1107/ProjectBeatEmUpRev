using Core;
using Dialogue;
using Player;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Dialogue window at the bottom of the screen. Shows a <see cref="DialogueChain"/> one line at a time: the
    /// speaker's portrait and name at the top left and the text typed out under them.
    /// South (K) finishes the typing, then moves to the next line. Holding East (L) fills the skip bar and skips the
    /// rest of the chain. Runs on unscaled time.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class DialogueBox : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Header("Layout")]
        [Tooltip("Panel that slides up as the box opens.")]
        [SerializeField] private RectTransform panel;

        [SerializeField] private Image portrait;

        [Tooltip("Shown in the portrait slot when the speaker has no portrait.")]
        [SerializeField] private Color placeholderColor = new Color(1f, 1f, 1f, 0.15f);

        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text bodyLabel;

        [Tooltip("Shown (bobbing) once the line is fully typed.")]
        [SerializeField] private RectTransform continueIndicator;

        [Header("Skip")]
        [Tooltip("Hint shown when the chain can be skipped (e.g. 'Hold L to skip').")]
        [SerializeField] private GameObject skipHint;

        [Tooltip("Filled image showing how long the skip button has been held.")]
        [SerializeField] private Image skipFill;

        [Tooltip("How long East (L) must be held to skip the whole chain, in seconds.")]
        [SerializeField, Min(0.05f)] private float skipHoldTime = 1f;

        [Header("Timing")]
        [Tooltip("Default typing speed, in characters per second.")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;

        [Tooltip("Presses right after a line appears are ignored for this long, in seconds.")]
        [SerializeField, Min(0f)] private float inputDelay = 0.15f;

        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

        [Tooltip("How far the panel slides up while opening, in pixels.")]
        [SerializeField] private float slideDistance = 40f;

        [Tooltip("Height of the continue indicator's bob, in pixels.")]
        [SerializeField] private float indicatorBob = 6f;

        [Header("Input")]
        [Tooltip("Input source. Found on the player if left empty.")]
        [SerializeField] private PlayerInputBehavior input;

        /// <summary>Raised once when the chain ends (finished or skipped). The box then fades out.</summary>
        public event UnityAction Finished;

        /// <summary>True while a chain is being shown.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>Index of the line on screen.</summary>
        public int LineIndex { get; private set; }

        /// <summary>True while the current line is still being typed out.</summary>
        public bool IsTyping { get; private set; }

        private CanvasGroup canvasGroup;
        private DialogueChain chain;
        private bool canSkipChain;
        private float visibleCharacters;
        private int totalCharacters;
        private float lineSpeed;
        private float lineElapsed;
        private bool isSkipHeld;
        private float skipHeldTime;
        private float openAmount;
        private Vector2 panelBasePosition;
        private Vector2 indicatorBasePosition;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            if (panel != null)
            {
                panelBasePosition = panel.anchoredPosition;
            }

            if (continueIndicator != null)
            {
                indicatorBasePosition = continueIndicator.anchoredPosition;
            }

            if (input == null)
            {
                GameObject playerObject = GameObject.FindWithTag(PlayerTag);
                if (playerObject != null)
                {
                    input = playerObject.GetComponent<PlayerInputBehavior>();
                }
            }

            ApplyOpenAmount();
        }

        private void OnEnable()
        {
            if (input != null)
            {
                input.ActionSouthPressed += OnAdvancePressed;
                input.ActionEastPressed += OnSkipPressed;
                input.ActionEastReleased += OnSkipReleased;
            }
        }

        private void OnDisable()
        {
            if (input != null)
            {
                input.ActionSouthPressed -= OnAdvancePressed;
                input.ActionEastPressed -= OnSkipPressed;
                input.ActionEastReleased -= OnSkipReleased;
            }

            isSkipHeld = false;
        }

        /// <summary>Opens the box and shows the first line of <paramref name="dialogueChain"/>.</summary>
        public void Play(DialogueChain dialogueChain, bool allowSkipChain = true)
        {
            chain = dialogueChain;
            canSkipChain = allowSkipChain;
            isSkipHeld = false;
            skipHeldTime = 0f;
            IsPlaying = true;

            if (skipHint != null)
            {
                skipHint.SetActive(canSkipChain);
            }

            if (chain == null || chain.Count == 0)
            {
                Close();
                return;
            }

            ShowLine(0);
        }

        /// <summary>Finishes typing the current line, or moves to the next line if it's already complete.</summary>
        public void Advance()
        {
            if (!IsPlaying)
            {
                return;
            }

            if (IsTyping)
            {
                RevealAll();
                return;
            }

            if (LineIndex + 1 < chain.Count)
            {
                ShowLine(LineIndex + 1);
            }
            else
            {
                Close();
            }
        }

        /// <summary>Ends the chain straight away.</summary>
        public void SkipChain()
        {
            if (IsPlaying)
            {
                Close();
            }
        }

        private void ShowLine(int index)
        {
            LineIndex = index;
            DialogueLine line = chain.Lines[index];
            DialogueSpeaker speaker = line.Speaker;

            if (nameLabel != null)
            {
                nameLabel.gameObject.SetActive(speaker != null);
                nameLabel.text = speaker != null ? speaker.DisplayName : string.Empty;
                nameLabel.color = speaker != null ? speaker.NameColor : Color.white;
            }

            SetPortrait(speaker);

            bodyLabel.text = line.Text;
            bodyLabel.maxVisibleCharacters = 0;
            bodyLabel.ForceMeshUpdate();
            totalCharacters = bodyLabel.textInfo.characterCount;
            visibleCharacters = 0f;
            lineSpeed = line.CharactersPerSecond > 0f ? line.CharactersPerSecond : charactersPerSecond;
            lineElapsed = 0f;
            IsTyping = totalCharacters > 0;
            if (!IsTyping)
            {
                RevealAll();
            }
        }

        private void SetPortrait(DialogueSpeaker speaker)
        {
            if (portrait == null)
            {
                return;
            }

            Sprite sprite = speaker != null ? speaker.Portrait : null;
            portrait.gameObject.SetActive(speaker != null);
            portrait.sprite = sprite;
            portrait.color = sprite != null ? Color.white : placeholderColor;
            portrait.preserveAspect = sprite != null;
        }

        private void RevealAll()
        {
            IsTyping = false;
            visibleCharacters = totalCharacters;
            bodyLabel.maxVisibleCharacters = totalCharacters;
        }

        private void Close()
        {
            IsPlaying = false;
            IsTyping = false;
            isSkipHeld = false;
            skipHeldTime = 0f;
            chain = null;
            Finished?.Invoke();
        }

        private void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;

            float targetOpen = IsPlaying ? 1f : 0f;
            float fadeStep = fadeDuration > 0f ? deltaTime / fadeDuration : 1f;
            openAmount = Mathf.MoveTowards(openAmount, targetOpen, fadeStep);
            ApplyOpenAmount();

            if (!IsPlaying)
            {
                return;
            }

            lineElapsed += deltaTime;

            if (IsTyping)
            {
                visibleCharacters += lineSpeed * deltaTime;
                bodyLabel.maxVisibleCharacters = Mathf.Min(Mathf.FloorToInt(visibleCharacters), totalCharacters);
                if (visibleCharacters >= totalCharacters)
                {
                    RevealAll();
                }
            }

            UpdateIndicator();
            UpdateSkip(deltaTime);
        }

        private void UpdateIndicator()
        {
            if (continueIndicator == null)
            {
                return;
            }

            bool show = !IsTyping;
            if (continueIndicator.gameObject.activeSelf != show)
            {
                continueIndicator.gameObject.SetActive(show);
            }

            if (show)
            {
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * indicatorBob;
                continueIndicator.anchoredPosition = indicatorBasePosition + new Vector2(0f, bob);
            }
        }

        private void UpdateSkip(float deltaTime)
        {
            if (canSkipChain && isSkipHeld)
            {
                skipHeldTime += deltaTime;
                if (skipHeldTime >= skipHoldTime)
                {
                    SkipChain();
                    return;
                }
            }
            else
            {
                skipHeldTime = Mathf.MoveTowards(skipHeldTime, 0f, deltaTime * 3f);
            }

            if (skipFill != null)
            {
                skipFill.fillAmount = skipHeldTime / skipHoldTime;
            }
        }

        private void ApplyOpenAmount()
        {
            canvasGroup.alpha = openAmount;
            if (panel != null)
            {
                float eased = 1f - (1f - openAmount) * (1f - openAmount);
                panel.anchoredPosition = panelBasePosition - new Vector2(0f, slideDistance * (1f - eased));
            }
        }

        private void OnAdvancePressed()
        {
            if (IsPlaying && lineElapsed >= inputDelay)
            {
                Advance();
            }
        }

        private void OnSkipPressed()
        {
            isSkipHeld = true;
        }

        private void OnSkipReleased()
        {
            isSkipHeld = false;
        }
    }
}
