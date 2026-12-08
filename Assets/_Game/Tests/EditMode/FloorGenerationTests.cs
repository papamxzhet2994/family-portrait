using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class FloorGenerationTests
    {
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private static FloorConfiguration Config => AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);

        [Test]
        public void TwoThousandSeedsHaveReachableRequiredRoomsAndCompatibleTemplates()
        {
            FloorConfiguration config = Config;
            Assert.That(config, Is.Not.Null);
            var timer = Stopwatch.StartNew();
            var plans = new HashSet<string>();
            var encounteredKinds = new HashSet<RoomKind>();
            var templateIds = new HashSet<string>();
            int fallbacks = 0;
            for (int seed = -1024; seed < 1024; seed++)
            {
                FloorLayout floor = FloorGenerator.Generate(config, seed);
                Verify(floor, config);
                plans.Add(string.Join("|", floor.Rooms.OrderBy(r => r.Cell.x).ThenBy(r => r.Cell.y)
                    .Select(r => $"{r.Cell.x},{r.Cell.y}:{(int)r.Exits}")));
                foreach (FloorRoom room in floor.Rooms)
                {
                    encounteredKinds.Add(room.Kind);
                    templateIds.Add(room.Template.Identifier);
                }
                if (floor.UsedFallback)
                    fallbacks++;
            }

            Assert.That(plans.Count, Is.GreaterThan(1940), "Check geometry diversity independently of rewards.");
            Assert.That(encounteredKinds.Count, Is.EqualTo(12));
            Assert.That(templateIds.Count, Is.EqualTo(config.Templates.Count));
            TestContext.WriteLine($"2048 seeds in {timer.Elapsed.TotalMilliseconds:F0} ms, " +
                $"{plans.Count} distinct layouts, {templateIds.Count} templates, {fallbacks} reserve layouts.");
        }

        [Test]
        public void StartingModifiersOnlyBiasOptionalRoomsWithoutBlockingRequiredRoutes()
        {
            const int sample = 256;
            int baseMemory = 0, goodMemory = 0, baseSpecial = 0, birthdaySpecial = 0;
            for (int seed = -sample / 2; seed < sample / 2; seed++)
            {
                var baseline = FloorGenerator.Generate(Config, seed);
                var nonLayout = FloorGenerator.Generate(Config, seed, null,
                    FloorModifier.EmptyPockets | FloorModifier.Insomnia);
                var good = FloorGenerator.Generate(Config, seed, null, FloorModifier.GoodMemories);
                var birthday = FloorGenerator.Generate(Config, seed, null, FloorModifier.StrangeBirthday);
                Assert.That(Signature(nonLayout), Is.EqualTo(Signature(baseline)), $"seed={seed}");
                Assert.That(Signature(birthday), Is.EqualTo(Signature(FloorGenerator.Generate(Config, seed,
                    null, FloorModifier.StrangeBirthday))), $"replay seed={seed}");
                Verify(good, Config);
                Verify(birthday, Config);
                baseMemory += baseline.Rooms.Count(IsMemory);
                goodMemory += good.Rooms.Count(IsMemory);
                baseSpecial += baseline.Rooms.Count(IsUnusual);
                birthdaySpecial += birthday.Rooms.Count(IsUnusual);
            }
            Assert.That(goodMemory, Is.GreaterThan(baseMemory));
            Assert.That(birthdaySpecial, Is.GreaterThan(baseSpecial));

            static bool IsMemory(FloorRoom room) => room.Kind is RoomKind.Event or RoomKind.Sonya;
            static bool IsUnusual(FloorRoom room) => room.Kind is RoomKind.Event or RoomKind.Secret or
                RoomKind.Abandoned or RoomKind.Challenge or RoomKind.Choice;
        }

        [Test]
        public void CombatFormatsRepeatBySeedAndPreserveSpecialRoomsAndLegacyRuns()
        {
            var seen = new HashSet<RoomFormat>();
            for (int seed = -128; seed < 128; seed++)
            {
                var layout = FloorGenerator.Generate(Config, seed, null, FloorModifierRules.ForSeed(seed));
                var shapes = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Assert.That(shapes, Is.EqualTo(RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion)));
                Assert.That(RoomFormatPlan.Select(layout, 0), Is.All.EqualTo(RoomFormat.Standard));
                int eligible = layout.Rooms.Count(room => room.Kind == RoomKind.Combat && room.Depth > 1);
                int corridors = 0, great = 0;
                foreach (var room in layout.Rooms)
                {
                    RoomFormat shape = shapes[room.Id];
                    seen.Add(shape);
                    if (room.Kind != RoomKind.Combat || room.Depth <= 1)
                        Assert.That(shape, Is.EqualTo(RoomFormat.Standard));
                    if (shape == RoomFormat.Great) great++;
                    if (shape is RoomFormat.CorridorEastWest or RoomFormat.CorridorNorthSouth) corridors++;
                    var size = RoomFormatPlan.Size(shape, room.Template.RoomSize);
                    Assert.That(size.x, Is.LessThan(22f));
                    Assert.That(size.y, Is.LessThan(17.8f));
                }
                if (!layout.UsedFallback && eligible >= 2)
                {
                    Assert.That(corridors, Is.EqualTo(1));
                    Assert.That(great, Is.EqualTo(1));
                }
            }
            Assert.That(seen, Is.EquivalentTo(new[] { RoomFormat.Standard, RoomFormat.Great,
                RoomFormat.CorridorEastWest, RoomFormat.CorridorNorthSouth }));
        }

        [Test]
        public void RehearsalOnlyReplacesOptionalLeavesAndPreservesOrdinarySeedDraws()
        {
            var withoutChallenge = Object.Instantiate(Config);
            try
            {
                var settings = new SerializedObject(withoutChallenge);
                settings.FindProperty("challengeChance").intValue = 0;
                settings.ApplyModifiedPropertiesWithoutUndo();
                int seen = 0;
                for (int seed = -128; seed < 128; seed++)
                {
                    var enabled = FloorGenerator.Generate(Config, seed);
                    var disabled = FloorGenerator.Generate(withoutChallenge, seed);
                    Assert.That(enabled.Rooms.Count, Is.EqualTo(disabled.Rooms.Count));
                    int variants = 0;
                    for (int i = 0; i < enabled.Rooms.Count; i++)
                    {
                        var room = enabled.Rooms[i];
                        var original = disabled.Rooms[i];
                        Assert.That(room.Cell, Is.EqualTo(original.Cell));
                        Assert.That(room.Exits, Is.EqualTo(original.Exits));
                        Assert.That(room.ContentSeed, Is.EqualTo(original.ContentSeed));
                        if (room.Kind == RoomKind.Challenge)
                        {
                            variants++;
                            Assert.That(original.Kind, Is.EqualTo(RoomKind.Event).Or.EqualTo(RoomKind.Choice));
                            Assert.That(room.Depth, Is.GreaterThanOrEqualTo(2));
                            Assert.That(room.Template.EnemySpawns.Length, Is.GreaterThanOrEqualTo(3));
                        }
                        else
                            Assert.That(room.Template, Is.SameAs(original.Template));
                    }
                    Assert.That(variants, Is.LessThanOrEqualTo(1));
                    seen += variants;
                }
                Assert.That(seen, Is.InRange(10, 160));
            }
            finally
            {
                Object.DestroyImmediate(withoutChallenge);
            }
        }

        [Test]
        public void BargainReplacesOnlyAnOptionalShopLeafWithoutShiftingOtherRooms()
        {
            var withoutBargain = Object.Instantiate(Config);
            try
            {
                var settings = new SerializedObject(withoutBargain);
                settings.FindProperty("curseChance").intValue = 0;
                settings.ApplyModifiedPropertiesWithoutUndo();
                int seen = 0;
                for (int seed = -128; seed < 128; seed++)
                {
                    var enabled = FloorGenerator.Generate(Config, seed);
                    var disabled = FloorGenerator.Generate(withoutBargain, seed);
                    Assert.That(enabled.Rooms.Count, Is.EqualTo(disabled.Rooms.Count));
                    var bargains = enabled.Rooms.Where(room => room.Kind == RoomKind.Curse).ToArray();
                    Assert.That(bargains.Length, Is.LessThanOrEqualTo(1));
                    seen += bargains.Length;
                    foreach (var room in enabled.Rooms)
                    {
                        var former = disabled.Rooms[room.Id];
                        Assert.That(room.Cell, Is.EqualTo(former.Cell));
                        Assert.That(room.Exits, Is.EqualTo(former.Exits));
                        Assert.That(room.ContentSeed, Is.EqualTo(former.ContentSeed));
                        if (room.Kind == RoomKind.Curse)
                        {
                            Assert.That(former.Kind, Is.EqualTo(RoomKind.Shop));
                            Assert.That(room.Depth, Is.GreaterThanOrEqualTo(2));
                        }
                        else
                            Assert.That(room.Template, Is.SameAs(former.Template));
                    }
                }
                Assert.That(seen, Is.InRange(10, 160));
            }
            finally
            {
                Object.DestroyImmediate(withoutBargain);
            }
        }

        [TestCase(0)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void SeedIsIndependentOfUnityRandom(int seed)
        {
            var randomState = Random.state;
            try
            {
                var first = FloorGenerator.Generate(Config, seed);
                Random.InitState(7621);
                for (int i = 0; i < 80; i++)
                    _ = Random.value;
                var stateBefore = Random.state;
                var second = FloorGenerator.Generate(Config, seed);
                Assert.That(Random.state, Is.EqualTo(stateBefore));
                Assert.That(Signature(second), Is.EqualTo(Signature(first)));
            }
            finally
            {
                Random.state = randomState;
            }
        }

        [Test]
        public void ReservePlanWorksWithoutRandomAttempts()
        {
            var config = Object.Instantiate(Config);
            try
            {
                var data = new SerializedObject(config);
                data.FindProperty("generationAttempts").intValue = 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                FloorLayout floor = FloorGenerator.Generate(config, 4012);
                Assert.That(floor.UsedFallback, Is.True);
                Verify(floor, config);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void IncompleteCatalogReportsSeedAfterBoundedRetry()
        {
            var config = Object.Instantiate(Config);
            try
            {
                var data = new SerializedObject(config);
                var templates = data.FindProperty("templates");
                for (int i = templates.arraySize - 1; i >= 0; i--)
                    if (templates.GetArrayElementAtIndex(i).objectReferenceValue is RoomTemplate template &&
                        template.RoomKinds == RoomKind.Boss)
                    {
                        templates.GetArrayElementAtIndex(i).objectReferenceValue = null;
                        templates.DeleteArrayElementAtIndex(i);
                    }
                data.ApplyModifiedPropertiesWithoutUndo();
                var error = Assert.Throws<FloorGenerationException>(() => FloorGenerator.Generate(config, 733));
                Assert.That(error.Seed, Is.EqualTo(733));
                Assert.That(error.Message, Does.Contain("reserve layout"));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        private static IEnumerable<string> Signature(FloorLayout floor) =>
            floor.Rooms.Select(r => $"{r.Id}:{r.Cell}:{r.Exits}:{r.Kind}:{r.Template.Identifier}:{r.ContentSeed}");

        private static void Verify(FloorLayout floor, FloorConfiguration config)
        {
            string label = $"seed={floor.Seed}";
            var rooms = floor.Rooms;
            Assert.That(rooms.Count, Is.InRange(config.MinRooms, config.MaxRooms), label);
            Assert.That(rooms.Select(r => r.Cell).Distinct().Count(), Is.EqualTo(rooms.Count), label);
            Assert.That(rooms.Select(r => r.Id).Distinct().Count(), Is.EqualTo(rooms.Count), label);
            var start = rooms.Single(r => r.Kind == RoomKind.Start);
            var boss = rooms.Single(r => r.Kind == RoomKind.Boss);
            Assert.That(rooms.Count(r => r.Kind == RoomKind.Treasure), Is.EqualTo(1), label);
            Assert.That(rooms.Count(r => r.Kind == RoomKind.Combat), Is.GreaterThanOrEqualTo(3), label);
            Assert.That(start.Cell, Is.EqualTo(Vector2Int.zero), label);
            Assert.That(start.Exits, Is.EqualTo(RoomExits.West), label);

            bool branching = false;
            var frontier = new Queue<FloorRoom>();
            var depths = new Dictionary<int, int> { [start.Id] = 0 };
            frontier.Enqueue(start);
            while (frontier.Count > 0)
            {
                FloorRoom room = frontier.Dequeue();
                Assert.That(room.Template.Supports(room.Kind, room.Exits), Is.True, label);
                Assert.That(room.Depth, Is.EqualTo(depths[room.Id]), label);
                int exits = 0;
                for (int sideIndex = 0; sideIndex < 4; sideIndex++)
                {
                    RoomExits side = FloorGrid.Direction(sideIndex);
                    if ((room.Exits & side) == 0)
                        continue;
                    exits++;
                    Assert.That(floor.TryGetNeighbor(room, side, out var neighbor), Is.True, label);
                    Assert.That(neighbor.Cell, Is.EqualTo(room.Cell + FloorGrid.Offset(side)), label);
                    Assert.That(floor.TryGetNeighbor(neighbor, FloorGrid.Opposite(side), out var reverse), Is.True, label);
                    Assert.That(reverse, Is.SameAs(room), label);
                    if (depths.TryAdd(neighbor.Id, room.Depth + 1))
                        frontier.Enqueue(neighbor);
                }
                if (room.Kind is RoomKind.Boss or RoomKind.Secret or RoomKind.Challenge or RoomKind.Curse or RoomKind.Choice or RoomKind.Sonya or RoomKind.Abandoned)
                    Assert.That(exits, Is.EqualTo(1), label);
                branching |= exits >= 3;
            }
            Assert.That(branching, Is.True, label);
            Assert.That(depths.Count, Is.EqualTo(rooms.Count), label);
            Assert.That(depths[boss.Id], Is.GreaterThanOrEqualTo(config.MinimumBossDistance), label);
        }
    }
}
