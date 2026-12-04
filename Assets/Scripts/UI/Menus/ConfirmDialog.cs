using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>A yes / no question over the current menu. Cancel is selected first, so a stray press is harmless.</summary>
    public class ConfirmDialog : MenuPanel
    {
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button cancelButton;

        private UnityAction onConfirm;
        private UnityAction onCancel;

        protected override void Awake()
        {
            base.Awake();
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Cancel);
        }

        /// <summary>Shows <paramref name="message"/>. One of the two callbacks runs when the dialog closes.</summary>
        public void Open(string message, string confirmText, UnityAction confirmed, UnityAction canceled)
        {
            onConfirm = confirmed;
            onCancel = canceled;

            if (messageLabel != null)
            {
                messageLabel.text = message;
            }

            if (confirmLabel != null)
            {
                confirmLabel.text = confirmText;
            }

            Show();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
            }
        }

        public void Confirm()
        {
            Close(onConfirm);
        }

        public void Cancel()
        {
            Close(onCancel);
        }

        private void Close(UnityAction callback)
        {
            if (!IsOpen)
            {
                return;
            }

            onConfirm = null;
            onCancel = null;
            Hide();
            callback?.Invoke();
        }
    }
}
