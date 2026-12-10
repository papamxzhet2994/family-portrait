using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class TwoFloorEncounterBalanceTests
    {
        private const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void EntryCombatStaysAOneActorFightAndHardAddsLaterPressure()
        {
            var configuration = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var normal = Resources.Load("Difficulties/Normal");
            var hard = Resources.Load("Difficulties/Hard");
            Assert.That(configuration, Is.Not.Null);
            Assert.That(normal, Is.Not.Null);
            Assert.That(hard, Is.Not.Null);
            var planner = Type.GetType("FamilyPortrait.Floors.EnemyEncounter, Assembly-CSharp", true);
            var current = planner.GetMethod("PlanSecondFloorWithEnvironment", Methods);
            var legacy = planner.GetMethod("PlanSecondFloorLegacyLayout", Methods);
            var counts = new int[2, 4]; // Mixed depth-2, elite, all scenarios, legacy scenarios.
            int entryRooms = 0;
            var costs = new Dictionary<string, int>
            {
                ["Whisper"] = 1, ["Watcher"] = 2, ["Puppet"] = 2, ["Twins"] = 2,
                ["Hollow"] = 3, ["Reflection"] = 3, ["BrokenDoll"] = 3, ["Grudge"] = 4
            };
            for (int seed = -128; seed < 128; seed++)
            {
                var layout = FloorGenerator.Generate(configuration, seed, t =>
                    t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited", FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Func<FloorRoom, Vector2> geometry = room => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                for (int mode = 0; mode < 2; mode++)
                {
                    object[] args = { layout, configuration.Encounters, FloorModifier.None, 0,
                        geometry, mode == 0 ? normal : hard, true };
                    var plans = (Array)current.Invoke(null, args);
                    var repeats = (Array)current.Invoke(null, args);
                    var old = (Array)legacy.Invoke(null, args);
                    int elites = 0;
                    foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                    {
                        var plan = plans.GetValue(room.Id);
                        var repeat = repeats.GetValue(room.Id);
                        var baseline = old.GetValue(room.Id);
                        var roster = Names(plan, "Roster");
                        var variants = Names(plan, "Variants");
                        var style = Field(plan, "Style").ToString();
                        Assert.That(roster, Is.EqualTo(Names(repeat, "Roster")));
                        Assert.That(variants, Is.EqualTo(Names(repeat, "Variants")));
                        Assert.That(style, Is.EqualTo(Field(repeat, "Style").ToString()));
                        Assert.That(roster.Sum(actor => costs[actor]) +
                            variants.Sum(variant => variant == "Elite" ? 2 : variant == "None" ? 0 : 1),
                            Is.LessThanOrEqualTo((int)Field(plan, "Budget")));
                        if (room.Depth <= 1)
                        {
                            entryRooms++;
                            Assert.That(roster, Has.Length.EqualTo(1));
                            Assert.That(roster, Is.EqualTo(Names(baseline, "Roster")));
                            Assert.That(variants, Is.EqualTo(new[] { "None" }));
                            Assert.That(style, Is.EqualTo("Group"));
                        }
                        if (room.Depth == 2 && roster.Length > 1)
                            counts[mode, 0]++;
                        if (style == "Elite") elites++;
                        if (style != "Group") counts[mode, 2]++;
                        if (Field(baseline, "Style").ToString() != "Group") counts[mode, 3]++;
                    }
                    Assert.That(elites, Is.LessThanOrEqualTo(mode == 0 ? 1 : 2));
                    counts[mode, 1] += elites;
                }
            }

            Assert.That(entryRooms, Is.Positive);
            Assert.That(counts[1, 0], Is.GreaterThan(counts[0, 0]));
            Assert.That(counts[0, 1], Is.Positive);
            Assert.That(counts[1, 2], Is.GreaterThan(counts[0, 2]));
            Assert.That(counts[0, 2], Is.LessThan(counts[0, 3]));
        }

        [Test]
        public void SecondFloorProfilesUseRolesInsteadOfUniformHealthInflation()
        {
            var enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
            var archetype = enemy.GetNestedType("Archetype");
            var profile = enemy.GetMethod("SecondFloorProfile", Methods);
            float Health(string kind) => (float)Field(profile.Invoke(null, new[] { Enum.Parse(archetype, kind) }), "health");
            float tutorial = (float)Field(enemy.GetField("Whisper", Methods).GetValue(null), "health");
            Assert.That(tutorial, Is.EqualTo(7f));
            var opening = new[] { Health("Puppet"), Health("Hollow"), Health("Reflection"), Health("BrokenDoll") };
            Assert.That(opening, Is.All.GreaterThan(tutorial));
            Assert.That(opening, Is.All.LessThanOrEqualTo(17.5f));
            Assert.That(Health("Grudge"), Is.GreaterThan(opening.Max()).And.LessThanOrEqualTo(24.5f));
            Assert.That(Health("Twins") * 2f, Is.GreaterThan(opening.Max()).And.LessThan(Health("Grudge")));
        }

        private static object Field(object target, string field) => target.GetType().GetField(field, Fields).GetValue(target);
        private static string[] Names(object target, string field) =>
            ((Array)Field(target, field)).Cast<object>().Select(item => item.ToString()).ToArray();
    }
}
