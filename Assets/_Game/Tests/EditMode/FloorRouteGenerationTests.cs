using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;

namespace FamilyPortrait.Tests
{
    public sealed class FloorRouteGenerationTests
    {
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";

        [Test]
        public void ModernRoutesAreDeterministicAndNeverGateTheOriginalBossPath()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            int alternatives = 0, shortcuts = 0, coins = 0, conditional = 0, events = 0, afterBoss = 0;
            for (int seed = -128; seed < 128; seed++)
            {
                var flags = FloorModifierRules.ForSeed(seed);
                var legacy = FloorGenerator.Generate(config, seed, null, flags);
                var modern = FloorGenerator.Generate(config, seed, null, flags, true);
                var twin = FloorGenerator.Generate(config, seed, null, flags, true);
                Assert.That(Signature(twin), Is.EqualTo(Signature(modern)), $"seed {seed}");
                Assert.That(modern.Rooms.Select(room => room.Cell).Distinct().Count(), Is.EqualTo(modern.Rooms.Count));
                Assert.That(legacy.Routes, Is.SameAs(FloorRoutePlan.Empty));
                Assert.That(Signature(FloorGenerator.Generate(config, seed, null, flags, false)), Is.EqualTo(Signature(legacy)));

                foreach (var room in modern.Rooms)
                {
                    Assert.That(room.Template.Supports(room.Kind, room.Exits), Is.True, $"{seed}: {room.Id}");
                    for (int i = 0; i < 4; i++)
                    {
                        var side = FloorGrid.Direction(i);
                        if ((room.Exits & side) == 0)
                            continue;
                        Assert.That(modern.TryGetNeighbor(room, side, out var neighbor), Is.True);
                        Assert.That(neighbor.Exits & FloorGrid.Opposite(side), Is.Not.EqualTo(RoomExits.None));
                    }
                    if (room.Id >= legacy.Rooms.Count)
                        continue;
                    var old = legacy.Rooms[room.Id];
                    Assert.That(room.Kind, Is.EqualTo(old.Kind));
                    Assert.That(room.Cell, Is.EqualTo(old.Cell));
                    Assert.That(room.ContentSeed, Is.EqualTo(old.ContentSeed));
                    Assert.That(room.Exits & old.Exits, Is.EqualTo(old.Exits));
                }

                var route = modern.Routes;
                int boss = modern.Rooms.Single(room => room.Kind == RoomKind.Boss).Id;
                bool Original(int id) => id < legacy.Rooms.Count && modern.Rooms[id].Kind != RoomKind.Secret;
                Assert.That(Distance(modern, 0, boss, Original, route.SecretShortcut), Is.GreaterThanOrEqualTo(config.MinimumBossDistance));
                if (route.AlternateLink is FloorRouteLink alternative)
                {
                    alternatives++;
                    Assert.That(alternative.FirstRoomId, Is.LessThan(legacy.Rooms.Count));
                    Assert.That(alternative.SecondRoomId, Is.GreaterThanOrEqualTo(legacy.Rooms.Count));
                    Assert.That(route.DangerRoomId, Is.GreaterThanOrEqualTo(legacy.Rooms.Count));
                    Assert.That(modern.Rooms[route.DangerRoomId].Kind, Is.EqualTo(RoomKind.Combat));
                    int rejoin = Neighbors(modern, route.DangerRoomId).Single(Original);
                    Assert.That(Neighbors(legacy, alternative.FirstRoomId), Does.Contain(rejoin));
                    Assert.That(Distance(modern, alternative.SecondRoomId, rejoin,
                        id => !Original(id) || id == rejoin, route.SecretShortcut), Is.GreaterThanOrEqualTo(2));
                }
                if (route.SecretShortcut is FloorRouteLink shortcut)
                {
                    shortcuts++;
                    Assert.That(Distance(modern, shortcut.FirstRoomId, shortcut.SecondRoomId, Original, shortcut),
                        Is.GreaterThanOrEqualTo(3));
                    Assert.That(Distance(modern, shortcut.FirstRoomId, shortcut.SecondRoomId, Original, blocked: null), Is.EqualTo(1));
                }
                CheckLeaf(route.GatedRoomId, RoomKind.Abandoned, ref coins);
                CheckLeaf(route.ConditionalRoomId, RoomKind.Challenge, ref conditional);
                CheckLeaf(route.RareEventRoomId, RoomKind.Event, ref events);
                if (route.PostBossRoomId >= 0)
                {
                    Assert.That(route.DangerRoomId, Is.GreaterThanOrEqualTo(legacy.Rooms.Count));
                    Assert.That(Neighbors(modern, route.PostBossRoomId), Is.EqualTo(new[] { boss }));
                }
                CheckLeaf(route.PostBossRoomId, RoomKind.Abandoned, ref afterBoss);

                void CheckLeaf(int id, RoomKind expected, ref int observed)
                {
                    if (id < 0)
                        return;
                    observed++;
                    Assert.That(id, Is.GreaterThanOrEqualTo(legacy.Rooms.Count));
                    Assert.That(modern.Rooms[id].Kind, Is.EqualTo(expected));
                    Assert.That(Neighbors(modern, id).Count(), Is.EqualTo(1));
                }
            }

            Assert.That(alternatives, Is.GreaterThan(210));
            Assert.That(shortcuts, Is.InRange(15, 85));
            Assert.That(coins, Is.GreaterThan(210));
            Assert.That(conditional, Is.GreaterThan(175));
            Assert.That(events, Is.InRange(8, 75));
            Assert.That(afterBoss, Is.InRange(35, 115));
        }

        private static IEnumerable<int> Neighbors(FloorLayout layout, int id)
        {
            for (int side = 0; side < 4; side++)
                if (layout.TryGetNeighbor(layout.Rooms[id], FloorGrid.Direction(side), out var neighbor))
                    yield return neighbor.Id;
        }

        private static int Distance(FloorLayout layout, int start, int end, Predicate<int> allowed, FloorRouteLink? blocked)
        {
            var dist = Enumerable.Repeat(-1, layout.Rooms.Count).ToArray();
            dist[start] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            while (queue.TryDequeue(out int room))
            {
                if (room == end)
                    return dist[room];
                foreach (int next in Neighbors(layout, room))
                {
                    if (dist[next] >= 0 || !allowed(next) || blocked?.Includes(room, next) == true)
                        continue;
                    dist[next] = dist[room] + 1;
                    queue.Enqueue(next);
                }
            }
            return -1;
        }

        private static string Signature(FloorLayout layout)
        {
            var plan = layout.Routes;
            return string.Join(";", layout.Rooms.Select(room =>
                $"{room.Id},{room.Cell},{room.Kind},{room.Exits},{room.Depth},{room.ContentSeed},{room.Template.Identifier}")) +
                $"|{plan.AlternateLink?.FirstRoomId}-{plan.AlternateLink?.SecondRoomId}" +
                $"|{plan.SecretShortcut?.FirstRoomId}-{plan.SecretShortcut?.SecondRoomId}" +
                $"|{plan.DangerRoomId}-{plan.GatedRoomId}-{plan.ConditionalRoomId}-{plan.RareEventRoomId}-{plan.PostBossRoomId}";
        }
    }
}
