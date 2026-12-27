using System;
using System.Collections.Generic;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIISpecialCombatPlacementTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void SpecialFightsSpawnTwoReachableEnemiesAwayFromEntrancesInRealRoomPrefabs()
        {
            var configuration = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(configuration, Is.Not.Null);
            var runtime = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            var probe = runtime.GetNestedType("EncounterSpace", BindingFlags.NonPublic);
            var openingType = Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
            var dressingType = Type.GetType("FamilyPortrait.Environment.RoomDressing, Assembly-CSharp", true);
            var selection = new Dictionary<(string template, RoomExits entrance, ChildhoodIISpecialRoomKind kind), int>();
            var directions = new Dictionary<ChildhoodIISpecialRoomKind, HashSet<RoomExits>>();
            var clearance = Mathf.Max(3.2f, configuration.Encounters.EntryClearance);

            for (int seed = -256; seed < 256; seed++)
            {
                var layout = FloorGenerator.Generate(configuration, seed, t =>
                    t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",
                    FloorModifier.None, true).WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                foreach (var room in layout.Rooms)
                {
                    var kind = layout.SpecialRooms.KindFor(room.Id);
                    bool trial = kind == ChildhoodIISpecialRoomKind.DoubleTrouble;
                    if (!trial && kind != ChildhoodIISpecialRoomKind.WrongDoor)
                        continue;
                    var key = (room.Template.Identifier, room.Exits, kind);
                    selection.TryGetValue(key, out int seen);
                    if (seen >= 2)
                        continue;
                    selection[key] = seen + 1;
                    if (!directions.TryGetValue(kind, out var allSides))
                        directions.Add(kind, allSides = new HashSet<RoomExits>());
                    allSides.Add(room.Exits);
                    RunPrefabCase(probe, room, openingType, dressingType, trial, clearance);
                }
            }

            Assert.That(directions.ContainsKey(ChildhoodIISpecialRoomKind.WrongDoor), Is.True);
            Assert.That(directions.ContainsKey(ChildhoodIISpecialRoomKind.DoubleTrouble), Is.True);
            Assert.That(selection.Count, Is.GreaterThanOrEqualTo(8), "Test unique template and entry combinations.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PsycheFurnitureKeepsBothItemsReachableFromEverySide(bool second)
        {
            var configuration = second ? Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor") :
                AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            var runtime = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            var probe = runtime.GetNestedType("EncounterSpace", BindingFlags.NonPublic);
            var openings = Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
            var dressing = Type.GetType("FamilyPortrait.Environment.RoomDressing, Assembly-CSharp", true);
            var variants = new HashSet<(string, RoomExits, ChildhoodIISpecialRoomKind)>();
            var directions = new HashSet<RoomExits>();
            for (int seed = 0; seed < 512; seed++)
            {
                var layout = FloorGenerator.Generate(configuration, seed, null, FloorModifier.None, true)
                    .WithChildhoodIISpecialRooms(second ? ChildhoodIISpecialRoomPlan.CurrentVersion : 0);
                var plan = PsycheRoomPlan.Find(layout);
                if (plan == null) continue;
                foreach (bool hurt in new[] { false, true })
                {
                    var kind = plan.Resolve(hurt);
                    if (!PsycheRoomPlan.IsPsyche(kind) ||
                        !variants.Add((plan.Site.Template.Identifier, plan.Site.Exits, kind))) continue;
                    directions.Add(plan.Site.Exits);
                    RunPrefabCase(probe, plan.Site, openings, dressing, false, 0, kind);
                }
            }
            Debug.Log($"Psyche furniture II={second} variants={variants.Count} orientations={directions.Count}");
            Assert.That(directions.Count, Is.EqualTo(4));
        }

        private static void RunPrefabCase(Type probe, FloorRoom room, Type openingType,
            Type dressingType, bool trial, float clearance, ChildhoodIISpecialRoomKind psyche = ChildhoodIISpecialRoomKind.None)
        {
            var root = new GameObject("Special fight placement test");
            root.SetActive(false);
            try
            {
                var environment = Object.Instantiate(room.Template.Environment, root.transform);
                var dressing = environment.GetComponentInChildren(dressingType, true);
                if (dressing != null)
                    dressingType.GetMethod("Apply", Instance).Invoke(dressing, new object[] { room.ContentSeed, null });
                int side = -1;
                var openings = Array.CreateInstance(openingType, 4);
                foreach (Component opening in environment.GetComponentsInChildren(openingType, true))
                {
                    if (!Enum.TryParse(opening.name, out RoomExits direction))
                        continue;
                    for (int i = 0; i < 4; i++)
                    {
                        if (FloorGrid.Direction(i) != direction)
                            continue;
                        openings.SetValue(opening, i);
                        if (room.Exits == direction)
                            side = i;
                        openingType.GetMethod("SetDoorEnabled", Instance).Invoke(opening, new object[] { room.Exits == direction });
                    }
                }
                Assert.That(side, Is.GreaterThanOrEqualTo(0), $"No authored entry in {room.Template.Identifier}");
                object space = probe.GetConstructors(Instance)[0].Invoke(new object[] { root.transform, room, null, null, true });
                probe.GetMethod("ProtectEnemyEntrances", Instance).Invoke(space, new object[] { openings });
                Vector3 arrival = (Vector3)probe.GetMethod("PlayerEntry", Instance).Invoke(space, new object[] { side });
                if (PsycheRoomPlan.IsPsyche(psyche))
                {
                    object[] sites = {side, room.Template.RewardPoint, psyche, null, null};
                    probe.GetMethod("ChooseSpecialSites", Instance).Invoke(space, sites);
                    string details = $"{room.Template.Identifier} from {room.Exits}";
                    Assert.That(sites[3], Is.Not.Null, details);
                    Assert.That(sites[4], Is.Not.Null, details);
                    object[] path = {side, sites[3], sites[4], null, null};
                    Assert.That(probe.GetMethod("TryPsycheApproaches", Instance).Invoke(space, path), Is.True, details);
                    Assert.That(Vector3.Distance((Vector3)sites[3], (Vector3)sites[4]), Is.GreaterThanOrEqualTo(3f), details);
                    for (int j = 0; j < 2; j++)
                        Assert.That(Vector3.Distance((Vector3)sites[3+j], (Vector3)path[3+j]), Is.InRange(1.34f,1.48f), details);
                    return;
                }
                Vector3 origin = arrival;
                if (trial)
                {
                    object[] sites = { side, room.Template.RewardPoint, ChildhoodIISpecialRoomKind.DoubleTrouble, null, null };
                    probe.GetMethod("ChooseSpecialSites", Instance).Invoke(space, sites);
                    Assert.That(sites[3], Is.TypeOf<Vector3>(), $"No bell site in {room.Template.Identifier}");
                    origin = (Vector3)sites[3];
                }

                object[] pairs = { origin, arrival, clearance, trial, null, null };
                string context = $"{room.Template.Identifier} from {room.Exits}, content seed {room.ContentSeed}";
                Assert.That(probe.GetMethod("TrySpecialPair", Instance).Invoke(space, pairs), Is.EqualTo(true), context);
                var first = (Vector3)pairs[4];
                var second = (Vector3)pairs[5];
                origin.y = 0f;
                Assert.That(Vector3.Distance(first, origin), Is.GreaterThanOrEqualTo(clearance - .001f), context);
                Assert.That(Vector3.Distance(second, origin), Is.GreaterThanOrEqualTo(clearance - .001f), context);
                Assert.That(Vector3.Distance(first, second), Is.GreaterThanOrEqualTo(2.449f), context);
                Vector3 door = ((Component)openings.GetValue(side)).transform.position;
                door.y = 0f;
                Assert.That(Vector3.Distance(first, door), Is.GreaterThan(1.65f), context);
                Assert.That(Vector3.Distance(second, door), Is.GreaterThan(1.65f), context);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
