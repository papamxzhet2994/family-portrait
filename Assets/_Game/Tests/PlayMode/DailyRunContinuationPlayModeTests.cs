#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class DailyRunContinuationPlayModeTests
    {
        private const string RootVariable = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private string folder, oldRoot;
        private static Type Launch => GameType("Challenges.DailyRunLaunch");

        [SetUp]
        public void SetUp()
        {
            oldRoot = System.Environment.GetEnvironmentVariable(RootVariable);
            folder = Path.Combine(Path.GetTempPath(), "fp-daily-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            System.Environment.SetEnvironmentVariable(RootVariable, folder);
            Invoke(GameType("Progression.ProfileProgress"), null, "ResetCache");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Invoke(GameType("Progression.ProfileProgress"), null, "ResetCache");
            System.Environment.SetEnvironmentVariable(RootVariable, oldRoot);
            Directory.Delete(folder, recursive: true);
        }

        [UnityTest]
        public IEnumerator RankedCheckpointAndPracticeUseSameSeedWithoutSharingOrdinarySlot()
        {
            const string ordinary = "existing ordinary save";
            string normal = Path.Combine(folder, "childhood-i-run.json");
            File.WriteAllText(normal, ordinary);

            object recipe = Launch.GetProperty("Today", Members).GetValue(null);
            int day = (int)Field(recipe, "day"), seed = (int)Field(recipe, "seed");
            string expectedActive = (string)Read(recipe, "ActiveItemId");
            string slot = Path.Combine(folder, "Daily", day.ToString(), "childhood-i-run.json");
            Assert.That(Invoke(Launch, null, "PrepareNew", recipe), Is.True);
            Assert.That(Invoke(Launch, null, "PrepareNew", recipe), Is.False);
            yield return SceneManager.LoadSceneAsync("Childhood");
            Component run = null;
            yield return WaitFor(() => (run = Current()) != null && File.Exists(slot));
            Assert.That(Read(run, "RankedDaily"), Is.True);
            Assert.That(Read(Read(Read(run, "Floor"), "Layout"), "Seed"), Is.EqualTo(seed));
            Assert.That(Read(Read(Read(run, "Player"), "ActiveItem"), "Id"), Is.EqualTo(expectedActive));
            byte[] baseline = File.ReadAllBytes(slot);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            Assert.That(Invoke(Launch, null, "PreparePractice", recipe), Is.True);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && Read(run, "Floor") != null);
            Assert.That(Read(run, "RankedDaily"), Is.False);
            Assert.That(Read(Read(Read(run, "Floor"), "Layout"), "Seed"), Is.EqualTo(seed));
            Assert.That(Read(Read(Read(run, "Player"), "ActiveItem"), "Id"), Is.EqualTo(expectedActive));
            Assert.That(File.ReadAllBytes(slot), Is.EqualTo(baseline));

            yield return SceneManager.LoadSceneAsync("MainMenu");
            Assert.That(Invoke(Launch, null, "PrepareContinue", recipe), Is.True);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && (bool)Field(run, "resumedCheckpoint"));
            Assert.That(Read(run, "RankedDaily"), Is.True);
            Assert.That(File.ReadAllText(normal), Is.EqualTo(ordinary));
        }

        private static Component Current() =>
            (Component)UnityEngine.Object.FindFirstObjectByType(GameType("Childhood.Stage02Run"));
        private static Type GameType(string type) => Type.GetType($"FamilyPortrait.{type}, Assembly-CSharp", true);
        private static object Read(object target, string name) =>
            target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Field(object target, string name) =>
            target.GetType().GetField(name, Members).GetValue(target);
        private static object Invoke(Type type, object target, string name, params object[] args) =>
            type.GetMethod(name, Members).Invoke(target, args);

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float until = Time.realtimeSinceStartup + 12f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True);
        }
    }
}
#endif
