using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChallengeProfilePlayModeTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void ChallengeStatsRoundTripThroughUnitySerializer()
        {
            // Use isolated data rather than altering the editor's ephemeral campaign profile.
            var type = Type.GetType("FamilyPortrait.Progression.ChallengeRunLedger, Assembly-CSharp", true);
            object ledger = Activator.CreateInstance(type, true);
            const string first = "first-test";
            const string second = "second-test";
            Assert.That(Call(ledger, "Start", first), Is.True);
            Assert.That(Call(ledger, "Fail", first), Is.True);
            Assert.That(Call(ledger, "Fail", first), Is.False);
            Assert.That(Call(ledger, "Start", first), Is.True);
            Assert.That(Call(ledger, "Win", first, 20d), Is.True);
            Assert.That(Call(ledger, "Start", first), Is.True);
            Assert.That(Call(ledger, "Win", first, 30d), Is.True);
            Assert.That(Call(ledger, "Start", second), Is.True);

            object reopened = JsonUtility.FromJson(JsonUtility.ToJson(ledger), type);
            Call(reopened, "Normalize");
            var firstStats = Call(reopened, "Get", first);
            Assert.That(Get(firstStats, "Attempts"), Is.EqualTo(3));
            Assert.That(Get(firstStats, "Deaths"), Is.EqualTo(1));
            Assert.That(Get(firstStats, "Wins"), Is.EqualTo(2));
            Assert.That(Get(firstStats, "BestSeconds"), Is.EqualTo(20d));
            var secondStats = Call(reopened, "Get", second);
            Assert.That(Get(secondStats, "Attempts"), Is.EqualTo(1));
            Assert.That(Get(secondStats, "Wins"), Is.EqualTo(0));
        }

        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Instance).Invoke(target, args);

        private static object Get(object target, string property) =>
            target.GetType().GetProperty(property, Instance).GetValue(target);
    }
}
