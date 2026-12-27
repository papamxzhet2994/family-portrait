using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIISpecialRoomGenerationTests
    {
        [Test]
        public void SpecialRoomsAreUniqueOptionalLeavesAndDoNotChangeLegacyLayoutsOrTheBossRoute()
        {
            var secondFloor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(secondFloor, Is.Not.Null);
            var variantsSeen = new HashSet<ChildhoodIISpecialRoomKind>();
            var shapesSeen = new HashSet<string>();
            foreach (var modifier in new[] { FloorModifier.None, FloorModifier.StrangeBirthday, FloorModifier.GoodMemories })
            for (int i = -128; i < 128; i++)
            {
                int seed = unchecked(i * 1632917);
                var plain = FloorGenerator.Generate(secondFloor, seed, null, modifier, true);
                var plan = Specialize(plain);
                var repeated = Specialize(FloorGenerator.Generate(secondFloor, seed, null, modifier, true));
                Assert.That(plan.Rooms, Is.SameAs(plain.Rooms), "Cell, exit, identity and template assignments must not change.");
                Assert.That(plan.Routes, Is.SameAs(plain.Routes));
                Assert.That(plain.SpecialRooms.Count, Is.Zero, "A legacy recipe never silently receives a new reward.");
                Assert.That(plan.WithChildhoodIISpecialRooms(0).SpecialRooms.Count, Is.Zero);
                Assert.That(plan.SpecialRooms.Count, Is.InRange(0, 4));
                Assert.That(plan.SpecialRooms.KindFor(-1), Is.EqualTo(ChildhoodIISpecialRoomKind.None));
                Assert.That(plan.SpecialRooms.KindFor(plan.Rooms.Count), Is.EqualTo(ChildhoodIISpecialRoomKind.None));

                var variantsHere = new HashSet<ChildhoodIISpecialRoomKind>();
                foreach (var room in plan.Rooms)
                {
                    var kind = plan.SpecialRooms.KindFor(room.Id);
                    Assert.That(kind, Is.EqualTo(repeated.SpecialRooms.KindFor(room.Id)), $"Seed {seed}, room #{room.Id}");
                    if (kind == ChildhoodIISpecialRoomKind.None)
                        continue;
                    Assert.That(variantsHere.Add(kind), Is.True, "A special encounter must not be farmable in multiple rooms.");
                    Assert.That(ChildhoodIISpecialRoomPlan.Title(kind), Is.Not.Empty);
                    Assert.That(room.Depth, Is.GreaterThanOrEqualTo(2));
                    var exits = (int)room.Exits;
                    Assert.That(exits != 0 && (exits & (exits - 1)) == 0, Is.True, "No special room can be a through route.");
                    Assert.That(plan.TryGetNeighbor(room, room.Exits, out var host), Is.True);
                    Assert.That(host.Kind, Is.Not.EqualTo(RoomKind.Start).And.Not.EqualTo(RoomKind.Boss));
                    Assert.That(room.Id, Is.Not.EqualTo(plain.Routes.PostBossRoomId));
                    if (kind == ChildhoodIISpecialRoomKind.WrongDoor)
                    {
                        Assert.That(room.Kind, Is.Not.EqualTo(RoomKind.Secret), "Only the cracked wall uses the default secret gate.");
                        Assert.That(room.Id, Is.Not.EqualTo(plain.Routes.GatedRoomId));
                    }
                    if (kind == ChildhoodIISpecialRoomKind.BehindTheWall)
                        Assert.That(room.Kind, Is.EqualTo(RoomKind.Secret), "Use the normal breakable entrance.");
                    if (kind == ChildhoodIISpecialRoomKind.DoubleTrouble)
                        Assert.That(room.Kind, Is.EqualTo(RoomKind.Challenge));
                }

                Assert.That(variantsHere.Count, Is.EqualTo(plan.SpecialRooms.Count));
                Assert.That(variantsHere.Contains(ChildhoodIISpecialRoomKind.WrongDoor) &&
                    variantsHere.Contains(ChildhoodIISpecialRoomKind.BehindTheWall), Is.False);
                variantsSeen.UnionWith(variantsHere);
                shapesSeen.Add(string.Join(",", plan.Rooms.Select(r => plan.SpecialRooms.KindFor(r.Id))));

                var reachable = FreeReachable(plan);
                Assert.That(reachable, Does.Contain(plan.Rooms.Single(r => r.Kind == RoomKind.Boss).Id),
                    $"Blocking every optional room and gate still leaves a path, seed {seed}.");
                int treasure = plan.Rooms.Single(r => r.Kind == RoomKind.Treasure).Id;
                Assert.That(reachable.Contains(treasure), Is.EqualTo(FreeReachable(plain).Contains(treasure)));
            }

            var supported = Enum.GetValues(typeof(ChildhoodIISpecialRoomKind)).Cast<ChildhoodIISpecialRoomKind>()
                .Where(kind => kind != ChildhoodIISpecialRoomKind.None && !PsycheRoomPlan.IsPsyche(kind));
            CollectionAssert.AreEquivalent(supported, variantsSeen);
            Assert.That(shapesSeen.Count, Is.GreaterThan(32), "Room types should vary across runs.");
        }

        [Test]
        public void FirstFloorAndLegacySecondFloorDoNotReceiveSpecialRooms()
        {
            var firstFloor = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            var secondFloor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(firstFloor, Is.Not.Null);
            Assert.That(secondFloor, Is.Not.Null);
            for (int seed = -16; seed < 16; seed++)
            {
                var first = FloorGenerator.Generate(firstFloor, seed, null, FloorModifier.None, true);
                Assert.That(Specialize(first), Is.SameAs(first));
                var second = FloorGenerator.Generate(secondFloor, seed, null, FloorModifier.None, true);
                Assert.That(second.WithChildhoodIISpecialRooms(0), Is.SameAs(second));
            }
        }

        private static FloorLayout Specialize(FloorLayout layout) =>
            layout.WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);

        private static HashSet<int> FreeReachable(FloorLayout layout)
        {
            var seen = new HashSet<int> { 0 };
            var queue = new Queue<FloorRoom>();
            queue.Enqueue(layout.Rooms[0]);
            while (queue.TryDequeue(out var room))
            for (int i = 0; i < 4; i++)
            {
                if (!layout.TryGetNeighbor(room, FloorGrid.Direction(i), out var next) ||
                    next.Kind == RoomKind.Secret || next.Id == layout.Routes.GatedRoomId ||
                    next.Id == layout.Routes.ConditionalRoomId || next.Id == layout.Routes.PostBossRoomId ||
                    layout.Routes.SecretShortcut is { } hidden && hidden.Includes(room.Id, next.Id) ||
                    layout.SpecialRooms.KindFor(next.Id) != ChildhoodIISpecialRoomKind.None || !seen.Add(next.Id))
                    continue;
                queue.Enqueue(next);
            }
            return seen;
        }
    }
}
