using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class RoomPaperHistoryTests
    {
        [TestCase("school1-locked-library", 5)]
        [TestCase("school1-classroom", 3)]
        [TestCase("school1-gym", 1)]
        [TestCase("school1-toilets", 1)]
        [TestCase("school1-long-corridor", 1)]
        [TestCase("storage-paper", 5)]
        [TestCase("living-set", 2)]
        [TestCase("ch2-static-archive", 5)]
        [TestCase("ch2-missing-water", 1)]
        public void PaperBudgetFollowsRoomPurpose(string id, int expected)
        {
            var type = Type.GetType("FamilyPortrait.Environment.LoosePages, Assembly-CSharp", true);
            var budget = type.GetMethod("GroupBudget", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That((int)budget.Invoke(null, new object[] { id, new Vector2(16, 12) }), Is.EqualTo(expected));
            Assert.That((int)budget.Invoke(null, new object[] { id, new Vector2(4, 4) }), Is.InRange(1, expected));
        }
    }
}
