using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class RunHistoryLedgerPlayModeTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        [Test]
        public void RecentCardsAndLifetimeTotalsRoundTripWithoutDoubleCounting()
        {
            // Use an isolated ledger; this test never alters the campaign profile or disk.
            var type = Type.GetType("FamilyPortrait.Progression.RunHistoryLedger, Assembly-CSharp", true);
            object ledger = Activator.CreateInstance(type, true);
            object win = Report("history-first", "Victory", 20f, boss: "big_mouth");
            Assert.That(Call(ledger, "Add", win), Is.True);
            Assert.That(Call(ledger, "Add", win), Is.False);
            for (int i = 0; i < 100; i++)
                Assert.That(Call(ledger, "Add", Report("history-abandoned-" + i, "Abandoned", 5f)), Is.True);
            object challenge = Report("history-challenge", "Defeat", 34f, challenge: "glass-child", attacker: "toy");
            Assert.That(Call(ledger, "Add", challenge), Is.True);

            object reopened = JsonUtility.FromJson(JsonUtility.ToJson(ledger), type);
            Call(reopened, "Normalize");
            Assert.That(Call(reopened, "Add", win), Is.False, "Evicted cards must still be deduplicated.");
            var cards = ((IEnumerable)Get(reopened, "Records")).Cast<object>().ToArray();
            Assert.That(cards.Length, Is.EqualTo(96));
            Assert.That(cards[0].GetType().GetField("id").GetValue(cards[0]), Is.EqualTo("history-challenge"));
            object campaign = Get(reopened, "Ordinary");
            Assert.That(Get(campaign, "Runs"), Is.EqualTo(101));
            Assert.That(Get(campaign, "CurrentWinStreak"), Is.EqualTo(1));
            Assert.That(Get(campaign, "WinRate"), Is.EqualTo(1d));
            Assert.That(Get(campaign, "TopBossId"), Is.EqualTo("big_mouth"));
            object trial = Call(reopened, "ForChallenge", "glass-child");
            Assert.That(Get(trial, "Defeats"), Is.EqualTo(1));
            Assert.That(Get(trial, "DeadliestEnemyId"), Is.EqualTo("toy"));
        }

        [Test]
        public void LegacyAggregateBecomesNormalAndHardPersistsSeparately()
        {
            var type = Type.GetType("FamilyPortrait.Progression.RunHistoryLedger, Assembly-CSharp", true);
            object ledger = Activator.CreateInstance(type, true);
            for (int i = 0; i < 100; i++)
                Call(ledger, "Add", Report("legacy-normal-" + i, "Victory", 20f));

            // Equivalent to a saved legacy document where the difficulty fields are absent.
            type.GetField("difficultyVersion", Instance).SetValue(ledger, 0);
            type.GetField("normal", Instance).SetValue(ledger, null);
            type.GetField("hard", Instance).SetValue(ledger, null);
            object reopened = JsonUtility.FromJson(JsonUtility.ToJson(ledger), type);
            Call(reopened, "Normalize");
            Assert.That(Get(Get(reopened, "Normal"), "Wins"), Is.EqualTo(100), "Copy all legacy wins, not 96 retained cards.");
            Assert.That(Get(Get(reopened, "Hard"), "Runs"), Is.EqualTo(0));

            object hard = Report("hard-fresh", "Defeat", 18f);
            var field = hard.GetType().GetField("difficulty");
            field.SetValue(hard, Enum.Parse(field.FieldType, "Hard"));
            Assert.That(Call(reopened, "Add", hard), Is.True);
            reopened = JsonUtility.FromJson(JsonUtility.ToJson(reopened), type);
            Call(reopened, "Normalize");
            Assert.That(Get(Get(reopened, "Ordinary"), "Runs"), Is.EqualTo(101));
            Assert.That(Get(Get(reopened, "Normal"), "Runs"), Is.EqualTo(100));
            Assert.That(Get(Get(reopened, "Hard"), "Defeats"), Is.EqualTo(1));
            Assert.That(Call(reopened, "Add", hard), Is.False);
        }

        [Test]
        public void NarrowAndFullCampaignResultsRetainSeparateSecondFloorCounts()
        {
            var type = Type.GetType("FamilyPortrait.Progression.RunHistoryLedger, Assembly-CSharp", true);
            object ledger = Activator.CreateInstance(type, true);
            Assert.That(Call(ledger, "Add", Report("demo-victory", "Victory", 20f)), Is.True);

            object defeat = Report("second-floor-defeat", "Defeat", 44f);
            var reportType = defeat.GetType();
            reportType.GetField("floorIndex").SetValue(defeat, 1);
            // Malformed source lists are normalized; dying on II must not count as clearing it.
            reportType.GetField("completedFloorIds").SetValue(defeat,
                new[] { "childhood-i", "childhood-ii", "unrelated" });
            Assert.That(Call(ledger, "Add", defeat), Is.True);

            object victory = Report("campaign-victory", "Victory", 78f);
            reportType.GetField("floorIndex").SetValue(victory, 1);
            reportType.GetField("completedFloorIds").SetValue(victory,
                new[] { "childhood-ii", "childhood-i", "childhood-ii" });
            Assert.That(Call(ledger, "Add", victory), Is.True);
            Assert.That(Call(ledger, "Add", victory), Is.False);

            object reopened = JsonUtility.FromJson(JsonUtility.ToJson(ledger), type);
            Call(reopened, "Normalize");
            Assert.That(Get(Get(reopened, "Ordinary"), "SecondFloorReached"), Is.EqualTo(2));
            Assert.That(Get(Get(reopened, "Ordinary"), "SecondFloorCompleted"), Is.EqualTo(1));
            Assert.That(Get(Get(reopened, "Ordinary"), "Wins"), Is.EqualTo(2));
            var recent = ((IEnumerable)Get(reopened, "Records")).Cast<object>().ToArray();
            Assert.That(reportType.GetField("completedFloorIds").GetValue(recent[0]),
                Is.EqualTo(new[] { "childhood-i", "childhood-ii" }));
            Assert.That(reportType.GetField("completedFloorIds").GetValue(recent[1]),
                Is.EqualTo(new[] { "childhood-i" }));
            Assert.That(reportType.GetField("completedFloorIds").GetValue(recent[2]), Is.Empty);
        }

        private static object Report(string id, string outcome, float seconds, string challenge = null,
            string boss = null, string attacker = null)
        {
            var type = Type.GetType("FamilyPortrait.Saving.RunReport, FamilyPortrait.RunSaving", true);
            object report = Activator.CreateInstance(type);
            var outcomeField = type.GetField("outcome");
            outcomeField.SetValue(report, Enum.Parse(outcomeField.FieldType, outcome));
            type.GetField("id").SetValue(report, id);
            type.GetField("seconds").SetValue(report, seconds);
            type.GetField("challengeId").SetValue(report, challenge);
            type.GetField("bossId").SetValue(report, boss);
            type.GetField("bossDefeated").SetValue(report, boss != null);
            type.GetField("lastAttackerId").SetValue(report, attacker);
            return report;
        }

        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Instance).Invoke(target, args);

        private static object Get(object target, string property) =>
            target.GetType().GetProperty(property, Instance).GetValue(target);
    }
}
