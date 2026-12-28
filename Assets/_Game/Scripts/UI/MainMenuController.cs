using FamilyPortrait.Core;
using FamilyPortrait.Challenges;
using FamilyPortrait.Childhood;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Audio;
using FamilyPortrait.Controls;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    [DisallowMultipleComponent]
    public sealed partial class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SceneTransition transition;
        [SerializeField] private string introScene;
        [SerializeField] private Audio.AudioPreferences settings;
        [SerializeField] private AudioSource navigationSound;
        [SerializeField] private AudioSource[] backgroundLoops;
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
        private GameObject previousHomeControl;
        private float[] loopVolumes;
        private bool[] replayMutes;
        private AudioMixerGroup replayMusicOutput;
        private bool starting;
        private ProfileAlbumView archive;
        private ChallengeMenuView challenges;
        private RunHistoryView history;
        private DifficultyMenuView difficultyMenu;
        private DailyRunMenuView dailyMenu;
        private Selectable panelDefault;
        private Text navigationHint;

        private void Start()
        {
            if (backgroundLoops != null)
            {
                loopVolumes = new float[backgroundLoops.Length];
                AudioClip personalMenu = Audio.PersonalScore.Load(Audio.PersonalScore.Menu);
                for (int i = 0; i < backgroundLoops.Length; i++)
                {
                    AudioSource source = backgroundLoops[i];
                    if (source == null)
                        continue;
                    if (source.outputAudioMixerGroup != null && source.outputAudioMixerGroup.name == "Music")
                        replayMusicOutput ??= source.outputAudioMixerGroup;
                    if (personalMenu != null && source.outputAudioMixerGroup != null &&
                        source.outputAudioMixerGroup.name == "Music")
                    {
                        source.Stop();
                        source.clip = personalMenu;
                        source.loop = true;
                        source.Play();
                        personalMenu = null;
                    }
                    loopVolumes[i] = source.volume;
                }
            }
            master.SetValueWithoutNotify(settings.Master);
            music.SetValueWithoutNotify(settings.Music);
            effects.SetValueWithoutNotify(settings.Effects);
            fullScreen.SetIsOnWithoutNotify(settings.FullScreen);
            SetFullScreenText(settings.FullScreen);
            Font heading = home.transform.Find("Title line 1")?.GetComponent<Text>()?.font;
            Sprite paper = AlbumKit.Art.leaf;
            archive = ProfileAlbumView.Create(transform, heading, paper, ShowHistory, Back,
                navigationSound != null ? navigationSound.outputAudioMixerGroup : null,
                replayMusicOutput, SetTransitionReplayActive);
            challenges = ChallengeMenuView.Create(transform, heading, paper, Back, LaunchChallenge);
            history = RunHistoryView.Create(transform, heading, paper, Back, ReplayHistoryRun);
            dailyMenu = DailyRunMenuView.Create(transform, heading, paper, Back, LaunchDailyRun);
            difficultyMenu = new DifficultyMenuView(transform, paper, heading, StartWithDifficulty, Back);
            BuildModes(heading, paper);
            foreach (GameObject page in new[] { archive?.Panel, challenges?.Panel, history?.Panel,
                         dailyMenu?.Panel, difficultyMenu.Panel, modesPanel })
                if (page != null && transition != null && transition.transform.parent == transform)
                    page.transform.SetSiblingIndex(transition.transform.GetSiblingIndex());
            Button back = FindSettingsBack();
            Button opener = UiNavigation.CloneSettingsButton(back, master, music, effects, fullScreen);
            if (opener != null)
            {
                var controlPanel = ControlSettingsPanel.Install(settingsPanel.transform, opener);
                opener.onClick.AddListener(() =>
                {
                    navigationSound?.Play();
                    controlPanel?.Open();
                });
            }
            Button accessibility = AccessibilitySettingsPanel.Install(settingsPanel.transform, fullScreen, opener,
                reducedFlashes, back, () => navigationSound?.Play(), heading, paper);
            StyleSettingsPages(heading, back, opener, accessibility);
            MakeNavigationHint();
            UiNavigation.Prepare();
            Selectable startingSelection = PrepareContinueButton();
            PaperSounds.Bind(transform, navigationSound?.outputAudioMixerGroup);
            BuildCover();
            Show(home, startingSelection);
        }

        private void SetTransitionReplayActive(bool active)
        {
            if (backgroundLoops == null)
                return;
            if (active && replayMutes == null)
            {
                replayMutes = new bool[backgroundLoops.Length];
                for (int i = 0; i < backgroundLoops.Length; i++)
                {
                    if (backgroundLoops[i] == null) continue;
                    replayMutes[i] = backgroundLoops[i].mute;
                    backgroundLoops[i].mute = true;
                }
            }
            else if (!active && replayMutes != null)
            {
                for (int i = 0; i < backgroundLoops.Length; i++)
                    if (backgroundLoops[i] != null) backgroundLoops[i].mute = replayMutes[i];
                replayMutes = null;
            }
        }

        private void Update()
        {
#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (PreviewConsumesMenuInput)
                return;
#endif
            if (starting)
            {
                if (navigationHint != null) navigationHint.enabled = false;
                float gain = 1f - Mathf.SmoothStep(0f, 1f, transition.ExitProgress);
                for (int i = 0; loopVolumes != null && i < loopVolumes.Length; i++)
                    if (backgroundLoops[i] != null)
                        backgroundLoops[i].volume = loopVolumes[i] * gain;
                return;
            }
            Drift();
            TickCheckpointMenu();
            if (navigationHint != null)
            {
                string hint = UiNavigation.Hint(currentPanel != home);
                if (navigationHint.text != hint) navigationHint.text = hint;
                navigationHint.enabled = !ControlSettingsPanel.IsOpen && !AccessibilitySettingsPanel.IsOpen;
            }
            if (ControlSettingsPanel.IsCapturing)
                return;
            if (currentPanel != home && GameControls.Pressed(ControlAction.Back))
            {
                Back();
                return;
            }
            if (AccessibilitySettingsPanel.IsOpen)
                AccessibilitySettingsPanel.Tick();
            else if (ControlSettingsPanel.IsOpen || currentPanel == archive?.Panel && archive.DetailOpen)
                UiNavigation.Tick(null);
            else if (currentPanel != null && currentPanel == challenges?.Panel)
            {
                challenges.Tick();
                UiNavigation.Tick(currentPanel.transform, challenges.First);
            }
            else if (currentPanel != null && currentPanel == history?.Panel)
            {
                history.Tick();
                UiNavigation.Tick(currentPanel.transform, history.First);
            }
            else if (currentPanel != null && currentPanel == dailyMenu?.Panel)
            {
                dailyMenu.Tick();
                UiNavigation.Tick(currentPanel.transform, dailyMenu.First);
            }
            else if (currentPanel != null)
                UiNavigation.Tick(currentPanel.transform, currentPanel == archive?.Panel ? archive.First : panelDefault);
        }

        public void NewGame()
        {
            if (starting || difficultyMenu == null)
                return;
            IntroLoadingOverlay.PreparePrint();
            ResetNewRunConfirmation();
            Show(difficultyMenu.Panel, difficultyMenu.First, true);
        }

        private void StartWithDifficulty(RunDifficulty difficulty)
        {
            if (starting || currentPanel != difficultyMenu.Panel || !ConfirmNewCheckpointRun(difficulty) ||
                !transition.LoadIntro(introScene, () =>
                {
                    if (!PrepareNewCheckpointRun())
                        return false;
                    PendingRunDifficulty.Set(difficulty);
                    return true;
                }))
                return;
            starting = true;
            EventSystem.current?.SetSelectedGameObject(null);
            navigationSound?.Play();
        }

        public void ShowSettings() => Show(settingsPanel, firstSettingsControl, true);
        public void ShowCredits() => Show(creditsPanel, firstCreditsControl, true);

        public void ShowArchive()
        {
            if (archive == null || starting)
                return;
            archive.Refresh();
            Show(archive.Panel, archive.First, true);
        }

        public void ShowChallenges()
        {
            if (challenges == null || starting)
                return;
            challenges.Refresh();
            OpenModePage(challenges.Panel, challenges.First, challengeEntry);
        }

        public void ShowHistory()
        {
            if (history == null || starting)
                return;
            history.Refresh();
            Show(history.Panel, history.First, true);
        }

        public void ShowDailyRun()
        {
            if (dailyMenu == null || starting)
                return;
            dailyMenu.Refresh();
            OpenModePage(dailyMenu.Panel, dailyMenu.First, dailyEntry);
        }

        private bool LaunchDailyRun(DailyRunRecipe recipe, DailyMenuAction action)
        {
            if (starting || !transition.LoadPrepared(PendingRunCheckpoint.ChildhoodScene, () =>
                action switch
                {
                    DailyMenuAction.Start => DailyRunLaunch.PrepareNew(recipe),
                    DailyMenuAction.Resume => DailyRunLaunch.PrepareContinue(recipe),
                    DailyMenuAction.Practice => DailyRunLaunch.PreparePractice(recipe),
                    _ => false
                }))
                return false;
            starting = true;
            EventSystem.current?.SetSelectedGameObject(null);
            navigationSound?.Play();
            return true;
        }

        private bool ReplayHistoryRun(RunReport report)
        {
            if (starting || !transition.LoadPrepared(PendingRunCheckpoint.ChildhoodScene, () =>
                    RunHistoryReplay.Prepare(report)))
                return false;
            starting = true;
            EventSystem.current?.SetSelectedGameObject(null);
            navigationSound?.Play();
            return true;
        }

        private bool LaunchChallenge(ChallengeDefinition trial, bool continuing)
        {
            if (starting || !transition.LoadPrepared(PendingRunCheckpoint.ChildhoodScene, () =>
                    continuing ? ChallengeLaunch.PrepareContinue(trial.Id) : ChallengeLaunch.PrepareNew(trial.Id)))
                return false;
            starting = true;
            EventSystem.current?.SetSelectedGameObject(null);
            navigationSound?.Play();
            return true;
        }

        public void Back()
        {
            if (AccessibilitySettingsPanel.TryClose() || ControlSettingsPanel.IsCapturing || ControlSettingsPanel.TryClose())
                return;
            if (archive != null && currentPanel == archive.Panel && archive.CloseDetail())
                return;
            if (challenges != null && currentPanel == challenges.Panel && challenges.CancelConfirmation())
                return;
            if (currentPanel != null && (currentPanel == challenges?.Panel || currentPanel == dailyMenu?.Panel))
            {
                Show(modesPanel, lastModeFocus != null ? lastModeFocus : firstMode, true);
                return;
            }
            if (currentPanel != null && currentPanel == history?.Panel && archive != null)
            {
                Show(archive.Panel, archive.HistoryTarget, true);
                return;
            }
            if (currentPanel == creditsPanel)
            {
                Show(settingsPanel, creditsEntry != null ? creditsEntry : firstSettingsControl, true);
                return;
            }
            if (currentPanel == settingsPanel)
                settings.Save();
            if (currentPanel == difficultyMenu?.Panel)
                ResetNewRunConfirmation();

            Selectable previous = previousHomeControl != null ? previousHomeControl.GetComponent<Selectable>() : null;
            Show(home, previous != null ? previous : firstHomeControl, true);
        }

        public void FullScreenChanged(bool enabled)
        {
            settings.SetFullScreen(enabled);
            SetFullScreenText(enabled);
        }

        public void ReducedFlashesChanged(bool enabled)
        {
            settings.SetReducedFlashes(enabled);
            if (reducedFlashesText != null)
                reducedFlashesText.text = enabled ? "ВКЛ" : "ВЫКЛ";
        }

        public void Quit()
        {
            if (starting)
                return;
            settings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Show(GameObject next, Selectable firstControl, bool playSound = false)
        {
            if (starting)
                return;
            if (currentPanel == home && next != home)
                previousHomeControl = EventSystem.current?.currentSelectedGameObject;
            currentPanel = next;
            panelDefault = firstControl;
            home.SetActive(next == home);
            settingsPanel.SetActive(next == settingsPanel);
            creditsPanel.SetActive(next == creditsPanel);
            if (modesPanel != null)
                modesPanel.SetActive(next == modesPanel);
            if (archive != null)
                archive.Panel.SetActive(next == archive.Panel);
            if (challenges != null)
                challenges.Panel.SetActive(next == challenges.Panel);
            if (difficultyMenu != null)
                difficultyMenu.Panel.SetActive(next == difficultyMenu.Panel);
            if (dailyMenu != null)
                dailyMenu.Panel.SetActive(next == dailyMenu.Panel);
            if (history != null)
            {
                if (next != history.Panel)
                    history.Hide();
                history.Panel.SetActive(next == history.Panel);
            }
            EventSystem.current?.SetSelectedGameObject(firstControl != null ? firstControl.gameObject : null);
            shade.enabled = next != home && next != settingsPanel && next != creditsPanel;
            if (playSound) PaperSounds.Play(true);
        }

        private void OnDestroy()
        {
            if (coverLight) Destroy(coverLight);
            IntroLoadingOverlay.ReleasePrint();
            history?.Hide();
        }

        private Button FindSettingsBack()
        {
            foreach (Button button in settingsPanel.GetComponentsInChildren<Button>(true))
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    if (button.onClick.GetPersistentMethodName(i) == nameof(Back))
                        return button;
            return null;
        }

        private void MakeNavigationHint()
        {
            navigationHint = new GameObject("Подсказки навигации", typeof(RectTransform)).AddComponent<Text>();
            navigationHint.transform.SetParent(transform, false);
            var rect = navigationHint.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(0, -427);
            rect.sizeDelta = new Vector2(810f, 26f);
            navigationHint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            navigationHint.fontSize = 17;
            navigationHint.resizeTextForBestFit = true;
            navigationHint.resizeTextMinSize = 13;
            navigationHint.resizeTextMaxSize = 17;
            navigationHint.alignment = TextAnchor.MiddleCenter;
            navigationHint.gameObject.AddComponent<Shadow>();
            navigationHint.color = new Color32(210, 192, 163, 235);
            navigationHint.raycastTarget = false;
        }

        private void SetFullScreenText(bool enabled)
        {
            fullScreenText.text = enabled ? "ВКЛ" : "ВЫКЛ";
        }
    }
}
