using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI.Menus
{
    /// <summary>
    /// The settings screen: a row of tabs (Controls, Video, Audio, Gameplay) over their content, and a Back
    /// button. Only one tab's content is shown at a time. Cancel goes back unless a rebind is listening.
    /// </summary>
    public class SettingsMenu : MenuPanel
    {
        [Serializable]
        private class Tab
        {
            [SerializeField] private Button button;
            [SerializeField] private GameObject content;

            public Button Button => button;

            public GameObject Content => content;
        }

        [SerializeField] private List<Tab> tabs = new List<Tab>();
        [SerializeField] private Button backButton;
        [SerializeField] private ControlsSettingsTab controlsTab;

        /// <summary>Raised after the menu closes through Back or Cancel.</summary>
        public event UnityAction Closed;

        /// <summary>True while a rebind is listening; the menu can't close then.</summary>
        public bool IsBusy => controlsTab != null && controlsTab.IsBusy;

        protected override void Awake()
        {
            base.Awake();

            for (int i = 0; i < tabs.Count; i++)
            {
                int index = i;
                tabs[i].Button.onClick.AddListener(() => SelectTab(index));
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(Close);
            }
        }

        public override void Show()
        {
            base.Show();
            SelectTab(0);
        }

        public void SelectTab(int index)
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                bool selected = i == index;
                tabs[i].Content.SetActive(selected);

                MenuButton look = tabs[i].Button.GetComponent<MenuButton>();
                if (look != null)
                {
                    look.SetActive(selected);
                }
            }
        }

        /// <summary>Goes back to the previous screen, unless a rebind is listening.</summary>
        public void Close()
        {
            if (!IsOpen || IsBusy)
            {
                return;
            }

            Hide();
            Closed?.Invoke();
        }
    }
}
