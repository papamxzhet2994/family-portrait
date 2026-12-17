#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class AccessibilityMenuPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private const string Prefix = "FamilyPortrait.Accessibility.", InputPrefs = "family-portrait.controls.v1";
        private const string CheckpointRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string PreviewSeed = "FamilyPortrait.FloorPreview.Seed";
        private const string HasPreviewSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private string directory, previousRoot, previousInput;
        private int oldSeed;
        private bool hadInput, hadSeed;
        private readonly Dictionary<string, float?> floats = new();
        private readonly Dictionary<string, int?> ints = new();

        [SetUp]
        public void SetUp()
        {
            foreach (string key in new[] { "CameraShake", "FlashIntensity", "EffectsIntensity",
                         "ProjectileContrast", "HudScale", "SubtitleScale" })
                floats[Prefix + key] = PlayerPrefs.HasKey(Prefix + key) ? PlayerPrefs.GetFloat(Prefix + key) : null;
            foreach (string key in new[] { Prefix + "SubtitlesEnabled", Prefix + "ToggleAttack",
                         Prefix + "ColorMode", Prefix + "Items", Prefix + "Stats", "FamilyPortrait.ReducedFlashes" })
                ints[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : null;
            hadInput = PlayerPrefs.HasKey(InputPrefs);
            previousInput = PlayerPrefs.GetString(InputPrefs);
            previousRoot = System.Environment.GetEnvironmentVariable(CheckpointRoot);
            directory = Path.Combine(Path.GetTempPath(), "fp-accessibility-ui-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            System.Environment.SetEnvironmentVariable(CheckpointRoot, directory);
            hadSeed = SessionState.GetBool(HasPreviewSeed, false);
            oldSeed = SessionState.GetInt(PreviewSeed, 0);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            foreach (var pair in floats)
                if (pair.Value.HasValue) PlayerPrefs.SetFloat(pair.Key, pair.Value.Value);
                else PlayerPrefs.DeleteKey(pair.Key);
            foreach (var pair in ints)
                if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                else PlayerPrefs.DeleteKey(pair.Key);
            if (hadInput) PlayerPrefs.SetString(InputPrefs, previousInput);
            else PlayerPrefs.DeleteKey(InputPrefs);
            PlayerPrefs.Save();
            TypeOf("AccessibilitySettings").GetMethod("Invalidate", Members).Invoke(null, null);
            TypeOf("Controls.GameControls").GetMethod("ReloadPreferences", Members).Invoke(null, null);
            SessionState.SetBool(HasPreviewSeed, hadSeed);
            SessionState.SetInt(PreviewSeed, oldSeed);
            System.Environment.SetEnvironmentVariable(CheckpointRoot, previousRoot);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Directory.Delete(directory, recursive: true);
        }

        [UnityTest]
        public IEnumerator MainMenuRoutesSliderNavigationResetAndBackThroughExistingSettings()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(GameObject.Find("Accessibility settings entry"), Is.Null,
                "Accessibility should not be a new home entry.");
            Component menu = FindComponent("UI.MainMenuController");
            Call(menu, "ShowSettings");
            var entry = FindButton("Accessibility settings entry");
            Assert.That(entry.navigation.selectOnUp, Is.Not.Null);
            Assert.That(entry.navigation.selectOnDown.name, Is.EqualTo("Управление"));
            entry.onClick.Invoke();
            var paper = GameObject.Find("Accessibility paper");
            Assert.That(paper, Is.Not.Null);
            var shake = paper.transform.Find("Camera shake").GetComponent<Slider>();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(shake.gameObject));

            shake.value = 25f;
            Assert.That(Setting<float>("CameraShake"), Is.EqualTo(.25f).Within(.0001f));
            var right = new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Right };
            ExecuteEvents.Execute(shake.gameObject, right, ExecuteEvents.moveHandler);
            Assert.That(Setting<float>("CameraShake"), Is.GreaterThan(.25f));
            var down = new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Down };
            ExecuteEvents.Execute(shake.gameObject, down, ExecuteEvents.moveHandler);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Flashes"));

            bool originalSubtitles = Setting<bool>("SubtitlesEnabled");
            FindButton("Subtitles").onClick.Invoke();
            Assert.That(Setting<bool>("SubtitlesEnabled"), Is.EqualTo(!originalSubtitles));
            bool stats = Setting<bool>("ShowStats"), items = Setting<bool>("ShowItems");
            FindButton("HUD stats").onClick.Invoke();
            Assert.That(Setting<bool>("ShowStats"), Is.EqualTo(!stats));
            Assert.That(Setting<bool>("ShowItems"), Is.EqualTo(items));
            FindButton("HUD items").onClick.Invoke();
            TypeOf("AccessibilitySettings").GetMethod("Invalidate", Members).Invoke(null, null);
            Assert.That(Setting<bool>("ShowItems"), Is.EqualTo(!items));
            Assert.That(Setting<bool>("ShowStats"), Is.EqualTo(!stats));
            FindButton("Reset accessibility").onClick.Invoke();
            Assert.That(Setting<bool>("ShowItems"), Is.True);
            Assert.That(Setting<bool>("ShowStats"), Is.True);
            Assert.That(Setting<float>("CameraShake"), Is.EqualTo(1f));
            Assert.That(Setting<bool>("SubtitlesEnabled"), Is.True);
            Assert.That(Setting<float>("VibrationIntensity"), Is.EqualTo(.65f).Within(.0001f));
            Assert.That(shake.value, Is.EqualTo(100f));

            Call(menu, "Back");
            Assert.That(GameObject.Find("Accessibility paper"), Is.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(entry.gameObject));
        }

        [UnityTest]
        public IEnumerator PauseSettingsShowsSamePanelAndClosingItKeepsTheRunPaused()
        {
            SessionState.SetInt(PreviewSeed, 41);
            SessionState.SetBool(HasPreviewSeed, true);
            yield return SceneManager.LoadSceneAsync("Childhood");
            Component run = null;
            float deadline = Time.realtimeSinceStartup + 8f;
            while (((run = FindComponent("Childhood.Stage02Run")) == null || Property(run, "Player") == null)
                && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(run, Is.Not.Null);
            Assert.That(Property(run, "Player"), Is.Not.Null);
            Call(run, "SetPaused", true);
            yield return null;
            Component hud = FindComponent("Childhood.Stage02Hud");
            Call(hud, "OpenSettings");
            var entry = FindButton("Accessibility settings entry");
            entry.onClick.Invoke();
            Assert.That(GameObject.Find("Accessibility paper"), Is.Not.Null);
            Assert.That(Call(hud, "CloseSettings"), Is.EqualTo(true));
            Assert.That(Property(run, "Paused"), Is.EqualTo(true));
            Assert.That(GameObject.Find("Accessibility paper"), Is.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(entry.gameObject));
        }

        private static Button FindButton(string name)
        {
            GameObject target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, name);
            return target.GetComponent<Button>();
        }

        private static Type TypeOf(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static Component FindComponent(string name) => UnityEngine.Object.FindFirstObjectByType(TypeOf(name)) as Component;
        private static T Setting<T>(string name) => (T)TypeOf("AccessibilitySettings").GetProperty(name, Members).GetValue(null);
        private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
    }
}
#endif
