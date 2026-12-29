#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class ChallengeModePlayModeTests
    {
        private const string RootVariable = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private string folder, oldRoot;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior oldBackground;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "fp-challenge-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            oldRoot = System.Environment.GetEnvironmentVariable(RootVariable);
            System.Environment.SetEnvironmentVariable(RootVariable, folder);
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = InputSystem.AddDevice<Gamepad>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (pad?.added == true) InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = oldBackground;
            System.Environment.SetEnvironmentVariable(RootVariable, oldRoot);
            Directory.Delete(folder, recursive: true);
        }

        [UnityTest]
        public IEnumerator ChallengesKeepFocusAcrossBothLevelsOfTheMenu()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            GameObject modes = null;
            yield return WaitFor(() => (modes = GameObject.Find("Modes menu button")) != null);
            Assert.That(GameObject.Find("Challenges menu button"), Is.Null);
            var menu = (Component)UnityEngine.Object.FindFirstObjectByType(TypeOf("UI.MainMenuController"));
            EventSystem.current.SetSelectedGameObject(modes);
            Invoke(menu, "ShowModes");
            GameObject challenges = GameObject.Find("Challenges menu button");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(challenges));
            Invoke(menu, "ShowChallenges");
            Assert.That(GameObject.Find("Challenges panel"), Is.Not.Null);
            Invoke(menu, "Back");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(challenges));
            Invoke(menu, "Back");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(modes));
        }

        [UnityTest]
        public IEnumerator DeadSilenceHasItsOwnCheckpointAndCompanionWhilePrimaryAttackStaysSilent()
        {
            string normal = Path.Combine(folder, "childhood-i-run.json");
            File.WriteAllText(normal, "untouched regular save");
            string trial = Path.Combine(folder, "Challenges", "dead-silence", "childhood-i-run.json");
            Assert.That((bool)Launch("PrepareNew", "dead-silence"), Is.True);
            yield return SceneManager.LoadSceneAsync("Childhood");
            Component run = null;
            yield return WaitFor(() => (run = Current()) != null && Read(run, "Challenge") != null &&
                Read(run, "Player") != null && File.Exists(trial));
            var player = (Component)Read(run, "Player");
            Assert.That(Read(Read(player, "ActiveItem"), "Id"), Is.EqualTo("faulty-speaker"));
            Assert.That(run.GetComponent(TypeOf("Challenges.ChallengeCompanions")), Is.Not.Null);
            int fired = 0;
            Action<bool> trackVoice = _ => fired++;
            player.GetType().GetEvent("Fired", Members).AddEventHandler(player, trackVoice);
            pad.MakeCurrent();
            InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1f, rightStick = Vector2.left });
            yield return new WaitForSecondsRealtime(.55f);
            InputSystem.QueueStateEvent(pad, default(GamepadState));
            player.GetType().GetEvent("Fired", Members).RemoveEventHandler(player, trackVoice);
            Assert.That(fired, Is.Zero);

            var floor = (Component)Read(run, "Floor");
            // The live challenge must use the modern shared journal, not the result card.
            Invoke(run, "SetPaused", true);
            yield return WaitFor(() => GameObject.Find("Pause journal") != null);
            var journal = GameObject.Find("Pause journal");
            var view = UnityEngine.Object.FindFirstObjectByType(TypeOf("Childhood.Stage02HudView"));
            var oldCard = (GameObject)view.GetType().GetField("overlayCard", Members).GetValue(view);
            Assert.That(oldCard.activeSelf, Is.False);
            StringAssert.Contains((string)Read(Read(run, "Challenge"), "Title"),
                journal.transform.Find("Run notebook/Run mode").GetComponent<Text>().text);
            journal.transform.Find("Continue").GetComponent<Button>().onClick.Invoke();
            yield return WaitFor(() => !(bool)Read(run, "Paused") && !journal.activeSelf);

            // The recipe and challenge multipliers are unchanged; only the chosen prefab is new.
            Assert.That(floor.GetType().GetField("encounterVersion", Members).GetValue(floor), Is.EqualTo(0));
            Assert.That(Invoke(floor, "PreviewEnterCombat"), Is.True);
            var room = (Component)Read(run, "CurrentRoom");
            var enemies = room.GetComponentsInChildren(TypeOf("Enemies.Stage02Enemy"), true).Cast<Component>().ToArray();
            Assert.That(enemies.Length, Is.GreaterThan(0));
            foreach (var enemy in enemies)
            {
                string kind = Read(enemy, "EnemyType").ToString();
                var expected = Resources.Load<GameObject>("ChildhoodIClassic/" + kind);
                Assert.That(expected, Is.Not.Null, kind);
                var newMesh = expected.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
                Assert.That(enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(m => m.sharedMesh == newMesh),
                    Is.True, "Challenge still uses legacy art: " + kind);
                Assert.That(Read(enemy, "SolidStrikes"), Is.True, kind + " physical strike");
                Assert.That(enemy.GetType().GetField("legacyRefreshEnabled", Members).GetValue(enemy), Is.False, kind + " old recipe");
                Assert.That(Read(enemy, "UsesFirstFloorBalance"), Is.False, kind + " challenge balance");
                Assert.That(enemy.transform.Find("Attack cue").GetComponent<MeshRenderer>().enabled, Is.False, kind + " no aim");
            }
            // Do not fire again: the companion must clear the initial mandatory combat on its own.
            yield return WaitFor(() => (int)Read(run, "EnemyCount") == 0);
            yield return WaitFor(() => File.ReadAllText(trial).Contains("\"status\":2"));
            Assert.That(File.ReadAllText(normal), Is.EqualTo("untouched regular save"));

            Assert.That((bool)Launch("PrepareContinue", "dead-silence"), Is.True);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && Read(run, "Challenge") != null &&
                Read(run, "Player") != null && run.GetComponent(TypeOf("Challenges.ChallengeCompanions")) != null);
            Assert.That(Read(Read(run, "Challenge"), "Id"), Is.EqualTo("dead-silence"));
            Assert.That((int)Read(run, "EnemyCount"), Is.Zero);

            Assert.That((bool)Launch("PrepareNew", "glass-child"), Is.True);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitFor(() => (run = Current()) != null && Read(run, "Health") != null &&
                Read(run, "Challenge") != null);
            Assert.That(Read(Read(run, "Challenge"), "Id"), Is.EqualTo("glass-child"));
            Assert.That(Read(Read(run, "Health"), "Max"), Is.EqualTo(1f));
            Assert.That((bool)Launch("CanResume", "dead-silence"), Is.True);
            Assert.That(File.ReadAllText(normal), Is.EqualTo("untouched regular save"));
        }

        private static Component Current() => (Component)UnityEngine.Object.FindFirstObjectByType(TypeOf("Childhood.Stage02Run"));
        private static Type TypeOf(string type) => Type.GetType($"FamilyPortrait.{type}, Assembly-CSharp", true);
        private static object Launch(string method, string id) =>
            TypeOf("Challenges.ChallengeLaunch").GetMethod(method, Members).Invoke(null, new object[] { id });
        private static object Read(object target, string member) =>
            target.GetType().GetProperty(member, Members).GetValue(target);
        private static object Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float until = Time.realtimeSinceStartup + 16f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True, "Timed out waiting for the challenge.");
        }
    }
}
#endif
