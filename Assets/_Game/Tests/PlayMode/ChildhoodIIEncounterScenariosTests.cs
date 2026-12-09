#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIEncounterScenariosTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject arena, player;
        private Component room, door;
        private int relocations;

        [TearDown]
        public void Reset()
        {
            Time.timeScale = 1f;
            if (arena != null)
                UnityEngine.Object.DestroyImmediate(arena);
            if (player != null)
                UnityEngine.Object.DestroyImmediate(player);
            relocations = 0;
        }

        [Test]
        public void EnhancedRecipeIsDeterministicAndKeepsThreatAndQuietBudgets()
        {
            var floor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(floor, Is.Not.Null);
            var planner = Game("Floors.EnemyEncounter");
            var types = new HashSet<string>();
            int threeActorWaves = 0;
            var costs = new Dictionary<string, int>
            {
                ["Whisper"] = 1, ["Watcher"] = 2, ["Puppet"] = 2, ["Twins"] = 2,
                ["Hollow"] = 3, ["Reflection"] = 3, ["BrokenDoll"] = 3, ["Grudge"] = 4
            };
            foreach (var factor in new[] { FloorModifier.None, FloorModifier.QuietDay })
            for (int seed = -128; seed < 128; seed++)
            {
                var layout = FloorGenerator.Generate(floor, seed, t =>
                    t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited", factor, true);
                object[] args = { layout, floor.Encounters, factor, 0, null, null, true };
                var plan = (Array)planner.GetMethod("PlanSecondFloorWithEnvironment", Members).Invoke(null, args);
                var repeat = (Array)planner.GetMethod("PlanSecondFloorWithEnvironment", Members).Invoke(null, args);
                int eliteRooms = 0;
                foreach (var combat in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                {
                    var first = plan.GetValue(combat.Id);
                    var second = repeat.GetValue(combat.Id);
                    string style = Field<object>(first, "Style").ToString();
                    string[] roster = Names(first, "Roster");
                    string[] variants = Names(first, "Variants");
                    types.Add(style);
                    Assert.That(roster, Is.EqualTo(Names(second, "Roster")));
                    Assert.That(variants, Is.EqualTo(Names(second, "Variants")));
                    Assert.That(style, Is.EqualTo(Field<object>(second, "Style").ToString()));
                    Assert.That(roster.Sum(k => costs[k]) + variants.Sum(v => v == "Elite" ? 2 : v == "None" ? 0 : 1),
                        Is.LessThanOrEqualTo(Field<int>(first, "Budget")), $"Seed {seed}, room {combat.Id}");
                    if (style == "Elite")
                    {
                        eliteRooms++;
                        Assert.That(variants, Is.EqualTo(new[] { "Elite" }));
                        Assert.That(combat.Id, Is.Not.EqualTo(layout.Routes.DangerRoomId));
                    }
                    if (style == "Waves" && roster.Length == 3)
                        threeActorWaves++;
                    if (factor == FloorModifier.QuietDay || combat.Depth <= 1 || roster.Contains("Twins"))
                        Assert.That(style, Is.EqualTo("Group"));
                }
                Assert.That(eliteRooms, Is.LessThanOrEqualTo(1));
            }
            Assert.That(types, Is.EquivalentTo(new[] { "Group", "Waves", "Ambush", "Elite" }));
            Assert.That(threeActorWaves, Is.Positive);
        }

        [UnityTest]
        public IEnumerator InteractionWindupIsVisibleAndUsesLivePlayerWhenReinforcementsAppear()
        {
            Create("Ambush", true, 2);
            int warnings = 0;
            Subscribe("EnvironmentAmbushTelegraphed", () => warnings++);
            yield return null;
            Assert.That((bool)Call(room, "Enter", player.transform), Is.True);
            Assert.That(Property<bool>("EnvironmentAmbushArmed"), Is.True);
            Assert.That(Property<int>("Remaining"), Is.Zero);
            Assert.That(GoDoorState(), Is.EqualTo("Blocked"));

            Assert.That((bool)Call(room, "NotifyEnvironmentInteraction"), Is.True);
            Assert.That((bool)Call(room, "NotifyEnvironmentInteraction"), Is.False);
            Assert.That(warnings, Is.EqualTo(1));
            Transform notice = arena.transform.Find("Ambush · chalk notice");
            Assert.That(notice, Is.Not.Null);
            Assert.That(notice.GetComponent<MeshRenderer>().enabled, Is.True);
            Assert.That(Property<int>("Remaining"), Is.Zero);
            player.transform.position += new Vector3(1f, 0f, .5f);
            yield return Until(() => Property<int>("Remaining") == 2);
            Assert.That(notice.GetComponent<MeshRenderer>().enabled, Is.False);
            Assert.That(relocations, Is.EqualTo(1));
            Assert.That(Property<Array>("ActiveCombatEnemies").Cast<Component>().All(enemy =>
                Vector3.Distance(enemy.transform.position, player.transform.position) >= 3f), Is.True);
            DefeatActiveOpponents();
            yield return Until(() => GoDoorState() == "Open");
        }

        [UnityTest]
        public IEnumerator IgnoredPropFallsBackAndLaterWaveKeepsTheRoomLocked()
        {
            Create("Ambush", true, 2);
            int warnings = 0;
            Subscribe("EnvironmentAmbushTelegraphed", () => warnings++);
            yield return null;
            Assert.That((bool)Call(room, "Enter", player.transform), Is.True);
            AdvanceCurrentWait();
            yield return Until(() => warnings == 1);
            Assert.That(Property<bool>("EnvironmentAmbushArmed"), Is.False);
            Assert.That(Property<int>("Remaining"), Is.Zero);
            AdvanceCurrentWait();
            yield return Until(() => Property<int>("Remaining") == 2);
            DefeatActiveOpponents();
            yield return Until(() => GoDoorState() == "Open");
            Reset();

            Create("Waves", false, 3);
            yield return null;
            Assert.That((bool)Call(room, "Enter", player.transform), Is.True);
            Assert.That(Property<int>("ChallengeWave"), Is.EqualTo(1));
            Assert.That(Property<int>("Remaining"), Is.EqualTo(1));
            DefeatActiveOpponents();
            yield return Until(() => Property<bool>("BetweenWaves"));
            Assert.That(GoDoorState(), Is.EqualTo("Blocked"));
            AdvanceCurrentWait();
            yield return Until(() => Property<int>("ChallengeWave") == 2);
            Assert.That(Property<int>("Remaining"), Is.EqualTo(2));
            DefeatActiveOpponents();
            yield return Until(() => GoDoorState() == "Open");
        }

        [UnityTest]
        public IEnumerator MovingPastTheMarkedDeviceStartsTheWarningWithoutWaitingAtClosedDoors()
        {
            Create("Ambush", true, 2);
            player.transform.position = new Vector3(-5f, 0f, 0f);
            var device = new GameObject("Test ambush device").transform;
            device.SetParent(arena.transform, false);
            device.localPosition = new Vector3(-3.2f, 0f, 3f);
            Call(room, "SetEnvironmentAmbushAnchor", device);
            int warnings = 0;
            Subscribe("EnvironmentAmbushTelegraphed", () => warnings++);
            yield return null;
            Assert.That((bool)Call(room, "Enter", player.transform), Is.True);
            yield return Until(() => arena.transform.Find("Ambush · chalk notice") != null);
            Transform notice = arena.transform.Find("Ambush · chalk notice");
            Assert.That(notice.position, Is.EqualTo(device.position + Vector3.up * 1.13f));
            Assert.That(notice.GetComponent<MeshRenderer>().enabled, Is.True);
            Assert.That(warnings, Is.Zero);

            room.GetType().GetField("environmentAmbushEnteredAt", Members).SetValue(room, Time.time - 2f);
            player.transform.position = new Vector3(-2f, 0f, 2.8f); // Advanced, but approaching the device.
            yield return null;
            yield return null;
            Assert.That(Property<bool>("EnvironmentAmbushArmed"), Is.True);
            Assert.That(warnings, Is.Zero);

            player.transform.position = new Vector3(-1.75f, 0f, -2f); // Advanced past it on the other side.
            yield return Until(() => warnings == 1);
            Assert.That(Property<int>("Remaining"), Is.Zero, "A shorter wait still keeps the full warning.");
            Assert.That(GoDoorState(), Is.EqualTo("Blocked"));
            AdvanceCurrentWait();
            yield return Until(() => Property<int>("Remaining") == 2);
            Assert.That(notice.GetComponent<MeshRenderer>().enabled, Is.False);
        }

        private void Create(string style, bool hasProp, int count)
        {
            arena = new GameObject("Test CHILDHOOD II arena");
            arena.SetActive(false);
            room = arena.AddComponent(Game("Childhood.Stage02Room"));
            player = new GameObject("Test player");
            player.AddComponent(Game("Combat.Health"));
            var doorway = new GameObject("Test door");
            doorway.transform.SetParent(arena.transform, false);
            door = doorway.AddComponent(Game("Environment.RoomDoor"));
            var leaf = new GameObject("Test door leaf");
            leaf.transform.SetParent(doorway.transform, false);
            leaf.transform.localPosition = Vector3.left * 10f;
            door.GetType().GetField("leaf", Members).SetValue(door, leaf.AddComponent<BoxCollider>());
            var lockIndicator = new GameObject("Test door indicator");
            lockIndicator.transform.SetParent(doorway.transform, false);
            door.GetType().GetField("lockIndicator", Members).SetValue(door, lockIndicator);
            var doors = Array.CreateInstance(door.GetType(), 1);
            doors.SetValue(door, 0);
            var actorType = Game("Enemies.Stage02Enemy");
            var actors = Array.CreateInstance(actorType, count);
            for (int i = 0; i < count; i++)
            {
                var enemy = new GameObject($"Test encounter actor {i}");
                enemy.transform.SetParent(arena.transform, false);
                enemy.transform.localPosition = new Vector3(4f + i, 0f, 2f);
                actors.SetValue(enemy.AddComponent(actorType), i);
            }
            Call(room, "ConfigureFloorRoom", "Test room", new Vector2(16f, 12f), doors, actors, null, null, 0);
            Type relocateType = typeof(Func<,,>).MakeGenericType(actors.GetType(), typeof(Transform), actors.GetType());
            MethodInfo relocate = GetType().GetMethod(nameof(Relocate), Members).MakeGenericMethod(actorType);
            Call(room, "ConfigureEncounter", Enum.Parse(Game("Floors.EncounterStyle"), style), actors, new EncounterTuning(),
                Delegate.CreateDelegate(relocateType, this, relocate));
            Call(room, "ConfigureEnvironmentAmbush", hasProp);
            arena.SetActive(true);
        }

        private T[] Relocate<T>(T[] enemies, Transform liveActor) where T : Component
        {
            relocations++;
            for (int i = 0; i < enemies.Length; i++)
                enemies[i].transform.position = liveActor.position + new Vector3(4f, 0f, i * 1.8f);
            return enemies;
        }

        private void DefeatActiveOpponents()
        {
            foreach (Component enemy in Property<Array>("ActiveCombatEnemies"))
                Call(enemy.GetComponent(Game("Combat.Health")), "ApplyDamage", 1_000f, Vector3.zero, player);
        }

        private void AdvanceCurrentWait() => room.GetType().GetField("nextWaveAt", Members).SetValue(room, Time.time - .01f);
        private void Subscribe(string ev, Action action) =>
            room.GetType().GetEvent(ev, Members).GetAddMethod(true).Invoke(room, new object[] { action });
        private string GoDoorState() => door.GetType().GetProperty("State", Members).GetValue(door).ToString();
        private T Property<T>(string name) => (T)room.GetType().GetProperty(name, Members).GetValue(room);
        private static string[] Names(object value, string name) =>
            Field<Array>(value, name).Cast<object>().Select(x => x.ToString()).ToArray();
        private static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, Members).GetValue(value);
        private static Type Game(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static object Call(object value, string name, params object[] args) =>
            value.GetType().GetMethod(name, Members).Invoke(value, args);
        private static IEnumerator Until(Func<bool> done)
        {
            float timeout = Time.realtimeSinceStartup + 4f;
            while (!done() && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That(done(), Is.True);
        }
    }
}
#endif
