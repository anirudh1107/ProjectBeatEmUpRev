using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Big center-screen text (wave titles, "GO", "STAGE CLEAR"). Each message pops in, holds, then fades out.
    /// Messages queue up and play one after another. Runs on unscaled time so slow motion doesn't affect it.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenAnnouncer : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        [Tooltip("Scale the text starts at before settling to normal size.")]
        [SerializeField, Min(1f)] private float popScale = 1.3f;

        [SerializeField, Min(0f)] private float popDuration = 0.15f;
        [SerializeField, Min(0f)] private float fadeDuration = 0.5f;

        [Tooltip("Hold time used when Show is called without one, in seconds.")]
        [SerializeField, Min(0f)] private float defaultHoldTime = 1.2f;

        /// <summary>True while a message is on screen or queued.</summary>
        public bool IsBusy => isPlaying || queue.Count > 0;

        private readonly struct Message
        {
            public Message(string text, float holdTime)
            {
                Text = text;
                HoldTime = holdTime;
            }

            public string Text { get; }

            public float HoldTime { get; }
        }

        private readonly Queue<Message> queue = new Queue<Message>();
        private CanvasGroup canvasGroup;
        private Message current;
        private bool isPlaying;
        private float elapsed;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        /// <summary>Queues a message. A negative hold time uses the default.</summary>
        public void Show(string text, float holdTime = -1f)
        {
            queue.Enqueue(new Message(text, holdTime < 0f ? defaultHoldTime : holdTime));
            if (!isPlaying)
            {
                PlayNext();
            }
        }

        /// <summary>Removes the current and queued messages.</summary>
        public void Clear()
        {
            queue.Clear();
            isPlaying = false;
            canvasGroup.alpha = 0f;
        }

        private void PlayNext()
        {
            if (queue.Count == 0)
            {
                isPlaying = false;
                canvasGroup.alpha = 0f;
                return;
            }

            current = queue.Dequeue();
            label.text = current.Text;
            elapsed = 0f;
            isPlaying = true;
        }

        private void Update()
        {
            if (!isPlaying || GamePause.IsPaused)
            {
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float total = popDuration + current.HoldTime + fadeDuration;

            float pop = popDuration > 0f ? Mathf.Clamp01(elapsed / popDuration) : 1f;
            float scale = Mathf.Lerp(popScale, 1f, 1f - (1f - pop) * (1f - pop));
            label.rectTransform.localScale = Vector3.one * scale;

            float fadeStart = popDuration + current.HoldTime;
            float alpha = elapsed < fadeStart
                ? pop
                : 1f - Mathf.Clamp01((elapsed - fadeStart) / Mathf.Max(fadeDuration, 0.0001f));
            canvasGroup.alpha = alpha;

            if (elapsed >= total)
            {
                PlayNext();
            }
        }
    }
}
