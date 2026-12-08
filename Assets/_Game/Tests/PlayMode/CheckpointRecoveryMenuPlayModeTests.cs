#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class CheckpointRecoveryMenuPlayModeTests
    {
        private const string OverrideRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private string directory, previous;

        [SetUp]
        public void SetUp()
        {
            previous = System.Environment.GetEnvironmentVariable(OverrideRoot);
            directory = Path.Combine(Path.GetTempPath(), "fp-recovery-menu-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            System.Environment.SetEnvironmentVariable(OverrideRoot, directory);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetActiveScene().name == "Intro")
            {
                var introScene = SceneManager.GetActiveScene();
                var introType = Type.GetType("FamilyPortrait.Cinematics.IntroSequence, Assembly-CSharp", true);
                var intro = UnityEngine.Object.FindFirstObjectByType(introType);
                introType.GetMethod("RequestHandoff",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(intro, null);
                float until = Time.realtimeSinceStartup + 10f;
                while (introScene.isLoaded && Time.realtimeSinceStartup < until)
                    yield return null;
                Assert.IsFalse(introScene.isLoaded, "Wait for the normal intro handoff before unloading");
            }
            System.Environment.SetEnvironmentVariable(OverrideRoot, previous);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Directory.Delete(directory, true);
        }

        [UnityTest]
        public IEnumerator BrokenSaveNeedsConsentAndRemainsInRecoveryWhenStartingAgain()
        {
            const string original = "{\"schema";
            string primary = Path.Combine(directory, "childhood-i-run.json");
            File.WriteAllText(primary, original);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var instance = UnityEngine.Object.FindFirstObjectByType(
                Type.GetType("FamilyPortrait.UI.MainMenuController, Assembly-CSharp", true)) as Component;
            Assert.IsNotNull(instance);
            var saveStatus = GameObject.Find("Continue run button").GetComponent<Button>();
            Assert.IsFalse(saveStatus.interactable);
            Assert.AreEqual("Сейв повреждён", saveStatus.GetComponentInChildren<Text>().text);
            var newGame = instance.GetType().GetMethod("NewGame");

            newGame.Invoke(instance, null);
            yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(original, File.ReadAllText(primary));
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "RunRecovery")));

            var normal = GameObject.Find("Normal difficulty option").GetComponent<Button>();
            var hard = GameObject.Find("Hard difficulty option").GetComponent<Button>();
            EventSystem.current.SetSelectedGameObject(normal.gameObject);
            normal.onClick.Invoke();
            EventSystem.current.SetSelectedGameObject(hard.gameObject);
            hard.onClick.Invoke(); // Consent for Normal cannot delete a save when switching to Hard.
            yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(original, File.ReadAllText(primary));
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "RunRecovery")));

            hard.onClick.Invoke();
            float until = Time.realtimeSinceStartup + 6f;
            while (SceneManager.GetActiveScene().name == "MainMenu" && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.AreEqual("Intro", SceneManager.GetActiveScene().name);
            Assert.IsFalse(File.Exists(primary));
            string recovered = Directory.GetFiles(Path.Combine(directory, "RunRecovery"),
                "childhood-i-run.json", SearchOption.AllDirectories)[0];
            Assert.AreEqual(original, File.ReadAllText(recovered));
        }
    }
}
#endif
