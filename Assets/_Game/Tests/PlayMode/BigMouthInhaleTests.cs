#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class BigMouthInhaleTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private static Type TypeOf(string name) =>
            Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Call(Component target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
        private static T Read<T>(Component target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static string State(Component boss) =>
            Read<object>(boss, "CurrentState").ToString();
        private static float Distance(Component boss, GameObject player) =>
            Vector2.Distance(new Vector2(boss.transform.position.x, boss.transform.position.z),
                new Vector2(player.transform.position.x, player.transform.position.z));
        private static object Inhale => Enum.Parse(TypeOf("Enemies.BigMouthAttack"), "Inhale");

        [Test]
        public void InhaleAppendsAnAttackAndUsesDeterministicFairSelection()
        {
            var attackType = TypeOf("Enemies.BigMouthAttack");
            string[] old = { "Shout", "Spit", "Bite", "Laughter", "Outburst", "MilkTeeth", "Knell" };
            for (int i = 0; i < old.Length; i++)
                Assert.That(Convert.ToInt32(Enum.Parse(attackType, old[i])), Is.EqualTo(i), old[i]);
            Assert.That(Convert.ToInt32(Inhale), Is.EqualTo(7));
            var type = TypeOf("Enemies.BigMouthAttackChoice");
            var select = type.GetMethod("Select", Members);
            string[] Choices(int phase, float distance, int seed = 68)
            {
                object selector = Activator.CreateInstance(type, true);
                var random = new System.Random(seed);
                return Enumerable.Range(0, 512).Select(_ =>
                    select.Invoke(selector, new object[] { random, phase, distance, 4.5f }).ToString()).ToArray();
            }

            var firstPhase = Choices(1, 4f);
            CollectionAssert.AreEquivalent(old.Take(3), firstPhase.Distinct());
            for (int phase = 2; phase <= 3; phase++)
            {
                var inRange = Choices(phase, 4f);
                CollectionAssert.AreEqual(inRange, Choices(phase, 4f));
                Assert.That(inRange, Does.Contain("Inhale"));
                foreach (string legacy in old.Where(name => phase == 3 || name != "Outburst"))
                    Assert.That(inRange, Does.Contain(legacy), legacy);
                Assert.That(Choices(phase, 1f), Does.Not.Contain("Inhale"));
                Assert.That(Choices(phase, 9.5f), Does.Not.Contain("Inhale"));
                // No forced third repetition or guaranteed chained punishment.
                for (int i = 2; i < inRange.Length; i++)
                    Assert.That(inRange[i] == inRange[i - 1] && inRange[i] == inRange[i - 2], Is.False);
                var args = new object[] { new System.Random(5), Inhale, phase, 4f, 4.5f, Inhale };
                Assert.That(type.GetMethod("TryFollowUp", Members).Invoke(null, args), Is.False);
            }
        }

        [Test]
        public void InhalePaperAndSoundArePackagedAsPlayerResources()
        {
            var paper = Resources.Load<Shader>("BigMouthInhalePaper");
            Assert.That(paper, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(paper), Is.False);
            var clip = Resources.Load<AudioClip>("FP_BigMouthSuction");
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.length, Is.EqualTo(3.05f).Within(.04f));
            Assert.That(clip.channels, Is.EqualTo(1));
        }

        [Test]
        public void PullCurveRespectsPlanarDirectionRangeSoftEdgesAndBoundedCap()
        {
            MethodInfo velocity = TypeOf("Enemies.BigMouth").GetMethod("InhaleVelocity", Members);
            Vector3 Pull(Vector3 offset, float progress, float speed, int phase) =>
                (Vector3)velocity.Invoke(null, new object[] { offset, Vector3.forward, progress, speed, phase });
            foreach (int phase in new[] { 1, 2, 3 })
            foreach (float speed in new[] { 1.2f, 3.4f, 7f })
            {
                foreach (float distance in new[] { 1.8f, 2.4f, 4f, 6f, 6.9f })
                foreach (float angle in new[] { -47f, -23f, 0f, 23f, 47f })
                foreach (float progress in new[] { .12f, .32f, .62f, .75f })
                {
                    Vector3 offset = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * distance;
                    Vector3 actual = Pull(offset + Vector3.up * 2f, progress, speed, phase);
                    Assert.That(actual.y, Is.EqualTo(0f));
                    Assert.That(Vector3.Cross(actual, offset).magnitude, Is.LessThan(.0001f));
                    Assert.That(Vector3.Dot(actual, offset), Is.LessThan(0f));
                    Assert.That(actual.magnitude, Is.LessThanOrEqualTo(speed * (phase >= 3 ? 1.20f : 1.10f) + .00001f));
                }
                foreach (Vector3 outside in new[] { Vector3.zero, Vector3.forward * 1.5f,
                    Vector3.forward * 7.3f, Vector3.right * 4f, Vector3.back * 4f })
                    Assert.That(Pull(outside, .5f, speed, phase), Is.EqualTo(Vector3.zero));
                Assert.That(Pull(Vector3.forward * 4f, 0f, speed, phase), Is.EqualTo(Vector3.zero));
                Assert.That(Pull(Vector3.forward * 4f, .82f, speed, phase), Is.EqualTo(Vector3.zero));
                Assert.That(Pull(Vector3.forward * 4f, 1f, speed, phase), Is.EqualTo(Vector3.zero));
                Assert.That(Pull(Vector3.forward * 2.5f, .5f, speed, phase).magnitude,
                    Is.GreaterThan(Pull(Vector3.forward * 5.5f, .5f, speed, phase).magnitude));
                Assert.That(Pull(Vector3.forward * 2.15f, .5f, speed, phase).magnitude,
                    Is.GreaterThan(speed), "Standing close and retreating straight back should be risky.");
                Assert.That(Pull(Vector3.forward * 4f, .5f, speed, phase).magnitude,
                    Is.GreaterThan(speed * .80f), "Midrange pressure is substantial.");
            }
        }

        [UnityTest]
        public IEnumerator IdleHeroIsPulledAfterWarningButNotDuringPauseOrRecovery()
        {
            using var arena = new Arena();
            float start = Distance(arena.Boss, arena.Player);
            Begin(arena.Boss);
            float deadline = Time.realtimeSinceStartup + 6f;
            while (State(arena.Boss) == "Telegraph" && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(start).Within(.04f));
                Assert.That(arena.Life, Is.EqualTo(20f));
                yield return null;
            }
            Assert.That(State(arena.Boss), Is.EqualTo("Attack"));
            yield return new WaitForSeconds(.65f);
            Assert.That(State(arena.Boss), Is.EqualTo("Attack"));
            Assert.That(Distance(arena.Boss, arena.Player), Is.LessThan(start - .15f));
            Assert.That(Read<bool>(arena.Combat, "CanControl"), Is.True);
            Assert.That(arena.Life, Is.EqualTo(20f));
            var visual = arena.Boss.GetComponentInChildren(TypeOf("Enemies.BigMouthInhaleVfx"), true);
            Assert.That(visual, Is.Not.Null);
            Assert.That(Read<bool>(visual, "Visible"), Is.True);
            var paper = visual.GetComponentsInChildren<Transform>(true)
                .Single(part => part.name == "Big Mouth · loose paper");
            var air = visual.GetComponentsInChildren<Transform>(true)
                .Single(part => part.name == "Big Mouth · inward air");
            var paperMesh = paper.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(paper.GetComponent<MeshRenderer>().enabled, Is.True);
            Assert.That(paperMesh.vertexCount, Is.GreaterThan(30));
            Assert.That(paper.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(air.GetComponentsInChildren<Collider>(true), Is.Empty);
            Bounds paperPaused = paperMesh.bounds;
            Vector3 pausedAt = arena.Player.transform.position;
            float attackTime = (float)arena.Boss.GetType().GetField("time", Members).GetValue(arena.Boss);
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Assert.That(arena.Player.transform.position, Is.EqualTo(pausedAt));
            Assert.That(paperMesh.bounds, Is.EqualTo(paperPaused), "The paper must freeze with the fight.");
            Assert.That(arena.Boss.GetType().GetField("time", Members).GetValue(arena.Boss), Is.EqualTo(attackTime));
            Time.timeScale = 1f;
            yield return UntilState(arena.Boss, "Recovery");
            Assert.That(Read<bool>(visual, "Visible"), Is.False);
            Assert.That(arena.Life, Is.InRange(19f, 20f), "Inhale may punish a missed escape at most once.");
            Assert.That(Read<bool>(arena.Combat, "CanControl"), Is.True);
            // Give a possible final hit reaction time to decay. No force should remain after recovery.
            yield return new WaitForSeconds(.35f);
            float released = Distance(arena.Boss, arena.Player);
            yield return new WaitForSeconds(.18f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(released).Within(.06f));
            Assert.That(arena.Life, Is.InRange(19f, 20f));
        }

        [UnityTest]
        public IEnumerator MovingAwayBeatsSuctionAndControlIsNeverLocked()
        {
            using var arena = new Arena();
            arena.Place(new Vector3(0f, .03f, 3.9f));
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            float start = Distance(arena.Boss, arena.Player);
            // No camera is set, so W / stick up is world +Z, away from the locked +Z-facing boss.
            arena.Pad(Vector2.up);
            yield return new WaitForSeconds(.85f);
            Assert.That(State(arena.Boss), Is.EqualTo("Attack"));
            Assert.That(Distance(arena.Boss, arena.Player), Is.GreaterThan(start + .22f));
            Assert.That(Read<bool>(arena.Combat, "CanControl"), Is.True);
            arena.Pad(Vector2.up);
            yield return UntilState(arena.Boss, "Recovery");
            Assert.That(arena.Life, Is.EqualTo(20f), "Resisting should avoid any contact hit.");
            arena.Pad(Vector2.zero);
        }

        [UnityTest]
        public IEnumerator SideStepEscapesStrongerInnerSuction()
        {
            using var arena = new Arena();
            arena.Place(new Vector3(0f, .03f, 2.4f));
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            arena.Pad(Vector2.right);
            yield return UntilState(arena.Boss, "Recovery");
            Assert.That(arena.Life, Is.EqualTo(20f), "Sideways movement must still avoid the final snap.");
            Assert.That(Read<bool>(arena.Combat, "CanControl"), Is.True);
            arena.Pad(Vector2.zero);
        }

        [UnityTest]
        public IEnumerator WallAndLeavingTheLockedConePreventPull()
        {
            using var arena = new Arena();
            var wall = arena.Box("Solid obstruction", new Vector3(0f, 1.4f, 2.3f),
                new Vector3(3.2f, 2.8f, .3f));
            int layer = LayerMask.NameToLayer("EnvironmentSolid");
            if (layer >= 0) wall.layer = layer;
            Physics.SyncTransforms();
            float start = Distance(arena.Boss, arena.Player);
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            yield return new WaitForSeconds(.8f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(start).Within(.08f),
                "A solid wall must shield Adam, not only stop his body later.");
            Assert.That(arena.Life, Is.EqualTo(20f));
            yield return UntilState(arena.Boss, "Recovery");
            wall.SetActive(false);

            arena.Place(new Vector3(0f, .03f, 4.5f));
            Begin(arena.Boss); // lock +Z while Adam can still react.
            arena.Place(new Vector3(4.5f, .03f, 0f));
            yield return UntilState(arena.Boss, "Attack");
            start = Distance(arena.Boss, arena.Player);
            yield return new WaitForSeconds(.8f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(start).Within(.08f));
            yield return UntilState(arena.Boss, "Recovery");
            Assert.That(arena.Life, Is.EqualTo(20f));
        }

        [UnityTest]
        public IEnumerator AbortDisarmsPullAndDisablingControlDoesNotMoveHero()
        {
            using var arena = new Arena();
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            Call(arena.Combat, "SetControlEnabled", false);
            float start = Distance(arena.Boss, arena.Player);
            yield return new WaitForSeconds(.65f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(start).Within(.08f));
            Call(arena.Combat, "SetControlEnabled", true);
            yield return new WaitForSeconds(.45f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.LessThan(start - .09f));
            var visual = arena.Boss.GetComponentInChildren(TypeOf("Enemies.BigMouthInhaleVfx"), true);
            Assert.That(Read<bool>(visual, "Visible"), Is.True);
            Call(arena.Boss, "Disengage"); // used by room abort/transition.
            Assert.That(State(arena.Boss), Is.EqualTo("Dormant"));
            Assert.That(Read<bool>(visual, "Visible"), Is.False);
            start = Distance(arena.Boss, arena.Player);
            yield return new WaitForSeconds(.25f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(start).Within(.08f));
            Assert.That(arena.Life, Is.EqualTo(20f));
        }

        [UnityTest]
        public IEnumerator CloseSnapHitsExactlyOnceButAControlLockedHeroIsSafe()
        {
            using var arena = new Arena();
            // The body cannot be inside the boss, so force the test target only late in the tell.
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            yield return new WaitForSeconds(1.4f); // approaching suction release, well before snap
            Assert.That(State(arena.Boss), Is.EqualTo("Attack"));
            arena.Place(new Vector3(0f, .03f, 1.8f));
            yield return UntilState(arena.Boss, "Recovery");
            Assert.That(arena.Life, Is.EqualTo(19f));
            yield return new WaitForSeconds(.3f);
            Assert.That(arena.Life, Is.EqualTo(19f), "One snap, not one hit per frame.");

            arena.Place(new Vector3(0f, .03f, 4.5f));
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            yield return new WaitForSeconds(1.4f);
            arena.Place(new Vector3(0f, .03f, 1.8f));
            Call(arena.Combat, "SetControlEnabled", false);
            yield return UntilState(arena.Boss, "Recovery");
            Assert.That(arena.Life, Is.EqualTo(19f), "A scripted control lock is not an unavoidable hit.");
            Call(arena.Combat, "SetControlEnabled", true);
        }

        [UnityTest]
        public IEnumerator KillingBossDuringInhaleStopsPullImmediately()
        {
            using var arena = new Arena();
            Begin(arena.Boss);
            yield return UntilState(arena.Boss, "Attack");
            yield return new WaitForSeconds(.65f);
            var visual = arena.Boss.GetComponentInChildren(TypeOf("Enemies.BigMouthInhaleVfx"), true);
            Assert.That(Read<bool>(visual, "Visible"), Is.True);
            Assert.That(Call(arena.BossHealth, "ApplyDamage", 1000f, Vector3.zero, arena.Player), Is.True);
            Assert.That(State(arena.Boss), Is.EqualTo("Death"));
            Assert.That(Read<bool>(visual, "Visible"), Is.False);
            float released = Distance(arena.Boss, arena.Player);
            yield return new WaitForSeconds(.25f);
            Assert.That(Distance(arena.Boss, arena.Player), Is.EqualTo(released).Within(.08f));
            Assert.That(arena.Life, Is.EqualTo(20f));
        }

        private static void Begin(Component boss)
        {
            Assert.That(Call(boss, "PreviewAttack", Inhale), Is.True);
            Assert.That(State(boss), Is.EqualTo("Telegraph"));
        }

        private static IEnumerator UntilState(Component boss, string wanted)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (State(boss) != wanted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(State(boss), Is.EqualTo(wanted));
        }

        private sealed class Arena : IDisposable
        {
            internal readonly GameObject Root, Player;
            internal readonly Component Boss, Combat, BossHealth;
            private readonly Component health, motor;
            private readonly Gamepad pad;
            private readonly float oldScale, oldEffects;
            private const string EffectsKey = "FamilyPortrait.Accessibility.EffectsIntensity";
            private readonly bool hadEffects;
            private static PropertyInfo Effects => TypeOf("AccessibilitySettings").GetProperty("EffectsIntensity", Members);
            private readonly InputSettings.BackgroundBehavior oldBackground;
            private readonly InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
            internal float Life => Read<float>(health, "Current");

            internal Arena()
            {
                oldScale = Time.timeScale;
                hadEffects = PlayerPrefs.HasKey(EffectsKey);
                oldEffects = (float)Effects.GetValue(null);
                Effects.SetValue(null, 1f);
                Time.timeScale = 1f;
                oldBackground = InputSystem.settings.backgroundBehavior;
                oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                pad = InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                Pad(Vector2.zero);

                Root = new GameObject("Isolated inhale arena");
                // Keep synthetic colliders far from any additive test-runner scene.
                Root.transform.position = new Vector3(200f, 0f, 200f);
                Box("Floor", new Vector3(0f, -.2f, 0f), new Vector3(20f, .4f, 20f));
                Player = new GameObject("Controllable Adam");
                Player.SetActive(false);
                Player.transform.SetParent(Root.transform, false);
                Player.transform.localPosition = new Vector3(0f, .03f, 4.5f);
                Combat = Player.AddComponent(TypeOf("Combat.PlayerCombat"));
                motor = Player.GetComponent(TypeOf("Characters.GameplayHeroMotor"));
                health = Player.GetComponent(TypeOf("Combat.Health"));
                var body = Player.GetComponent<CharacterController>();
                // Mirror the production capsule rather than Unity's default synthetic controller.
                // With uncapped batch frames a nonzero minMoveDistance discards short
                // legitimate retreat steps while suction almost cancels the motor velocity.
                var authored = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Game/Prefabs/Characters/HeroGameplay.prefab").GetComponentInChildren<CharacterController>(true);
                Assert.That(authored, Is.Not.Null);
                Debug.Log($"Inhale test capsule: default minimum {body.minMoveDistance:R}, gameplay minimum {authored.minMoveDistance:R}.");
                body.radius = authored.radius;
                body.height = authored.height;
                body.center = authored.center;
                body.skinWidth = authored.skinWidth;
                body.slopeLimit = authored.slopeLimit;
                body.stepOffset = authored.stepOffset;
                body.minMoveDistance = authored.minMoveDistance;
                Player.SetActive(true);
                Call(health, "Configure", 20f, 0f);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/BigMouth.prefab");
                Assert.That(prefab, Is.Not.Null);
                var actor = Object.Instantiate(prefab, Root.transform.position, Quaternion.identity, Root.transform);
                Boss = actor.GetComponent(TypeOf("Enemies.BigMouth"));
                BossHealth = actor.GetComponent(TypeOf("Combat.Health"));
                Physics.SyncTransforms();
                Call(Boss, "BeginIntro", Player.transform, null,
                    new Bounds(Root.transform.position + Vector3.up, new Vector3(18f, 5f, 16f)), 73);
                Call(Boss, "Activate");
                Assert.That(State(Boss), Is.EqualTo("Move"));
            }

            internal GameObject Box(string name, Vector3 center, Vector3 size)
            {
                var box = new GameObject(name);
                box.transform.SetParent(Root.transform, false);
                box.transform.localPosition = center;
                box.AddComponent<BoxCollider>().size = size;
                return box;
            }

            internal void Place(Vector3 local)
            {
                Call(motor, "PlaceInRoom", Root.transform.TransformPoint(local), Quaternion.identity);
                Physics.SyncTransforms();
            }

            internal void Pad(Vector2 direction) =>
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = direction });

            public void Dispose()
            {
                Time.timeScale = oldScale;
                Effects.SetValue(null, oldEffects);
                if (!hadEffects)
                {
                    PlayerPrefs.DeleteKey(EffectsKey);
                    PlayerPrefs.Save();
                }
                if (pad?.added == true) InputSystem.RemoveDevice(pad);
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
                if (Root != null)
                {
                    Root.SetActive(false);
                    Object.Destroy(Root);
                }
            }
        }
    }
}
#endif
