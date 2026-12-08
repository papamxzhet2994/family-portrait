using System;
using FamilyPortrait.Saving;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class DailyRunRulesTests
    {
        private static readonly DateTime Date = new(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void ADayHasTheSameVersionedRecipeRegardlessOfTimeOfDay()
        {
            var a = DailyRunRules.RecipeFor(Date, "0.1.0");
            var b = DailyRunRules.RecipeFor(Date.AddDays(1).AddTicks(-1), "0.1.0");
            Assert.That(a.seed, Is.EqualTo(b.seed));
            Assert.That(a.seed, Is.Not.Zero);
            Assert.That(a.ItemIds, Is.EqualTo(b.ItemIds));
            Assert.That(a.ActiveItemId, Is.EqualTo(b.ActiveItemId));
            Assert.That(a.modifierIndex, Is.EqualTo(b.modifierIndex));
            Assert.That(DailyRunRules.Date(a.day), Is.EqualTo(Date));
            Assert.That(a.IsCompatible("0.1.0"), Is.True);
            Assert.That(a.IsCompatible("0.1.1"), Is.False);
            Assert.That(DailyRunRules.RecipeFor(Date, "0.1.1").seed, Is.Not.EqualTo(a.seed));
            a.seed = 0;
            Assert.That(a.IsValid(), Is.False);
        }

        [Test]
        public void MidnightChangesTheRecipeAndResetsCountdown()
        {
            Assert.That(DailyRunRules.SecondsToReset(Date.AddDays(1).AddTicks(-1)), Is.EqualTo(1));
            Assert.That(DailyRunRules.SecondsToReset(Date.AddDays(1)), Is.EqualTo(86400));
            Assert.That(DailyRunRules.Day(Date.AddDays(1)), Is.EqualTo(DailyRunRules.Day(Date) + 1));
            for (int i = 0; i < 366; i++)
            {
                var a = DailyRunRules.RecipeFor(Date.AddDays(i), "0.1.0");
                var b = DailyRunRules.RecipeFor(Date.AddDays(i + 1), "0.1.0");
                Assert.That(a.seed, Is.Not.EqualTo(b.seed));
                Assert.That(a.modifierIndex, Is.Not.EqualTo(b.modifierIndex));
                Assert.That(a.StartingCoins, Is.Not.EqualTo(b.StartingCoins));
                Assert.That(a.MaximumHealth, Is.Not.EqualTo(b.MaximumHealth));
                Assert.That(a.ActiveItemId, Is.Not.EqualTo(b.ActiveItemId));
                Assert.That(a.ItemIds[0], Is.Not.EqualTo(b.ItemIds[0]));
                Assert.That(a.ItemIds[1], Is.Not.EqualTo(b.ItemIds[1]));
                Assert.That(a.DamageMultiplier, Is.Not.EqualTo(b.DamageMultiplier));
                Assert.That(a.FireRateMultiplier, Is.Not.EqualTo(b.FireRateMultiplier));
            }
        }

        [Test]
        public void ScoreCountsUniqueSecretsAndCombatClearsNotSafeRooms()
        {
            var report = new RunReport
            {
                outcome = RunOutcome.Victory, bossDefeated = true, visited = 8, cleared = 8, dailyCombatClears = 5,
                kills = 12, routeTrials = 2, secretIds = new[] { "shortcut", "shortcut", "epilogue" },
                damageTaken = 1.5f, seconds = 250f
            };
            var points = DailyRunRules.ScoreBreakdown(report);
            Assert.That(points.Boss, Is.EqualTo(2500));
            Assert.That(points.Rooms, Is.EqualTo(625));
            Assert.That(points.Enemies, Is.EqualTo(240));
            Assert.That(points.Trials, Is.EqualTo(500));
            Assert.That(points.Secrets, Is.EqualTo(350));
            Assert.That(points.DamagePenalty, Is.EqualTo(135));
            Assert.That(points.TimePenalty, Is.EqualTo(250));
            Assert.That(points.Total, Is.EqualTo(3830));
            report.outcome = RunOutcome.Abandoned;
            Assert.That(DailyRunRules.Score(report), Is.Zero);
        }

        [Test]
        public void ScoreNeverHasNegativeOrOverflowingContributions()
        {
            var report = new RunReport { outcome = RunOutcome.Defeat, visited = 7, dailyCombatClears = -3,
                kills = -99, routeTrials = -5, damageTaken = float.NaN, seconds = float.PositiveInfinity };
            Assert.That(DailyRunRules.Score(report), Is.Zero);
            report.kills = int.MaxValue;
            report.routeTrials = int.MaxValue;
            report.dailyCombatClears = int.MaxValue;
            var points = DailyRunRules.ScoreBreakdown(report);
            Assert.That(points.Rooms, Is.EqualTo(875));
            Assert.That(points.Enemies, Is.EqualTo(2400));
            Assert.That(points.Trials, Is.EqualTo(2000));
            Assert.That(points.DamagePenalty, Is.EqualTo(1800));
            Assert.That(points.TimePenalty, Is.EqualTo(900));
            Assert.That(points.Total, Is.EqualTo(2575));
        }
    }
}
