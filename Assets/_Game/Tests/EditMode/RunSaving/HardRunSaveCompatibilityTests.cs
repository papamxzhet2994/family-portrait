using System;
using System.IO;
using System.Text.RegularExpressions;
using FamilyPortrait.Saving;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class HardRunSaveCompatibilityTests
    {
        private string directory;
        private RunSaveStore store;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "fp-hard-save-" + Guid.NewGuid().ToString("N"));
            store = new RunSaveStore(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }

        [Test]
        public void ACheckpointWithoutDifficultyFieldsContinuesAsNormal()
        {
            var fixture = Snapshot(3190, RunDifficulty.Normal, 0);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(fixture).Status);
            string priorFormat = Regex.Replace(File.ReadAllText(store.PrimaryPath),
                @"""difficulty(Revision)?""\s*:\s*\d+\s*,\s*", "");
            StringAssert.DoesNotContain("\"difficulty", priorFormat);
            File.WriteAllText(store.PrimaryPath, priorFormat);
            var result = store.Load(fixture.layoutSignature);
            Assert.AreEqual(RunSaveStatus.Loaded, result.Status);
            Assert.AreEqual(fixture.seed, result.Snapshot.seed);
            Assert.AreEqual(RunDifficulty.Normal, result.Snapshot.difficulty);
            Assert.AreEqual(0, result.Snapshot.difficultyRevision);
            Assert.AreEqual(RunDifficulty.Normal, result.Snapshot.history.difficulty);
        }

        [Test]
        public void HardRoundTripPreservesRuleRevisionAndHistory()
        {
            var fixture = Snapshot(8181, RunDifficulty.Hard, 1);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(fixture).Status);
            var loaded = store.Load(fixture.layoutSignature);
            Assert.AreEqual(RunSaveStatus.Loaded, loaded.Status);
            Assert.AreEqual(RunDifficulty.Hard, loaded.Snapshot.difficulty);
            Assert.AreEqual(1, loaded.Snapshot.difficultyRevision);
            Assert.AreEqual(RunDifficulty.Hard, loaded.Snapshot.history.difficulty);
            Assert.AreEqual(1, loaded.Snapshot.history.difficultyRevision);
        }

        [Test]
        public void MismatchedAndUnknownRulesDoNotOverwriteAValidCheckpoint()
        {
            var original = Snapshot(6381, RunDifficulty.Hard, 1);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(original).Status);

            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(Snapshot(710, RunDifficulty.Hard, 0)).Status);
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(Snapshot(710, RunDifficulty.Hard, 55)).Status);
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(Snapshot(710, RunDifficulty.Normal, 1)).Status);
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(Snapshot(710, (RunDifficulty)23, 1)).Status);

            var mismatch = Snapshot(710, RunDifficulty.Hard, 1);
            mismatch.history.difficulty = RunDifficulty.Normal;
            mismatch.history.difficultyRevision = 0;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(mismatch).Status);

            // Challenges retain their own rule definitions, not a second difficulty switch.
            var challenge = Snapshot(710, RunDifficulty.Hard, 1);
            challenge.challengeId = challenge.history.challengeId = "dead-silence";
            challenge.challengeRevision = challenge.history.challengeRevision = 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(challenge).Status);
            Assert.AreEqual(original.seed, store.Load().Snapshot.seed);
        }

        private static RunSnapshot Snapshot(int seed, RunDifficulty mode, int revision) => new()
        {
            floorId = "childhood-i", seed = seed, difficulty = mode, difficultyRevision = revision,
            currentRoomId = "bedroom", layoutSignature = new string('b', 64), elapsedSeconds = 13f,
            rooms = new[] { new RoomSnapshot { roomId = "bedroom", status = SavedRoomStatus.Visited } },
            player = new PlayerSnapshot { health = 6f, maxHealth = 6f },
            boss = new BossSnapshot { status = SavedBossStatus.NotEncountered },
            history = new RunReport
            {
                id = "044a1322b1724a33a71225a41e7f60aa", startedUtcTicks = 1, seconds = 13f,
                seed = seed, difficulty = mode, difficultyRevision = revision
            }
        };
    }
}
