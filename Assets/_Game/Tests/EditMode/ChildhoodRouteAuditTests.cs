using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodRouteAuditTests
    {
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";

        [TestCase(ChildhoodBossUnlocks.None)]
        [TestCase(ChildhoodBossUnlocks.NoSignal)]
        [TestCase(ChildhoodBossUnlocks.MrCuddles)]
        [TestCase(ChildhoodBossUnlocks.NoSignal | ChildhoodBossUnlocks.MrCuddles)]
        public void NormalRouteIsReachableOnSignedSeedSample(ChildhoodBossUnlocks unlocks)
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            var bossCounts = new SortedDictionary<string, int>();
            int reserve = 0, secrets = 0;
            for (int i = 0; i < 1024; i++)
            {
                // Spread across the signed seed space, including dedicated boundary cases.
                int seed = i == 0 ? int.MinValue : i == 1 ? int.MaxValue : i == 2 ? 0 :
                    unchecked(i * (int)0x9E3779B9);
                var layout = FloorGenerator.Generate(config, seed, t => unlocks.Allows(t));
                var boss = layout.Rooms.Single(r => r.Kind == RoomKind.Boss);
                if (!unlocks.Allows(boss.Template))
                    Assert.Fail($"Seed {seed}, unlocks {unlocks}: locked boss {boss.Template.Identifier}.");
                bossCounts.TryGetValue(boss.Template.Identifier, out int seen);
                bossCounts[boss.Template.Identifier] = seen + 1;
                if (layout.UsedFallback)
                    reserve++;

                var start = layout.Rooms.Single(r => r.Kind == RoomKind.Start);
                var visited = new HashSet<int> { start.Id };
                var queue = new Queue<FloorRoom>();
                queue.Enqueue(start);
                while (queue.TryDequeue(out var room))
                    for (int sideIndex = 0; sideIndex < 4; sideIndex++)
                    {
                        var side = FloorGrid.Direction(sideIndex);
                        if ((room.Exits & side) == 0)
                            continue;
                        if (!layout.TryGetNeighbor(room, side, out var neighbor) ||
                            !layout.TryGetNeighbor(neighbor, FloorGrid.Opposite(side), out var reverse) || reverse != room)
                            Assert.Fail($"Seed {seed}, unlocks {unlocks}: unpaired door {room.Id}/{side}.");
                        if (neighbor.Kind != RoomKind.Secret && visited.Add(neighbor.Id))
                            queue.Enqueue(neighbor);
                    }

                foreach (var room in layout.Rooms)
                {
                    if (room.Kind != RoomKind.Secret)
                    {
                        if (!visited.Contains(room.Id))
                            Assert.Fail($"Seed {seed}, unlocks {unlocks}: {room.Kind} is behind a closed secret.");
                        continue;
                    }
                    secrets++;
                    var neighbors = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                        .Where(side => layout.TryGetNeighbor(room, side, out _)).ToArray();
                    if (neighbors.Length != 1 || !layout.TryGetNeighbor(room, neighbors[0], out var host) ||
                        !visited.Contains(host.Id) || host.Kind is RoomKind.Start or RoomKind.Boss or RoomKind.Challenge)
                        Assert.Fail($"Seed {seed}, unlocks {unlocks}: secret without a reachable room hosting its panel.");
                }
            }

            Assert.That(bossCounts.Keys, Does.Contain("dinner-arena"));
            Assert.That(bossCounts.ContainsKey("no-signal-arena"),
                Is.EqualTo(unlocks.HasFlag(ChildhoodBossUnlocks.NoSignal)));
            Assert.That(bossCounts.ContainsKey("mr-cuddles-arena"),
                Is.EqualTo(unlocks.HasFlag(ChildhoodBossUnlocks.MrCuddles)));
            Assert.That(secrets, Is.GreaterThan(0));
            TestContext.WriteLine($"{unlocks}: 1024 layouts, {reserve} reserve, {secrets} secrets; " +
                string.Join(", ", bossCounts.Select(b => $"{b.Key}={b.Value}")));
        }

        [Test]
        public void AuthoredTemplateDoorsHaveTheirRuntimeComponentsAndArrivalPoints()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            int checkedDoors = 0;
            foreach (var template in config.Templates.Where(t => t.RoomKinds != RoomKind.Start))
            {
                Assert.That(template.Environment, Is.Not.Null, template.Identifier);
                var sockets = template.Environment.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(c => c != null && c.GetType().FullName == "FamilyPortrait.Environment.RoomOpening").ToArray();
                for (int i = 0; i < 4; i++)
                {
                    var side = FloorGrid.Direction(i);
                    if ((template.SupportedExits & side) == 0)
                        continue;
                    string label = $"{template.Identifier}/{side}";
                    var matching = sockets.Where(c => c.name == side.ToString()).ToArray();
                    Assert.That(matching, Has.Length.EqualTo(1), label);
                    var serialized = new SerializedObject(matching[0]);
                    Assert.That(serialized.FindProperty("doorway")?.objectReferenceValue, Is.Not.Null, label);
                    Assert.That(serialized.FindProperty("wall")?.objectReferenceValue, Is.Not.Null, label);
                    Assert.That(serialized.FindProperty("door")?.objectReferenceValue, Is.Not.Null, label);

                    Assert.That(template.EntryPoints.Length, Is.EqualTo(4), label);
                    Vector3 entry = template.EntryPoints[i];
                    Vector2Int direction = FloorGrid.Offset(side);
                    Assert.That(entry.x * direction.x + entry.z * direction.y, Is.GreaterThan(0f), label);
                    Assert.That(Mathf.Abs(entry.x), Is.LessThan(template.RoomSize.x * .5f), label);
                    Assert.That(Mathf.Abs(entry.z), Is.LessThan(template.RoomSize.y * .5f), label);
                    checkedDoors++;
                }
            }

            Assert.That(checkedDoors, Is.GreaterThan(0));
            TestContext.WriteLine($"Checked {checkedDoors} prefab door/arrival pairs (authored bedroom tested in Play Mode).");
        }
    }
}
