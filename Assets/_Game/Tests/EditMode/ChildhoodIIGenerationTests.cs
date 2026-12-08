using System;
using System.Linq;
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

        private static string Identity(FloorLayout plan) => string.Join("|", plan.Rooms.Select(room =>
            $"{room.Id},{room.Cell.x},{room.Cell.y},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}"));
    }
}
