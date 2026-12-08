#if UNITY_EDITOR
using System;
using System.Collections;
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
    public sealed class FloorModifierCombatTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private const string HasSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private const string SeedKey = "FamilyPortrait.FloorPreview.Seed";
        private Component run, floor;

        [UnityTearDown]
        public IEnumerator Clean()
        {
            SessionState.EraseBool(HasSeed);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator ModifiedEncountersPreserveSafetyAndDeterminism()
        {
            yield return OpenFloor();
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            MethodInfo plan = GameType("Floors.EnemyEncounter").GetMethod("PlanFloorWithModifiers", Members);
            Array input = Field<Array>(floor, "enemyPrefabs");
            int baseSpecial = 0, strangeSpecial = 0, baseVariants = 0, strangeVariants = 0,
                pressureRaised = 0, baseMulti = 0;
            for (int seed = -64; seed < 96; seed++)
            {
                var layout = FloorGenerator.Generate(config, seed, t => ChildhoodBossUnlocks.None.Allows(t));
                var baseline = Plans(FloorModifier.None, 0);
                var strange = Plans(FloorModifier.BrokenReality, 0);
                var twin = Plans(FloorModifier.BrokenReality, 0);
                var quiet = Plans(FloorModifier.QuietDay, 0);
                var pressure = Plans(FloorModifier.FamilyPressure, 2);
                foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                {
                    var first = baseline.GetValue(room.Id);
                    var odd = strange.GetValue(room.Id);
                    var second = twin.GetValue(room.Id);
                    var single = quiet.GetValue(room.Id);
                    var pressured = pressure.GetValue(room.Id);
                    var baseRoster = Field<Array>(first, "Roster");
                    var roster = Field<Array>(odd, "Roster");
                    string style = Field<object>(odd, "Style").ToString();
                    Assert.That(roster, Is.EqualTo(Field<Array>(second, "Roster")), $"seed {seed}, room {room.Id}");
                    Assert.That(Field<Array>(odd, "Variants"), Is.EqualTo(Field<Array>(second, "Variants")));
                    Assert.That(Field<object>(second, "Style").ToString(), Is.EqualTo(style));
                    Assert.That(Field<Array>(single, "Roster").Length, Is.EqualTo(1));
                    Assert.That(roster.Length, Is.InRange(1, 3));
                    Assert.That(roster.Cast<object>().Count(e => e.ToString() is "Watcher" or "Mockery"), Is.AtMost(1));
                    Assert.That(Field<int>(pressured, "Budget"), Is.InRange(Field<int>(first, "Budget"), 8));
                    int spend = roster.Cast<object>().Sum(e => config.Encounters.Cost(Convert.ToInt32(e))) +
                        Field<Array>(odd, "Variants").Cast<object>().Sum(e =>
                            e.ToString() == "Elite" ? 2 : e.ToString() == "None" ? 0 : 1);
                    Assert.That(spend, Is.AtMost(Field<int>(odd, "Budget")));
                    if (room.Depth == 1)
                        Assert.That(roster, Is.EqualTo(baseRoster));
                    baseSpecial += Field<object>(first, "Style").ToString() == "Group" ? 0 : 1;
                    strangeSpecial += style == "Group" ? 0 : 1;
                    baseVariants += Field<Array>(first, "Variants").Cast<object>().Count(e => e.ToString() != "None");
                    strangeVariants += Field<Array>(odd, "Variants").Cast<object>().Count(e => e.ToString() != "None");
                    pressureRaised += Field<int>(pressured, "Budget") > Field<int>(first, "Budget") ? 1 : 0;
                    baseMulti += baseRoster.Length > 1 ? 1 : 0;
                }
                Array Plans(FloorModifier modifier, int extra) => (Array)plan.Invoke(null,
                    new object[] { layout, input, config.Encounters, modifier, extra });
            }
            Assert.That(baseMulti, Is.GreaterThan(0));
            Assert.That(strangeSpecial, Is.GreaterThan(baseSpecial));
            Assert.That(strangeVariants, Is.GreaterThan(baseVariants));
            Assert.That(pressureRaised, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator EnemyClockComposesWithDeadSilenceAndPlayerKeepsPassiveBonuses()
        {
            yield return OpenFloor();
            var hero = Prop<Component>(run, "Player");
            var health = Prop<Component>(hero, "Health");
            MethodInfo set = hero.GetType().GetMethod("SetFloorCombatModifiers", Members);
            set.Invoke(hero, new object[] { false, 0, false });
            float baseRate = Field<float>(Prop<object>(hero, "Stats"), "FireRate");
            float baseBossClock = Prop<float>(health, "BossClockScale");
            set.Invoke(hero, new object[] { true, 2, true });
            Assert.That(Field<float>(Prop<object>(hero, "Stats"), "FireRate"), Is.EqualTo(baseRate * 1.10f).Within(.0001f));
            Assert.That(Prop<float>(health, "EncounterClockMultiplier"), Is.EqualTo(1.21f).Within(.0001f));
            Assert.That(Prop<bool>(health, "UnwantedAttention"), Is.True);
            Assert.That(Prop<float>(health, "BossClockScale"), Is.GreaterThan(baseBossClock));
            health.GetType().GetProperty("HostileClockScale", Members).SetValue(health, .55f);
            Assert.That(Prop<float>(health, "BossClockScale"), Is.LessThan(baseBossClock));
            set.Invoke(hero, new object[] { false, 0, false });
            Assert.That(Prop<float>(health, "HostileClockScale"), Is.EqualTo(.55f));
            Assert.That(Field<float>(Prop<object>(hero, "Stats"), "FireRate"), Is.EqualTo(baseRate).Within(.0001f));
        }

        private IEnumerator OpenFloor()
        {
            SessionState.SetInt(SeedKey, 41);
            SessionState.SetBool(HasSeed, true);
            yield return SceneManager.LoadSceneAsync("Childhood");
            run = (Component)UnityEngine.Object.FindFirstObjectByType(GameType("Childhood.Stage02Run"));
            Assert.That(run, Is.Not.Null);
            float timeout = Time.realtimeSinceStartup + 6f;
            while ((floor = Prop<Component>(run, "Floor")) == null && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That(floor, Is.Not.Null);
        }

        private static Type GameType(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Members).GetValue(target);
        private static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
    }
}
#endif
