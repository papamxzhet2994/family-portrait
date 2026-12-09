using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class FloorTransitionSelectionTests
    {
        private static MethodInfo Selector => Type.GetType("FamilyPortrait.Core.FloorTransitionCatalog, Assembly-CSharp", true)
            .GetMethod("SelectIndex", BindingFlags.Static | BindingFlags.NonPublic);

        [Test]
        public void EveryOtherEntryIsReachableExactlyOncePerRollEvenAcrossFloorPairs()
        {
            var select = Selector;
            int rollCount(int count, int last) => count - (count > 1 && last >= 0 ? 1 : 0);
            for (int count = 1; count <= 12; count++)
            for (int last = -1; last < count; last++)
            {
                var seen = new HashSet<int>();
                for (int roll = 0; roll < rollCount(count, last); roll++)
                {
                    int selected = (int)select.Invoke(null, new object[] { count, last, roll });
                    Assert.That(selected, Is.InRange(0, count - 1));
                    Assert.That(seen.Add(selected), Is.True);
                }
                Assert.That(seen.Count, Is.EqualTo(rollCount(count, last)));
                if (count > 1 && last >= 0) Assert.That(seen.Contains(last), Is.False);
            }
            Assert.That(select.Invoke(null, new object[] { 0, -1, 0 }), Is.EqualTo(-1));
        }
    }
}
