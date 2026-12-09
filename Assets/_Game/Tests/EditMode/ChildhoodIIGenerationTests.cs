using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIGenerationTests
    {
        [Test]
        public void SeparateResourceHasAnAuthoredStartAndStableConnectedLayouts()
        {
            var floor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(floor, Is.Not.Null);
            Assert.That(floor.RareRewardChance, Is.GreaterThan(0));
            Assert.That(floor.Templates.Any(room => room.Identifier == "ch2-landing"), Is.True);
            Assert.That(floor.Templates.Count(room => room.Identifier.StartsWith("ch2-", StringComparison.Ordinal)
                && (room.RoomKinds & RoomKind.Combat) != 0), Is.GreaterThanOrEqualTo(4));
            var first = UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>(
                "Assets/_Game/Settings/Childhood I Floor.asset");
            Assert.That(first.RareRewardChance, Is.Zero);
            Func<RoomTemplate, bool> baseBoss = item => item.Identifier is not ("no-signal-arena" or "mr-cuddles-arena");
            var layouts = new System.Collections.Generic.HashSet<string>();
            for (int seed = -64; seed < 64; seed++)
            {
                int nextSeed = unchecked((int)FloorRoutePlan.RollForRoom(seed, 0, 0xC8192A6Du));
                var next = FloorGenerator.Generate(floor, nextSeed, template => baseBoss(template), FloorModifier.None, true);
                var repeat = FloorGenerator.Generate(floor, nextSeed, template => baseBoss(template), FloorModifier.None, true);
                string shape = Identity(next);
                Assert.That(shape, Is.EqualTo(Identity(repeat)));
                Assert.That(next.Rooms[0].Template.Identifier, Is.EqualTo("ch2-landing"));
                Assert.That(next.Rooms[0].Exits, Is.EqualTo(RoomExits.West));
                Assert.That(next.Rooms[0].Template.Environment.GetComponentsInChildren<Transform>(true)
                    .Any(part => part.name == "Cold apartment shell"), Is.True);
                Assert.That(next.Rooms.Count(room => room.Kind == RoomKind.Boss), Is.EqualTo(1));
                Assert.That(next.Rooms.All(room => room.Template.Environment != null), Is.True);
                layouts.Add(shape);
            }
            Assert.That(layouts.Count, Is.GreaterThan(100));
        }

        [Test]
        public void CurrentCampaignHasItsOwnRoomsAndDoesNotRepeatThePreviousBoss()
        {
            var second = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var first = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            var stageTwoPath = "Assets/_Game/Floors/ChildhoodII/Rooms/";
            Assert.That(second.Templates.All(t => t.Identifier.StartsWith("ch2-", StringComparison.Ordinal)), Is.True);
            foreach (var template in second.Templates)
            {
                string environment = AssetDatabase.GetAssetPath(template.Environment);
                Assert.That(environment, Does.StartWith(stageTwoPath), template.Identifier);
                Assert.That(first.Templates.Any(t => t.Environment == template.Environment), Is.False, template.Identifier);
                Assert.That(AssetDatabase.GetDependencies(environment).Where(p =>
                    p.StartsWith("Assets/_Game/Floors/ChildhoodI/Rooms/", StringComparison.Ordinal)), Is.Empty);
            }
            var bosses = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["ch2-static-archive"] = "no-signal-arena",
                ["ch2-nursery-stage"] = "mr-cuddles-arena",
            };
            var campaign = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true);
            var allow = (Func<RoomTemplate, string, bool>)Delegate.CreateDelegate(
                typeof(Func<RoomTemplate, string, bool>), campaign.GetMethod("AllowsSecondBoss"));
            var roomsSeen = new HashSet<RoomKind>();
            var bossesSeen = new HashSet<string>();
            foreach (string previous in bosses.Values.Append("dinner-arena"))
            for (int seed = -128; seed < 128; seed++)
            {
                var layout = FloorGenerator.Generate(second, seed, t => allow(t, previous), FloorModifier.None, true);
                var boss = layout.Rooms.Single(r => r.Kind == RoomKind.Boss);
                Assert.That(layout.UsedFallback, Is.False, $"Seed {seed}, boss {previous}");
                Assert.That(bosses[boss.Template.Identifier], Is.Not.EqualTo(previous));
                Assert.That(layout.Rooms.All(r => r.Template.Identifier.StartsWith("ch2-", StringComparison.Ordinal)), Is.True);
                bossesSeen.Add(boss.Template.Identifier);
                foreach(var room in layout.Rooms) roomsSeen.Add(room.Kind);
            }
            Assert.That(bossesSeen, Is.EquivalentTo(bosses.Keys));
            CollectionAssert.IsSubsetOf(new[] { RoomKind.Shop, RoomKind.Secret, RoomKind.Event,
                RoomKind.Challenge, RoomKind.Curse, RoomKind.Sonya, RoomKind.Abandoned }, roomsSeen);
        }

        [TestCase("dinner-arena")]
        [TestCase("no-signal-arena")]
        [TestCase("mr-cuddles-arena")]
        public void OldSecondFloorCheckpointsKeepTheOriginalCatalog(string savedBoss)
        {
            var campaign = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true);
            var getPath = campaign.GetMethod("SecondConfigurationForSavedBoss", BindingFlags.Public | BindingFlags.Static);
            var legacy = Resources.Load<FloorConfiguration>((string)getPath.Invoke(null, new object[] { savedBoss }));
            Assert.That(legacy.Templates.Any(t => t.Identifier == "exchange"), Is.True);
            var oldLayout = FloorGenerator.Generate(legacy, 2736, t => t.Identifier == savedBoss, FloorModifier.None, true);
            Assert.That(oldLayout.Rooms.Single(room => room.Kind == RoomKind.Boss).Template.Identifier, Is.EqualTo(savedBoss));
        }

        private static string Identity(FloorLayout plan) => string.Join("|", plan.Rooms.Select(room =>
            $"{room.Id},{room.Cell.x},{room.Cell.y},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}"));
    }
}
