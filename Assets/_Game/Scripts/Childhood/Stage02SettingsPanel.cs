using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class Stage02SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider master, music, effects;
        [SerializeField] private Toggle fullScreen, reducedFlashes;
        [SerializeField] private Text fullScreenText, reducedFlashesText;
        [SerializeField] private Button back;
        private AudioPreferences preferences;

        internal Button Back => back;

        private void Awake()
        {
            master.onValueChanged.AddListener(value => preferences.SetMaster(value));
            music.onValueChanged.AddListener(value => preferences.SetMusic(value));
            effects.onValueChanged.AddListener(value => preferences.SetEffects(value));
            fullScreen.onValueChanged.AddListener(value =>
            {
                preferences.SetFullScreen(value);
                fullScreenText.text = StateText(value);
            });
            reducedFlashes.onValueChanged.AddListener(value =>
            {
                preferences.SetReducedFlashes(value);
                reducedFlashesText.text = StateText(value);
            });
        }

        internal void Open(AudioPreferences settings)
        {
            preferences = settings;
            master.SetValueWithoutNotify(settings.Master);
            music.SetValueWithoutNotify(settings.Music);
            effects.SetValueWithoutNotify(settings.Effects);
            fullScreen.SetIsOnWithoutNotify(settings.FullScreen);
            fullScreenText.text = StateText(settings.FullScreen);
            bool reduced = AudioPreferences.ReducedFlashes;
            reducedFlashes.SetIsOnWithoutNotify(reduced);
            reducedFlashesText.text = StateText(reduced);
            gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(master.gameObject);
        }

        internal bool Close()
        {
            if (!gameObject.activeSelf)
                return false;
            preferences?.Save();
            gameObject.SetActive(false);
            return true;
        }

        private static string StateText(bool value) => value ? "ВКЛ" : "ВЫКЛ";
    }
}
