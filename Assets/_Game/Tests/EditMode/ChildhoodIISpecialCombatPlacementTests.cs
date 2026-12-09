using System;
using System.Collections.Generic;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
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

        private static void RunPrefabCase(Type probe, FloorRoom room, Type openingType,
            Type dressingType, bool trial, float clearance)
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
