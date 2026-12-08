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
    public sealed class RunHistoryGameplayPlayModeTests
    {
        private const string RootVariable = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private string folder, previous;

        [SetUp]
        public void SetUp()
        {
            previous = System.Environment.GetEnvironmentVariable(RootVariable);
            folder = Path.Combine(Path.GetTempPath(), "fp-run-journal-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            System.Environment.SetEnvironmentVariable(RootVariable, folder);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(RootVariable, previous);
            Directory.Delete(folder, recursive: true);
        }

        [UnityTest]
        public IEnumerator DeathCreatesOneReportAndReplayingKeepsBothRecordsAndCurrentSlotUntouched()
        {
            string slot = Path.Combine(folder, "childhood-i-run.json");
            Component run = null;
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && File.Exists(slot));
            object normalHistory = TypeOf("Progression.ProfileProgress").GetProperty("RunHistory", Members).GetValue(null);
            int before = CountCards(normalHistory);
            object heroHealth = Read(run, "Health");
            Assert.That((bool)Invoke(heroHealth, "ApplyDamage", 100f, Vector3.zero, null), Is.True);
            yield return WaitFor(() => Read(run, "ResultReport") != null);
            object original = Read(run, "ResultReport");
            Assert.That(Field(original, "outcome").ToString(), Is.EqualTo("Defeat"));
            Assert.That((float)Field(original, "damageTaken"), Is.EqualTo(6f).Within(.021f), "Reject overkill in history.");
            Assert.That(CountCards(normalHistory), Is.EqualTo(Math.Min(96, before + 1)));
            Assert.That(File.Exists(slot), Is.False);

            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && File.Exists(slot));
            Assert.That((bool)TypeOf("Childhood.RunHistoryReplay").GetMethod("Prepare", Members).Invoke(null,
                new[] { original }), Is.True);
            // Capture a settled normal checkpoint before loading the practice scene.
            yield return new WaitForSecondsRealtime(.18f);
            string regular = File.ReadAllText(slot);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && Read(run, "ReplayRecipe") != null && Read(run, "Floor") != null);
            object layout = Read(Read(run, "Floor"), "Layout");
            Assert.That(Read(layout, "Seed"), Is.EqualTo(Field(original, "seed")));
            Assert.That((bool)Invoke(Read(run, "Health"), "ApplyDamage", 100f, Vector3.zero, null), Is.True);
            yield return WaitFor(() => Read(run, "ResultReport") != null);
            Assert.That(Field(Read(run, "ResultReport"), "practice"), Is.True);
            Assert.That(CountCards(normalHistory), Is.EqualTo(Math.Min(96, before + 1)));
            Assert.That(File.ReadAllText(slot), Is.EqualTo(regular));
        }

        private static int CountCards(object ledger)
        {
            int count = 0;
            foreach (object ignored in (IEnumerable)Read(ledger, "Records"))
                count++;
            return count;
        }

        private static Type TypeOf(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static Component Current() => (Component)UnityEngine.Object.FindFirstObjectByType(TypeOf("Childhood.Stage02Run"));
        private static object Read(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
        private static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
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
