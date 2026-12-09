using FamilyPortrait.Progression;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionItemProgressTests
    {
        [Test]
        public void AlbumCountsUniqueDiscoveredExpansionItemsAndSurvivesReload()
        {
            var profile = new ProgressBook(new[] { "item:feedback", "item:delay", "item:broken_microphone" });
            Assert.That(profile.Awarded(ExpansionItemProgress.First), Is.False);
            Assert.That(profile.Awarded(ExpansionItemProgress.Six), Is.False);
            string[] discoveries =
            {
                "broken_frequency", "pressure_point", "nervous_system", "dead_channel",
                "damaged_eardrum", "dead_pixels", "aftershock", "screaming_mirror",
                "sound_collapse", "inner_demons", "uncontrolled_anger", "memory_loss"
            };
            for (int i = 0; i < discoveries.Length; i++)
            {
                Assert.That(profile.Record("item", discoveries[i]), Is.True);
                Assert.That(profile.Record("item", discoveries[i]), Is.False);
                Assert.That(profile.Awarded(ExpansionItemProgress.First), Is.True);
                Assert.That(profile.Awarded(ExpansionItemProgress.Six), Is.EqualTo(i >= 5));
                Assert.That(profile.Awarded(ExpansionItemProgress.Complete), Is.EqualTo(i == 11));
            }
            var restored = new ProgressBook(profile.Export());
            Assert.That(restored.Awarded(ExpansionItemProgress.Complete), Is.True);
            Assert.That(restored.Count("item"), Is.EqualTo(15));
        }
    }
}
