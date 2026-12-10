using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolRunHistoryTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Type LedgerType = Type.GetType("FamilyPortrait.Progression.RunHistoryLedger, Assembly-CSharp", true);
        private static readonly Type ReportType = Type.GetType("FamilyPortrait.Saving.RunReport, FamilyPortrait.RunSaving", true);
        private static readonly string[] FirstTwo = { "childhood-i", "childhood-ii" };
        private static readonly string[] AllThree = { "childhood-i", "childhood-ii", "school-i" };

        [Test]
        public void SchoolLossRetainsSecondFloorClearAndNeverCreditsSchoolClear()
        {
            object ledger = Activator.CreateInstance(LedgerType, true);
            object loss = Report("school-loss", "Defeat", 2, AllThree);
            Assert.That(Call(ledger, "Add", loss), Is.True);
            Assert.That(Call(ledger, "Add", loss), Is.False);
            object reopened = Reopen(ledger);
            object summary = Get(reopened, "Ordinary");
            Assert.That(Get(summary, "SecondFloorReached"), Is.EqualTo(1));
            Assert.That(Get(summary, "SecondFloorCompleted"), Is.EqualTo(1), "Finishing II does not require winning SCHOOL I.");
            Assert.That(Get(summary, "ThirdFloorReached"), Is.EqualTo(1));
            Assert.That(Get(summary, "ThirdFloorCompleted"), Is.Zero);
            Assert.That(Get(summary, "Wins"), Is.Zero);
            Assert.That(Field(Card(reopened, 0), "completedFloorIds"), Is.EqualTo(FirstTwo));
            Assert.That(Call(reopened, "Add", loss), Is.False);
        }

        [Test]
        public void SchoolWinRespectsModeAndLegacyVictoriesKeepTheSameTwoFloorRecord()
        {
            object ledger = Activator.CreateInstance(LedgerType, true);
            Assert.That(Call(ledger, "Add", Report("old-ii-victory", "Victory", 1, FirstTwo)), Is.True);
            object legacy = Reopen(ledger);
            Assert.That(Get(Get(legacy, "Normal"), "SecondFloorCompleted"), Is.EqualTo(1));
            Assert.That(Get(Get(legacy, "Normal"), "ThirdFloorReached"), Is.Zero);

            object completed = Report("school-hard-victory", "Victory", 2,
                new[] { "school-i", "unknown", "school-i", "childhood-i", "childhood-ii" }, hard: true);
            Assert.That(Call(legacy, "Add", completed), Is.True);
            Assert.That(Call(legacy, "Add", Report("challenge-no-school", "Victory", 2, AllThree,
                challenge: "glass-child")), Is.True);
            object reopened = Reopen(legacy);
            Assert.That(Field(Card(reopened, 0), "completedFloorIds"), Is.Empty);
            Assert.That(Field(Card(reopened, 1), "completedFloorIds"), Is.EqualTo(AllThree));
            Assert.That(Field(Card(reopened, 2), "completedFloorIds"), Is.EqualTo(FirstTwo));
            Assert.That(Get(Get(reopened, "Ordinary"), "SecondFloorCompleted"), Is.EqualTo(2));
            Assert.That(Get(Get(reopened, "Hard"), "ThirdFloorCompleted"), Is.EqualTo(1));
            Assert.That(Get(Get(reopened, "Normal"), "ThirdFloorCompleted"), Is.Zero);
            Assert.That(Get(Get(reopened, "Challenges"), "ThirdFloorReached"), Is.Zero);
            Assert.That(Call(reopened, "Add", completed), Is.False);
        }

        private static object Report(string id, string outcome, int floorIndex, string[] floors, bool hard = false,
            string challenge = null)
        {
            object report = Activator.CreateInstance(ReportType);
            Set(report, "id", id);
            Set(report, "floorIndex", floorIndex);
            Set(report, "completedFloorIds", floors);
            Set(report, "challengeId", challenge);
            Set(report, "difficulty", Enum.Parse(ReportType.GetField("difficulty").FieldType, hard ? "Hard" : "Normal"));
            Set(report, "outcome", Enum.Parse(ReportType.GetField("outcome").FieldType, outcome));
            return report;
        }

        private static object Reopen(object ledger)
        {
            object result = JsonUtility.FromJson(JsonUtility.ToJson(ledger), LedgerType);
            Call(result, "Normalize");
            return result;
        }

        private static object Card(object ledger, int index) => ((IEnumerable)Get(ledger, "Records")).Cast<object>().ElementAt(index);
        private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, Instance).SetValue(obj, value);
        private static object Field(object obj, string name) => obj.GetType().GetField(name, Instance).GetValue(obj);
        private static object Call(object obj, string name, params object[] args) =>
            obj.GetType().GetMethod(name, Instance).Invoke(obj, args);
        private static object Get(object obj, string name) => obj.GetType().GetProperty(name, Instance).GetValue(obj);
    }
}
