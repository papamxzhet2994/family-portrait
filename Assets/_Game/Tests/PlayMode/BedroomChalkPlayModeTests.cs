#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class BedroomChalkPlayModeTests
    {
        private const string Root = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string Prefs = "family-portrait.controls.v1";
        private const BindingFlags Members = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string folder, oldRoot, oldPrefs;
        private bool hadPrefs;
        private InputSettings.BackgroundBehavior previousBackground;
        private Gamepad pad;
        private Keyboard keyboard;
        private static Type Controls => Type.GetType("FamilyPortrait.Controls.GameControls, Assembly-CSharp", true);

        [SetUp]
        public void SetUp()
        {
            oldRoot = System.Environment.GetEnvironmentVariable(Root);
            folder = Path.Combine(Path.GetTempPath(), "fp-chalk-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            System.Environment.SetEnvironmentVariable(Root, folder);
            hadPrefs = PlayerPrefs.HasKey(Prefs);
            oldPrefs = PlayerPrefs.GetString(Prefs);
            Call("ResetDefaults");
            previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (pad?.added == true) InputSystem.RemoveDevice(pad);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackground;
            if (hadPrefs) PlayerPrefs.SetString(Prefs, oldPrefs); else PlayerPrefs.DeleteKey(Prefs);
            PlayerPrefs.Save();
            Call("ReloadPreferences");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(Root, oldRoot);
            Directory.Delete(folder, recursive: true);
        }

        [UnityTest]
        public IEnumerator FloorMarksTrackBindingsAndConnectionWithoutCapturingInput()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            GameObject chalk = null;
            yield return WaitFor(() => (chalk = GameObject.Find("Bedroom chalk on floor")) != null);
            Assert.That(chalk.GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.WorldSpace));
            Assert.That(chalk.transform.childCount, Is.EqualTo(5));
            Assert.That(chalk.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(chalk.GetComponentsInChildren<GraphicRaycaster>(), Is.Empty);
            Assert.That(chalk.GetComponentsInChildren<Text>().All(text => !text.raycastTarget), Is.True);
            Assert.That(GameObject.Find("Paper WASD"), Is.Null);
            Assert.That(GameObject.Find("Practice target"), Is.Not.Null);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return WaitFor(() => TextAt(chalk, 0).Contains("↑ W"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.That(TextAt(chalk, 1), Does.Contain("ЛКМ"));
            Assert.That(TextAt(chalk, 2), Is.EqualTo("Q"));

            var binding = new object[] {
                Enum.Parse(ControlType("ControlAction"), "Interact"),
                Enum.Parse(ControlType("ControlSlot"), "Desktop"), keyboard.fKey, null
            };
            Assert.That(Call("TryRebind", binding), Is.True);
            yield return WaitFor(() => TextAt(chalk, 3) == "F" && TextAt(chalk, 4) == "F");

            pad = InputSystem.AddDevice<Gamepad>();
            yield return WaitFor(() => TextAt(chalk, 0) == "Левый стик");
            Assert.That(TextAt(chalk, 1), Does.Contain("Правый стик"));
            Assert.That(TextAt(chalk, 2), Is.EqualTo("LT"));
            Call("SetPadAimMode", Enum.Parse(ControlType("PadAimMode"), "FaceButtons"));
            yield return WaitFor(() => TextAt(chalk, 1).Contains("↑ Y") && TextAt(chalk, 4) == "RB");
            InputSystem.RemoveDevice(pad);
            yield return WaitFor(() => TextAt(chalk, 2) == "Q");
            Assert.That(TextAt(chalk, 4), Is.EqualTo("F"));
        }

        private static Type ControlType(string name) =>
            Type.GetType($"FamilyPortrait.Controls.{name}, Assembly-CSharp", true);
        private static object Call(string method, params object[] args) =>
            Controls.GetMethod(method, Members).Invoke(null, args);
        private static string TextAt(GameObject root, int index) =>
            root.transform.GetChild(index).Find("Current binding").GetComponent<Text>().text;
        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float until = Time.realtimeSinceStartup + 10f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True);
        }
    }
}
#endif
