using FamilyPortrait.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SceneTransition transition;
        [SerializeField] private string introScene;
        [SerializeField] private Audio.AudioPreferences settings;
        [SerializeField] private AudioSource navigationSound;
        [SerializeField] private GameObject home;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Selectable firstHomeControl;
        [SerializeField] private Selectable firstSettingsControl;
        [SerializeField] private Selectable firstCreditsControl;
        [SerializeField] private Slider master;
        [SerializeField] private Slider music;
        [SerializeField] private Slider effects;
        [SerializeField] private Toggle fullScreen;
        [SerializeField] private Text fullScreenText;
        [SerializeField] private Toggle reducedFlashes;
        [SerializeField] private Text reducedFlashesText;

        private GameObject currentPanel;

        private void Start()
        {
            master.SetValueWithoutNotify(settings.Master);
            music.SetValueWithoutNotify(settings.Music);
            effects.SetValueWithoutNotify(settings.Effects);
            fullScreen.SetIsOnWithoutNotify(settings.FullScreen);
            SetFullScreenText(settings.FullScreen);
            if (reducedFlashes != null)
            {
                bool enabled = Audio.AudioPreferences.ReducedFlashes;
                reducedFlashes.SetIsOnWithoutNotify(enabled);
                reducedFlashesText.text = enabled ? "ВКЛ" : "ВЫКЛ";
            }
            Show(home, firstHomeControl);
        }

        private void Update()
        {
            if (currentPanel != home && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true))
                Back();
        }

        public void NewGame()
        {
            if (transition.Load(introScene))
                navigationSound.Play();
        }

        public void ShowSettings() => Show(settingsPanel, firstSettingsControl, true);
        public void ShowCredits() => Show(creditsPanel, firstCreditsControl, true);

        public void Back()
        {
            if (currentPanel == settingsPanel)
                settings.Save();

            Show(home, firstHomeControl, true);
        }

        public void FullScreenChanged(bool enabled)
        {
            settings.SetFullScreen(enabled);
            SetFullScreenText(enabled);
        }

        public void ReducedFlashesChanged(bool enabled)
        {
            settings.SetReducedFlashes(enabled);
            reducedFlashesText.text = enabled ? "ВКЛ" : "ВЫКЛ";
        }

        public void Quit()
        {
            settings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Show(GameObject next, Selectable firstControl, bool playSound = false)
        {
            currentPanel = next;
            home.SetActive(next == home);
            settingsPanel.SetActive(next == settingsPanel);
            creditsPanel.SetActive(next == creditsPanel);
            EventSystem.current.SetSelectedGameObject(firstControl.gameObject);
            if (playSound)
                navigationSound.Play();
        }

        private void SetFullScreenText(bool enabled)
        {
            fullScreenText.text = enabled ? "ВКЛ" : "ВЫКЛ";
        }
    }
}
