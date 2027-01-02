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
    public sealed class DifficultyContinuationPlayModeTests
    {
        private const string TestRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private string folder, oldRoot;

        [SetUp]
        public void SetUp()
        {
            oldRoot = System.Environment.GetEnvironmentVariable(TestRoot);
            folder = Path.Combine(Path.GetTempPath(), "fp-difficulty-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            System.Environment.SetEnvironmentVariable(TestRoot, folder);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(TestRoot, oldRoot);
            Directory.Delete(folder, recursive: true);
        }

        [UnityTest]
        public IEnumerator HardKeepsItsModeOnContinueAndArmsTheBossPattern()
        {
            SetNext("Hard");
            yield return SceneManager.LoadSceneAsync("Childhood");
            Component run = null;
            string slot = Path.Combine(folder, "childhood-i-run.json");
            yield return WaitFor(() => (run = Run()) != null && File.Exists(slot));
            Assert.That(Read(run, "Difficulty").ToString(), Is.EqualTo("Hard"));
            Assert.That(Read(Read(run, "Health"), "Max"), Is.EqualTo(3f));
            var store = Call(Saving("RunSaveStore"), null, "ForCurrentProfile");
            object saved = Read(Call(store.GetType(), store, "Load", (object)null), "Snapshot");
            Assert.That(saved.GetType().GetField("difficulty", Members).GetValue(saved).ToString(), Is.EqualTo("Hard"));
            Call(Saving("PendingRunCheckpoint"), null, "Set", saved);
            SetNext("Normal");
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Run()) != null && Read(run, "Floor") != null && Read(run, "Player") != null);
            Assert.That(Read(run, "Difficulty").ToString(), Is.EqualTo("Hard"), "The saved mode wins over the new-game choice.");
            Assert.That(Read(Read(run, "Health"), "Max"), Is.EqualTo(3f), "Recipe 8 restores the same health cap.");
            var floor = Read(run, "Floor");
            Assert.That((bool)Call(floor.GetType(), floor, "PreviewEnterBoss", false), Is.True);
            var boss = Read(Read(run, "CurrentRoom"), "Boss");
            Assert.That(Read(boss, "HardPatterns"), Is.True);
        }

        private static Component Run() => (Component)UnityEngine.Object.FindFirstObjectByType(
            Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true));

        private static Type Saving(string type) =>
            Type.GetType($"FamilyPortrait.Saving.{type}, FamilyPortrait.RunSaving", true);

        private static void SetNext(string mode)
        {
            var pending = Type.GetType("FamilyPortrait.Childhood.PendingRunDifficulty, Assembly-CSharp", true);
            Call(pending, null, "Set", Enum.Parse(Saving("RunDifficulty"), mode));
        }

        private static object Read(object target, string name) =>
            target.GetType().GetProperty(name, Members).GetValue(target);

        private static object Call(Type type, object target, string name, params object[] args) =>
            type.GetMethod(name, Members).Invoke(target, args);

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
