using FamilyPortrait.Audio;
using FamilyPortrait.UI;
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
        [SerializeField] private Text fullScreenText;
        [SerializeField] private Button back;
        private AudioPreferences preferences;

        internal Button Back => back;
        internal Selectable First => master;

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
            Button opener = UiNavigation.CloneSettingsButton(back, master, music, effects, fullScreen);
            if (opener != null)
            {
                var controlPanel = ControlSettingsPanel.Install(transform, opener);
                opener.onClick.AddListener(() =>
                {
                    Stage02Audio.Active?.PlayUi();
                    controlPanel?.Open();
                });
            }
            foreach (var slider in GetComponentsInChildren<Slider>(true)) AlbumKit.StyleSlider(slider);
            foreach (var button in GetComponentsInChildren<Button>(true))
                MenuPaper.Button(button, button.GetComponentInChildren<Text>(true));
            if (MenuPaper.FindSheet(gameObject) is Image sheet) AlbumKit.Sheet(sheet);
            AccessibilitySettingsPanel.Install(transform, fullScreen, opener, reducedFlashes, back,
                () => Stage02Audio.Active?.PlayUi(), paper: MenuPaper.FindSheet(gameObject)?.sprite);
        }

        internal void Open(AudioPreferences settings)
        {
            preferences = settings;
            master.SetValueWithoutNotify(settings.Master);
            music.SetValueWithoutNotify(settings.Music);
            effects.SetValueWithoutNotify(settings.Effects);
            fullScreen.SetIsOnWithoutNotify(settings.FullScreen);
            fullScreenText.text = StateText(settings.FullScreen);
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
