#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class EncounterDirectorPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private const string HasSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private const string SeedKey = "FamilyPortrait.FloorPreview.Seed";
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private Component run, floor, player;
        private string overrideBefore;

        [SetUp]
        public void IsolateSave()
        {
            overrideBefore = System.Environment.GetEnvironmentVariable("FP_TEST_RUN_CHECKPOINT_ROOT");
            System.Environment.SetEnvironmentVariable("FP_TEST_RUN_CHECKPOINT_ROOT", null);
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            SessionState.EraseBool(HasSeed);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            System.Environment.SetEnvironmentVariable("FP_TEST_RUN_CHECKPOINT_ROOT", overrideBefore);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator SameSeedBudgetsRolePairsAndScenariosAreStable()
        {
            yield return Open(41);
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            var styles = new HashSet<string>();
            int distinctPairs = 0;
            var pairKeys = new HashSet<string>();

            for (int seed = -64; seed < 96; seed++)
            {
                var layout = FloorGenerator.Generate(config, seed, t => ChildhoodBossUnlocks.None.Allows(t));
                var first = Plans(layout, config);
                var second = Plans(layout, config);
                foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                {
                    var plan = first.GetValue(room.Id);
                    var other = second.GetValue(room.Id);
                    string style = Field<object>(plan, "Style").ToString();
                    styles.Add(style);
                    var roster = Field<Array>(plan, "Roster").Cast<object>().ToArray();
                    var variant = Field<Array>(plan, "Variants").Cast<object>().ToArray();
                    Assert.That(roster, Is.EqualTo(Field<Array>(other, "Roster").Cast<object>().ToArray()), $"seed {seed}");
                    Assert.That(variant, Is.EqualTo(Field<Array>(other, "Variants").Cast<object>().ToArray()), $"seed {seed}");
                    Assert.That(Field<object>(other, "Style").ToString(), Is.EqualTo(style));
                    Assert.That(roster.Length, Is.GreaterThan(0));
                    int cost = roster.Sum(k => config.Encounters.Cost(Convert.ToInt32(k))) +
                        variant.Sum(k => k.ToString() == "Elite" ? 2 : k.ToString() == "None" ? 0 : 1);
                    Assert.That(cost, Is.LessThanOrEqualTo(Field<int>(plan, "Budget")), $"seed {seed}, room {room.Id}");
                    Assert.That(roster.Count(k => k.ToString() is "Watcher" or "Mockery"), Is.LessThanOrEqualTo(1));
                    if (room.Depth == 1)
                        Assert.That(roster.Select(k => k.ToString()), Is.EqualTo(new[] { "Whisper" }));
                    if (roster.Length > 1)
                    {
                        pairKeys.Add(string.Join("+", roster.Select(k => k.ToString()).OrderBy(k => k)));
                        distinctPairs++;
                    }
                }
            }

            Assert.That(styles, Is.EquivalentTo(new[] { "Group", "Waves", "Ambush", "Elite" }));
            Assert.That(pairKeys.Count, Is.GreaterThanOrEqualTo(7));
            TestContext.WriteLine($"160 seeds: {distinctPairs} combination rooms and {pairKeys.Count} distinct rosters.");
        }

        [UnityTest]
        public IEnumerator OrdinaryArenaLocksAcrossWavesAndAmbushUsesSafeSpawns()
        {
            yield return Open(41);
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            foreach (string wanted in new[] { "Group", "Waves", "Ambush", "Elite" })
            {
                int seed = FindSeed(config, wanted);
                yield return Open(seed);
                var layout = Prop<FloorLayout>(floor, "Layout");
                var plans = Field<Array>(floor, "encounterPlans");
                var target = layout.Rooms.First(r => r.Kind == RoomKind.Combat &&
                    IsWanted(plans.GetValue(r.Id), wanted));
                var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                    .First(s => layout.TryGetNeighbor(target, s, out var from) && from.Kind != RoomKind.Secret);
                Call(floor, "Enter", target, FloorGrid.Opposite(side));
                var room = Prop<Component>(run, "CurrentRoom");
                Assert.That(Prop<object>(room, "StyleOfEncounter").ToString(), Is.EqualTo(wanted),
                    $"seed {seed}, {target.Template.Identifier}");
                Assert.That(Prop<object>(room, "State").ToString(), Is.EqualTo("Active"));
                AssertDoors(room, "Blocked");

                if (wanted == "Ambush")
                {
                    Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero, "A warning precedes the ambush.");
                    Assert.That(Prop<bool>(room, "AmbushPending"), Is.True);
                    yield return Until(() => Prop<int>(run, "EnemyCount") == 2);
                }

                var opponents = Enemies(room);
                Assert.That(opponents, Is.Not.Empty);
                int blocking = 1 << LayerMask.NameToLayer("EnvironmentSolid");
                foreach (var enemy in opponents)
                {
                    var at = enemy.transform.position;
                    Vector3 between = at - player.transform.position;
                    between.y = 0;
                    Assert.That(between.magnitude, Is.GreaterThan(2.4f), $"seed {seed}, {wanted} spawn");
                    Assert.That(Physics.CheckSphere(at + Vector3.up * .75f, .29f, blocking,
                        QueryTriggerInteraction.Ignore), Is.False, $"seed {seed}, {wanted} spawn overlaps furniture");
                }

                if (wanted == "Group")
                {
                    Call(Prop<Component>(run, "Health"), "Configure", 40f, 0f);
                    float until = Time.realtimeSinceStartup + 4f;
                    bool sawAttack = false;
                    while (Time.realtimeSinceStartup < until)
                    {
                        var active = Enemies(room).Count(e => Prop<object>(e, "CurrentState").ToString() is "Telegraph" or "Attack");
                        sawAttack |= active > 0;
                        Assert.That(active, Is.LessThanOrEqualTo(1), "Attacks must not commit simultaneously.");
                        yield return null;
                    }
                    Assert.That(sawAttack, Is.True);
                }
                if (wanted == "Elite")
                    Assert.That(Prop<string>(opponents.Single(), "VariantId"), Is.EqualTo("elite"));

                Kill(room);
                if (wanted == "Waves")
                {
                    yield return Until(() => Prop<bool>(room, "BetweenWaves"));
                    AssertDoors(room, "Blocked");
                    yield return Until(() => Prop<int>(room, "ChallengeWave") == 2);
                    Assert.That(Enemies(room), Is.Not.Empty);
                    Kill(room);
                }

                yield return Until(() => Prop<object>(room, "State").ToString() == "Cleared");
                AssertDoors(room, "Open");
                Assert.That(Prop<bool>(room, "IsChallenge"), Is.False);
                TestContext.WriteLine($"{wanted}: seed {seed}, {target.Template.Identifier}");
            }
        }

        private Array Plans(FloorLayout layout, FloorConfiguration config) =>
            (Array)Type.GetType("FamilyPortrait.Floors.EnemyEncounter, Assembly-CSharp", true)
                .GetMethod("PlanFloor", Members).Invoke(null, new object[] { layout, Field<Array>(floor, "enemyPrefabs"), config.Encounters });

        private static bool IsWanted(object plan, string style) =>
            Field<object>(plan, "Style").ToString() == style &&
            (style != "Group" || Field<Array>(plan, "Roster").Length == 2);

        private int FindSeed(FloorConfiguration config, string style)
        {
            for (int seed = 1; seed < 500; seed++)
            {
                var layout = FloorGenerator.Generate(config, seed, t => ChildhoodBossUnlocks.None.Allows(t));
                var plans = Plans(layout, config);
                if (layout.Rooms.Any(r => r.Kind == RoomKind.Combat && IsWanted(plans.GetValue(r.Id), style)))
                    return seed;
            }
            throw new AssertionException($"No seed produced {style}.");
        }

        private IEnumerator Open(int seed)
        {
            SessionState.SetInt(SeedKey, seed);
            UnityEditor.SessionState.SetInt(FamilyPortrait.Floors.FloorModifierRules.PreviewOverrideKey, 0);
            UnityEditor.SessionState.SetBool(FamilyPortrait.Floors.RoomFormatPlan.PreviewLegacyKey, true);
            SessionState.SetBool(HasSeed, true);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return null;
            run = (Component)UnityEngine.Object.FindFirstObjectByType(Type.GetType(
                "FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true));
            floor = Prop<Component>(run, "Floor");
            player = Prop<Component>(run, "Player");
        }

        private static Component[] Enemies(Component room) => room.GetComponentsInChildren<MonoBehaviour>()
            .Where(e => e.GetType().Name == "Stage02Enemy" &&
                Prop<object>(e, "CurrentState").ToString() != "Death").Cast<Component>().ToArray();

        private void Kill(Component room)
        {
            foreach (var enemy in Enemies(room))
                Call(Prop<Component>(enemy, "EnemyHealth"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
        }

        private static void AssertDoors(Component room, string expected) =>
            Assert.That(room.GetComponentsInChildren<MonoBehaviour>().Where(d => d.GetType().Name == "RoomDoor")
                .Select(d => Prop<object>(d, "State").ToString()).ToArray(), Has.All.EqualTo(expected));

        private static IEnumerator Until(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 9f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(done(), Is.True, "Timed out waiting for the encounter.");
        }

        private static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Members).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
    }
}
#endif
