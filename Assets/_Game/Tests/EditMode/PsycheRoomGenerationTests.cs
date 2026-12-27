using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class PsycheRoomGenerationTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void OptionalLeavesReactToTheHostFightWithoutRerollingTheFloor(bool second)
        {
            var config = second ? Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor") :
                AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int sites = 0, comfort = 0, breakdown = 0, sample = -1;
            const int count = 1024;
            for (int seed = 0; seed < count; ++seed)
            {
                var layout = FloorGenerator.Generate(config, seed, null, FloorModifier.None, true)
                    .WithChildhoodIISpecialRooms(second ? ChildhoodIISpecialRoomPlan.CurrentVersion : 0);
                var plan = PsycheRoomPlan.Find(layout);
                if (plan == null)
                    continue;
                sites++;
                var site = plan.Site;
                Assert.That(PsycheRoomPlan.Find(layout).Site, Is.SameAs(site));
                Assert.That(layout.SpecialRooms.KindFor(site.Id), Is.EqualTo(ChildhoodIISpecialRoomKind.None));
                Assert.That(site.Id, Is.Not.EqualTo(layout.Routes.GatedRoomId));
                Assert.That(site.Id, Is.Not.EqualTo(layout.Routes.PostBossRoomId));
                Assert.That(layout.TryGetNeighbor(site, site.Exits, out var host), Is.True);
                Assert.That(host, Is.SameAs(plan.Host));
                Assert.That(host.Kind, Is.EqualTo(RoomKind.Combat));
                if (plan.Resolve(false) != ChildhoodIISpecialRoomKind.None)
                {
                    Assert.That(plan.Resolve(false), Is.EqualTo(ChildhoodIISpecialRoomKind.Consolation));
                    comfort++;
                }
                if (plan.Resolve(true) != ChildhoodIISpecialRoomKind.None)
                {
                    Assert.That(plan.Resolve(true), Is.EqualTo(ChildhoodIISpecialRoomKind.Breakdown));
                    if (sample < 0) sample = seed;
                    breakdown++;
                }
            }
            Debug.Log($"Psyche II={second} sites={sites}/{count} clean={comfort} hurt={breakdown} sample={sample}");
            Assert.That(comfort, Is.InRange(65, 260));
            Assert.That(breakdown, Is.InRange(50, 220));
        }
    }
}
