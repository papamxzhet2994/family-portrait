using System;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Saving;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class DailyRunLedgerTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly DateTime Day = new(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);
        // Progression consumes the common save DTOs from the game's runtime
        // assembly, which Edit Mode's test asmdef cannot reference directly.
        private static Type LedgerType => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("FamilyPortrait.Progression.DailyRunLedger", false))
            .First(t => t != null);

        [Test]
        public void ReservationSurvivesRestartClockRollbackAndVersionChange()
        {
            object ledger = Activator.CreateInstance(LedgerType, nonPublic: true);
            var original = Recipe(0);
            string id = Guid.NewGuid().ToString("N");
            Assert.That(Call(ledger, "Observe", original.day), Is.True);
            Assert.That(Call(ledger, "Reserve", original, id), Is.True);
            Assert.That(Call(ledger, "MarkCheckpoint", original.day, id), Is.True);

            ledger = JsonUtility.FromJson(JsonUtility.ToJson(ledger), LedgerType);
            Call(ledger, "Normalize");
            Assert.That(Call(ledger, "Reserve", Recipe(0, "0.1.1"), Guid.NewGuid().ToString("N")), Is.False);
            var record = Call(ledger, "Find", original.day);
            Assert.That(record.GetType().GetField("checkpointSeen").GetValue(record), Is.True);
            Assert.That(Call(ledger, "Observe", Recipe(1).day), Is.True);
            Assert.That(Call(ledger, "Observe", original.day), Is.False);
            Assert.That(Call(ledger, "Reserve", Recipe(1), Guid.NewGuid().ToString("N")), Is.True);
        }

        [Test]
        public void NextDayCanFinishBeforeEarlierRunWithoutLosingStreak()
        {
            object ledger = Activator.CreateInstance(LedgerType, nonPublic: true);
            var first = Recipe(0);
            var second = Recipe(1);
            string firstId = Guid.NewGuid().ToString("N");
            string secondId = Guid.NewGuid().ToString("N");

            Assert.That(Call(ledger, "Observe", first.day), Is.True);
            Assert.That(Call(ledger, "Reserve", first, firstId), Is.True);
            Assert.That(Call(ledger, "Observe", second.day), Is.True);
            Assert.That(Call(ledger, "Reserve", second, secondId), Is.True);
            Assert.That(Call(ledger, "Complete", Result(second, firstId)), Is.False);
            Assert.That(Call(ledger, "Complete", Result(second, secondId, practice: true)), Is.False);
            Assert.That(Call(ledger, "Complete", Result(second, secondId)), Is.True);
            Assert.That(Call(ledger, "Complete", Result(first, firstId)), Is.True);
            Assert.That(Call(ledger, "Complete", Result(first, firstId)), Is.False);

            Assert.That(Stat(ledger, "CurrentStreak"), Is.EqualTo(2));
            Assert.That(Stat(ledger, "BestStreak"), Is.EqualTo(2));
            Assert.That(Stat(ledger, "BestScore"), Is.EqualTo(3950));
            Assert.That(Call(ledger, "Observe", Recipe(3).day), Is.True);
            Assert.That(Stat(ledger, "CurrentStreak"), Is.Zero);
            Assert.That(Stat(ledger, "BestStreak"), Is.EqualTo(2));
        }

        private static DailyRunRecipe Recipe(int offset, string version = "0.1.0") =>
            DailyRunRules.RecipeFor(Day.AddDays(offset), version);

        private static RunReport Result(DailyRunRecipe recipe, string id, bool practice = false) => new()
        {
            id = id, dailyRecipe = recipe, seed = recipe.seed, practice = practice,
            outcome = RunOutcome.Victory, bossDefeated = true, dailyScore = 9999,
            visited = 13, cleared = 11, dailyCombatClears = 10, seconds = 100f,
            kills = 15
        };

        private static object Call(object ledger, string member, params object[] args) =>
            LedgerType.GetMethod(member, Members).Invoke(ledger, args);

        private static object Stat(object ledger, string name)
        {
            var stats = LedgerType.GetProperty("Stats", Members).GetValue(ledger);
            return stats.GetType().GetField(name, Members).GetValue(stats);
        }
    }
}
