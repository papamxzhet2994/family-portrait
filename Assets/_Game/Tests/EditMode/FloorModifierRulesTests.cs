using FamilyPortrait.Floors;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class FloorModifierRulesTests
    {
        [Test]
        public void SeedSelectionHoldsAllInvariantsAndCanSelectEachModifier()
        {
            FloorModifier observed = 0;
            int unaffected = 0;
            for (int seed = -8192; seed < 8192; seed++)
            {
                var flags = FloorModifierRules.ForSeed(seed);
                Assert.That(flags, Is.EqualTo(FloorModifierRules.ForSeed(seed)));
                Assert.That(FloorModifierRules.IsValid(flags), Is.True);
                if (flags == 0) unaffected++;
                observed |= flags;
            }
            Assert.That(unaffected, Is.InRange(5000, 6200));
            foreach (var choice in FloorModifierRules.Definitions)
                Assert.That(observed & choice.Id, Is.EqualTo(choice.Id), choice.Title);
        }

        [Test]
        public void MirrorAndCleansingHonorSlotsAndKeepStartingLayoutFlags()
        {
            var quiet = FloorModifier.QuietDay;
            for (int seed = -128; seed < 128; seed++)
            {
                var addition = FloorModifierRules.FromMirror(seed, -1109, quiet);
                Assert.That(addition, Is.EqualTo(FloorModifierRules.FromMirror(seed, -1109, quiet)));
                Assert.That(addition, Is.Not.EqualTo(FloorModifier.None));
                Assert.That(FloorModifierRules.IsValid(quiet | addition), Is.True);
                Assert.That(FloorModifierRules.ActiveCurse(quiet | addition), Is.EqualTo(addition));
                Assert.That(FloorModifierRules.FromMirror(seed, -1109, quiet | addition), Is.EqualTo(FloorModifier.None));
                Assert.That(FloorModifierRules.IsValidCheckpoint(quiet, quiet | addition), Is.True);
                Assert.That(FloorModifierRules.IsValidCheckpoint(quiet | addition, quiet), Is.True);
            }
            Assert.That(FloorModifierRules.IsValidCheckpoint(quiet, FloorModifier.None), Is.False);
            Assert.That(FloorModifierRules.IsValid(quiet | FloorModifier.FamilyPressure), Is.False);
            Assert.That(FloorModifierRules.IsValid(FloorModifier.EmptyPockets | FloorModifier.LuckyChildhood), Is.False);
            Assert.That(FloorModifierRules.IsValid((FloorModifier)(1 << 19)), Is.False);
        }
    }
}
