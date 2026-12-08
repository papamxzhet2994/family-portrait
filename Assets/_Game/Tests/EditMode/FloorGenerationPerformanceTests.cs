using System;
using System.Diagnostics;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;

namespace FamilyPortrait.Tests
{
    public sealed class FloorGenerationPerformanceTests
    {
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private const ChildhoodBossUnlocks AllBosses = ChildhoodBossUnlocks.NoSignal | ChildhoodBossUnlocks.MrCuddles;
        private static bool AllowAllBosses(RoomTemplate template) => AllBosses.Allows(template);
        private static int Seed(int index) => unchecked((int)((uint)(index + 1) * 0x9E3779B9u));
        private static ulong Add(ulong hash, int value) => unchecked((hash ^ (uint)value) * 1099511628211ul);

        [Test]
        public void ModernRoutesMatchTheShippedLayoutAcrossSignedSeeds()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            ulong hash = 14695981039346656037ul;
            for (int i = 0; i < 8192; i++)
                hash = Record(hash, FloorGenerator.Generate(config, Seed(i), AllowAllBosses, FloorModifier.None, true));

            // Compatibility fixture: generator v1 + route plan v1 + current authored CHILDHOOD I catalog.
            Assert.That(hash, Is.EqualTo(0x8FA5832F6FA49485ul));
        }

        [Test, Explicit("Бенчмарк без порога: сравнивать две ревизии в одном Unity Editor.")]
        public void MeasureLayoutTimeAndManagedAllocations()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            for (int i = 0; i < 512; i++)
                FloorGenerator.Generate(config, Seed(i), AllowAllBosses, FloorModifier.None, true);

            const int count = 16384;
            var times = new double[7];
            var bytes = new long[7];
            int rooms = 0;
            for (int trial = 0; trial < times.Length; trial++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
                long ticks = Stopwatch.GetTimestamp();
                for (int i = 0; i < count; i++)
                    rooms += FloorGenerator.Generate(config, Seed(i), AllowAllBosses, FloorModifier.None, true).Rooms.Count;
                times[trial] = (Stopwatch.GetTimestamp() - ticks) * (1000.0 / Stopwatch.Frequency);
                bytes[trial] = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            }
            Array.Sort(times);
            Array.Sort(bytes);
            Assert.That(rooms, Is.GreaterThan(0));
            TestContext.WriteLine($"{count} floors/batch, median: {times[3]:F2} ms, {bytes[3]} B, " +
                $"{times[3] * 1000 / count:F2} µs/floor, {bytes[3] / count} B/floor.");
        }

        private static ulong Record(ulong hash, FloorLayout layout)
        {
            hash = Add(Add(Add(hash, layout.Seed), layout.UsedFallback ? 1 : 0), layout.Rooms.Count);
            var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
            foreach (var room in layout.Rooms)
            {
                hash = Add(Add(Add(hash, room.Id), room.Cell.x), room.Cell.y);
                hash = Add(Add(Add(Add(Add(hash, (int)room.Kind), (int)room.Exits), room.Depth), room.ContentSeed),
                    (int)formats[room.Id]);
                foreach (char character in room.Template.Identifier)
                    hash = Add(hash, character);
                for (int i = 0; i < 4; i++)
                    hash = Add(hash, layout.TryGetNeighbor(room, FloorGrid.Direction(i), out var next) ? next.Id : -1);
            }
            var plan = layout.Routes;
            hash = AddLink(AddLink(hash, plan.AlternateLink), plan.SecretShortcut);
            return Add(Add(Add(Add(Add(hash, plan.DangerRoomId), plan.GatedRoomId), plan.ConditionalRoomId),
                plan.RareEventRoomId), plan.PostBossRoomId);
        }

        private static ulong AddLink(ulong hash, FloorRouteLink? link) => link is FloorRouteLink edge
            ? Add(Add(Add(hash, edge.FirstRoomId), edge.SecondRoomId), (int)edge.FirstSide) : Add(hash, -1);
    }
}
