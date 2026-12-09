#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIStoryWorldTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;

        [TestCase("")]
        [TestCase("BeforeArt")]
        [TestCase("Legacy")]
        public void AllEightMemoriesAreAssignedOnStableReachableNonBossRooms(string catalogVersion)
        {
            var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor" + catalogVersion);
            Assert.That(config, Is.Not.Null);
            var run = Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true);
            var plan = run.GetMethod("PlanStoryRooms", Members);
            var seen = new HashSet<string>();
            Predicate<RoomTemplate> boss = catalogVersion == "" ?
                item => item.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited" : null;
            foreach (var modifiers in new[] { FloorModifier.None, FloorModifier.GoodMemories, FloorModifier.StrangeBirthday })
            {
                for (int seed = -48; seed < 48; seed++)
                {
                    bool routes = (seed & 1) == 0;
                    var first = FloorGenerator.Generate(config, seed, boss, modifiers, routes);
                    var replay = FloorGenerator.Generate(config, seed, boss, modifiers, routes);
                    var actual = (int[])plan.Invoke(null, new object[] { first });
                    Assert.That(actual, Has.Length.EqualTo(8));
                    Assert.That(actual, Is.EqualTo(plan.Invoke(null, new object[] { replay })));
                    Assert.That(actual.GroupBy(id => id).Max(x => x.Count()), Is.LessThanOrEqualTo(2));
                    var reachable = OrdinaryReachable(first);
                    foreach (int id in actual)
                    {
                        Assert.That(reachable, Does.Contain(id), catalogVersion + ":" + seed);
                        Assert.That(id, Is.Not.EqualTo(first.Routes.DangerRoomId));
                        Assert.That(id, Is.Not.EqualTo(first.Routes.RareEventRoomId));
                    }
                    seen.Add(string.Join(",", actual));
                }
            }
            Assert.That(seen.Count, Is.GreaterThan(50), "Room placement should respond to floor layout.");
        }

        [Test]
        public void StorySitesInAuthoredRoomsRemainOutsideProtectedEntranceLanes()
        {
            var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var run = Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true);
            var floor = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            var spaceType = floor.GetNestedType("EncounterSpace", BindingFlags.NonPublic);
            var constructor = spaceType.GetConstructors(Members).Single();
            var choose = spaceType.GetMethod("StoryLocation", Members);
            var plan = run.GetMethod("PlanStoryRooms", Members);
            var pointIndex = spaceType.GetMethod("Point", Members);
            var slots = spaceType.GetProperty("EnemyEntranceCells", Members);
            var visited = new HashSet<string>();
            for (int seed = 0; seed < 8; seed++)
            {
                var layout = FloorGenerator.Generate(config, seed,
                    t => t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",
                    FloorModifier.None, true);
                var assigned = (int[])plan.Invoke(null, new object[] { layout });
                foreach (var group in assigned.Select((room, memory) => (room, memory)).GroupBy(x => x.room))
                {
                    var room = layout.Rooms[group.Key];
                    string fixture = room.Template.Identifier + ":" + room.Exits + ":" + string.Join(",", group.Select(g => g.memory));
                    if (!visited.Add(fixture))
                        continue;
                    var root = new GameObject("Story site placement fixture");
                    root.SetActive(false);
                    try
                    {
                        UnityEngine.Object.Instantiate(room.Template.Environment, root.transform);
                        object space = constructor.Invoke(new object[] { root.transform, room, room.Template.RoomSize,
                            room.Template.EntryPoints.ToArray(), true });
                        var entrance = (bool[])slots.GetValue(space);
                        var reserved = new List<Vector3>();
                        var reward = room.Template.RewardPoint;
                        foreach (var placement in group)
                        {
                            int i = placement.memory;
                            Vector2 size = room.Template.RoomSize;
                            var desired = new Vector3(size.x * (i % 2 == 0 ? -.29f : .29f), 0f,
                                size.y * (i % 4 < 2 ? .27f : -.25f));
                            var site = (Vector3?)choose.Invoke(space, new object[] { desired, reward, reward, null, reserved });
                            Assert.That(site.HasValue, Is.True, fixture);
                            Assert.That(reserved, Has.No.Member(site.Value), fixture);
                            int index = Enumerable.Range(0, entrance.Length).Single(cell =>
                                (Vector3)pointIndex.Invoke(space, new object[] { cell }) == site.Value);
                            Assert.That(entrance[index], Is.False, fixture);
                            reserved.Add(site.Value);
                        }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(root); }
                }
            }
            Assert.That(visited.Count, Is.GreaterThan(8));
        }

        private static HashSet<int> OrdinaryReachable(FloorLayout floor)
        {
            var first = floor.Rooms[0];
            var visited = new HashSet<int> { first.Id };
            var queue = new Queue<FloorRoom>();
            queue.Enqueue(first);
            while (queue.TryDequeue(out var room))
            {
                for (int side = 0; side < 4; side++)
                {
                    if (!floor.TryGetNeighbor(room, FloorGrid.Direction(side), out var next) ||
                        next.Kind is RoomKind.Boss or RoomKind.Secret ||
                        next.Id == floor.Routes.GatedRoomId ||
                        next.Id == floor.Routes.ConditionalRoomId ||
                        next.Id == floor.Routes.PostBossRoomId || !visited.Add(next.Id))
                        continue;
                    queue.Enqueue(next);
                }
            }
            return visited;
        }
    }
}
#endif
