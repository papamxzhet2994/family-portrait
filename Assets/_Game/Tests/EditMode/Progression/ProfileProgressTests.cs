using FamilyPortrait.Progression;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class ProfileProgressTests
    {
        [Test]
        public void SecondFloorBossTrophiesRequireDefeatAndTheSetSurvivesReload()
        {
            var profile = new ProgressBook();
            string[] ids = { "puppet_master", "other_me", "uninvited" };
            foreach (string id in ids)
            {
                Assert.That(profile.Record("enemy", id), Is.True);
                Assert.That(profile.Awarded(id), Is.False, "Encountering is not defeating.");
                Assert.That(profile.Record("item", id), Is.True);
                Assert.That(profile.Awarded(id), Is.False, "A trophy does not depend on item pickup facts.");
                Assert.That(profile.Record("defeated", id), Is.True);
                Assert.That(profile.Record("defeated", id), Is.False);
                Assert.That(profile.Awarded(id), Is.True);
                Assert.That(profile.Awarded("childhood_ii_all_bosses"), Is.EqualTo(id == "uninvited"));
            }
            var restored = new ProgressBook(profile.Export());
            foreach (string id in ids)
                Assert.That(restored.Awarded(id), Is.True, id);
            Assert.That(restored.Awarded("childhood_ii_all_bosses"), Is.True);
        }

        [Test]
        public void SecondFloorProgressIsOrderedAndPersistsWithoutDuplicateFacts()
        {
            var progress = new ProgressBook(new[] { "milestone:floor_completed" });
            Assert.That(progress.Awarded("childhood_done"), Is.True);
            Assert.That(progress.Awarded(ProgressBook.ChildhoodSecondReached), Is.False);
            Assert.That(progress.Awarded(ProgressBook.ChildhoodSecondCompleted), Is.False);

            Assert.That(progress.Record("milestone", ProgressBook.ChildhoodSecondReached), Is.True);
            Assert.That(progress.Record("milestone", ProgressBook.ChildhoodSecondReached), Is.False);
            Assert.That(progress.Awarded(ProgressBook.ChildhoodSecondReached), Is.True);
            Assert.That(progress.Awarded(ProgressBook.ChildhoodSecondCompleted), Is.False);
            Assert.That(progress.Record("milestone", ProgressBook.ChildhoodSecondCompleted), Is.True);
            Assert.That(progress.Record("milestone", ProgressBook.ChildhoodSecondCompleted), Is.False);

            var reopened = new ProgressBook(progress.Export());
            Assert.That(reopened.Awarded(ProgressBook.ChildhoodSecondReached), Is.True);
            Assert.That(reopened.Awarded(ProgressBook.ChildhoodSecondCompleted), Is.True);
            var completedOnly = new ProgressBook(new[] { "milestone:" + ProgressBook.ChildhoodSecondCompleted });
            Assert.That(completedOnly.Awarded(ProgressBook.ChildhoodSecondReached), Is.True);
        }

        [Test]
        public void SchoolAchievementsRequireSchoolFactsAndSurviveReload()
        {
            var profile = new ProgressBook(new[] { "milestone:" + ProgressBook.ChildhoodSecondCompleted,
                "enemy:big_mouth", "defeated:big_mouth" });
            Assert.That(profile.Awarded(ProgressBook.SchoolFirstReached), Is.False);
            Assert.That(profile.Awarded(ProgressBook.SchoolFirstCompleted), Is.False);
            Assert.That(profile.Record("milestone", ProgressBook.SchoolFirstReached), Is.True);
            Assert.That(profile.Record("milestone", ProgressBook.SchoolFirstReached), Is.False);
            Assert.That(profile.Awarded(ProgressBook.SchoolFirstReached), Is.True);
            Assert.That(profile.Awarded(ProgressBook.SchoolFirstCompleted), Is.False);
            Assert.That(profile.Record("milestone", ProgressBook.SchoolFirstCompleted), Is.True);
            Assert.That(profile.Record("milestone", ProgressBook.SchoolFirstCompleted), Is.False);

            var reopened = new ProgressBook(profile.Export());
            Assert.That(reopened.Awarded(ProgressBook.ChildhoodSecondCompleted), Is.True);
            Assert.That(reopened.Awarded(ProgressBook.SchoolFirstReached), Is.True);
            Assert.That(reopened.Awarded(ProgressBook.SchoolFirstCompleted), Is.True);
            var completedOnly = new ProgressBook(new[] { "milestone:" + ProgressBook.SchoolFirstCompleted });
            Assert.That(completedOnly.Awarded(ProgressBook.SchoolFirstReached), Is.True);
        }

        [Test]
        public void RepeatedEventsAreIdempotentAndExportsAreStable()
        {
            var profile = new ProgressBook();
            Assert.That(profile.Record("item", "feedback"), Is.True);
            Assert.That(profile.Record("item", "feedback"), Is.False);
            Assert.That(profile.Record("room", "treasure"), Is.True);
            Assert.That(profile.Record("defeated", "watcher"), Is.True);
            Assert.That(profile.Record("enemy", "watcher"), Is.False);
            Assert.That(profile.Export(), Is.EqualTo(new[]
                { "defeated:watcher", "enemy:watcher", "item:feedback", "room:treasure" }));
            Assert.That(new ProgressBook(profile.Export()).Export(), Is.EqualTo(profile.Export()));
        }

        [Test]
        public void UnknownValidFactsSurviveAndMalformedFactsAreIgnored()
        {
            var profile = new ProgressBook(new[]
            {
                null, "", "missing-divider", "bad:bad:extra", "enemy:Враг", "enemy:two words",
                "defeated:whisper", "future-category:future_id", "defeated:whisper", "room:treasure"
            });
            Assert.That(profile.Export(), Is.EqualTo(new[]
                { "defeated:whisper", "enemy:whisper", "future-category:future_id", "room:treasure" }));
            Assert.That(profile.Record("item", " uppercase "), Is.False);
            Assert.That(profile.Record("item", new string('a', 81)), Is.False);
            Assert.That(profile.Has("defeated", "whisper"), Is.True);
            Assert.That(profile.Awarded("made_up"), Is.False);
        }

        [Test]
        public void AchievementsDistinguishVisitsEncountersDefeatsAndCompletion()
        {
            var profile = new ProgressBook(new[] { "room:boss", "room:challenge", "enemy:big_mouth" });
            Assert.That(profile.Awarded("first_defeat"), Is.False);
            Assert.That(profile.Awarded("big_mouth"), Is.False);
            Assert.That(profile.Awarded("trial"), Is.False);
            Assert.That(profile.Awarded("childhood_done"), Is.False);
            profile.Record("defeated", "big_mouth");
            Assert.That(profile.Awarded("first_defeat"), Is.True);
            Assert.That(profile.Awarded("big_mouth"), Is.True);
            Assert.That(profile.Awarded("childhood_done"), Is.False, "Boss defeat isn't the exit.");
            profile.Record("milestone", "challenge_cleared");
            profile.Record("milestone", "floor_completed");
            Assert.That(profile.Awarded("trial"), Is.True);
            Assert.That(profile.Awarded("childhood_done"), Is.True);
            Assert.That(profile.Awarded("without_a_scratch"), Is.False);
            profile.Record("milestone", "damage_free_floor");
            Assert.That(profile.Awarded("without_a_scratch"), Is.True);
        }

        [Test]
        public void OptionalRouteAwardsOnlyOnSpecificMilestonesAndSurviveReload()
        {
            var profile = new ProgressBook(new[] { "defeated:big_mouth", "milestone:challenge_cleared", "room:abandoned" });
            Assert.That(profile.Awarded("other_way"), Is.False);
            Assert.That(profile.Awarded("held_steady"), Is.False);
            Assert.That(profile.Awarded("unwritten"), Is.False);

            Assert.That(profile.Record("milestone", ProgressBook.DangerousRouteFact), Is.True);
            Assert.That(profile.Record("milestone", ProgressBook.DangerousRouteFact), Is.False);
            Assert.That(profile.Awarded("other_way"), Is.True);
            Assert.That(profile.Awarded("held_steady"), Is.False);
            Assert.That(profile.Record("milestone", ProgressBook.RouteTrialFact), Is.True);
            Assert.That(profile.Record("secret", ProgressBook.RouteEpilogueSecretId), Is.True);
            Assert.That(profile.Record("secret", ProgressBook.RouteEpilogueSecretId), Is.False);

            var reopened = new ProgressBook(profile.Export());
            Assert.That(reopened.Awarded("other_way"), Is.True);
            Assert.That(reopened.Awarded("held_steady"), Is.True);
            Assert.That(reopened.Awarded("unwritten"), Is.True);
            Assert.That(reopened.Count("secret"), Is.EqualTo(1));
        }

        [Test]
        public void LegacyNormalMarksDoNotCreditFutureHardWinsOnNormal()
        {
            var profile = new ProgressBook(new[] { "defeated:big_mouth", "milestone:floor_completed",
                "milestone:damage_free_floor", "item:feedback" });
            Assert.That(profile.ImportLegacyNormalMarks(), Is.True);
            Assert.That(profile.Has("normal_boss", "big_mouth"), Is.True);
            Assert.That(profile.Has("normal_item", "feedback"), Is.True);
            Assert.That(profile.Has("normal_clear", "childhood-i"), Is.True);
            Assert.That(profile.Has("normal_clear", "flawless"), Is.True);
            Assert.That(profile.Awarded("hard_childhood_done"), Is.False);
            Assert.That(profile.Awarded("hard_big_mouth"), Is.False);

            profile.Record("defeated", "no_signal");
            profile.Record("hard_boss", "no_signal");
            profile.Record("hard_item", "delay");
            profile.Record("hard_clear", "childhood-i");
            profile.Record("hard_clear", "low-health");
            var reopened = new ProgressBook(profile.Export());
            Assert.That(reopened.ImportLegacyNormalMarks(), Is.False);
            Assert.That(reopened.Has("normal_boss", "no_signal"), Is.False);
            Assert.That(reopened.Has("normal_item", "delay"), Is.False);
            Assert.That(reopened.Awarded("hard_no_signal"), Is.True);
            Assert.That(reopened.Awarded("hard_childhood_done"), Is.True);
            Assert.That(reopened.Awarded("hard_low_health"), Is.True);
            Assert.That(reopened.Awarded("hard_flawless"), Is.False);
        }

        [Test]
        public void CollectionsCountDistinctFactsAcrossRestarts()
        {
            var profile = new ProgressBook(new[] { "item:feedback", "item:delay", "item:feedback" });
            Assert.That(profile.Awarded("two_echoes"), Is.True);
            Assert.That(profile.Count("item"), Is.EqualTo(2));
            Assert.That(profile.Awarded("trinkets"), Is.False);
            profile = new ProgressBook(profile.Export());
            profile.Record("item", "chorus");
            Assert.That(profile.Awarded("trinkets"), Is.True);
            Assert.That(profile.Awarded("collection"), Is.False);
            foreach (string enemy in new[] { "whisper", "watcher", "toy", "crawler", "mockery", "tantrum" })
                profile.Record("defeated", enemy);
            Assert.That(profile.Awarded("three_faces"), Is.True);
            Assert.That(profile.Awarded("three_defeats"), Is.True);
            Assert.That(profile.Awarded("six_originals"), Is.True);
            profile.Record("memory", "photo-event");
            Assert.That(profile.Awarded("remembered"), Is.True);
            Assert.That(profile.Awarded("exchange"), Is.False);
            profile.Record("milestone", "exchange_completed");
            Assert.That(profile.Awarded("exchange"), Is.True);
        }
    }
}
