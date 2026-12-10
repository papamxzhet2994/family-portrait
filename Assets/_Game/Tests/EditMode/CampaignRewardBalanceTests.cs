using System;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;

namespace FamilyPortrait.Tests
{
    public sealed class CampaignRewardBalanceTests
    {
        private const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic;

        private static MethodInfo Policy(string method) =>
            Type.GetType("FamilyPortrait.Floors.CampaignRewardPolicy, Assembly-CSharp", true)
                .GetMethod(method, Internal);

        [TestCase(1, "Assets/_Game/Settings/Childhood I Floor.asset", 0, 14)]
        [TestCase(2, "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodII/ChildhoodIIFloor.asset", 18, 27)]
        public void StandardRewardHasOneRareRollWithoutReplacingLegacyRecipe(int tier, string path,
            int legacyChance, int newChance)
        {
            var floor = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(path);
            Assert.That(floor, Is.Not.Null);
            Assert.That(floor.RareRewardChance, Is.EqualTo(legacyChance));
            Assert.That(floor.CampaignRareRewardChance, Is.EqualTo(newChance));

            var select = Policy("Select");
            var roll = Policy("Roll");
            var counts = new int[4];
            for (int seed = -4096; seed < 4096; seed++)
            {
                int content = unchecked((int)(uint)roll.Invoke(null, new object[] { seed, tier, 0xD43B6CB2u }));
                var args = new object[] { seed, content, (seed & 1) == 0, tier, newChance, 0 };
                int result = Convert.ToInt32(select.Invoke(null, args));
                Assert.That(Convert.ToInt32(select.Invoke(null, args)), Is.EqualTo(result));
                counts[result]++;
            }
            Assert.That((counts[2] + counts[3]) / 8192f, Is.InRange((newChance - 2) / 100f, (newChance + 2) / 100f));
            Assert.That(counts[3] / 8192f, Is.InRange(tier == 1 ? .055f : .16f, tier == 1 ? .085f : .20f));
            Assert.That(counts[0], Is.GreaterThan(0));
            Assert.That(counts[1], Is.GreaterThan(0));
        }

        [TestCase(0, false, false, 1, 0)]
        [TestCase(1, false, false, 1, 0)]
        [TestCase(2, false, false, 0, 2)]
        [TestCase(2, false, false, 1, 1)]
        [TestCase(2, true, false, 1, 1)]
        [TestCase(2, false, true, 1, 1)]
        [TestCase(3, false, true, 1, 1)]
        public void OptionalCachesRetainHardPenaltyWithoutErasingAuthoredPayouts(
            int authored, bool empty, bool quiet, int reduction, int expected)
        {
            Assert.That(Policy("OptionalCoins").Invoke(null, new object[] { authored, empty, quiet, reduction }),
                Is.EqualTo(expected));
        }

        [TestCase(3, 0, 3)]
        [TestCase(3, 1, 4)]
        [TestCase(4, 1, 5)]
        [TestCase(5, 1, 5)]
        [TestCase(8, 1, 8)]
        public void PremiumActiveOfferDoesNotDoublePenalizeTightHardEconomy(int price, int surcharge, int expected)
        {
            Assert.That(Policy("ActiveShopPrice").Invoke(null, new object[] { price, surcharge }),
                Is.EqualTo(expected));
        }
    }
}
