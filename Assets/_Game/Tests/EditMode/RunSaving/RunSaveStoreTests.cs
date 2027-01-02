using System;
using System.IO;
using FamilyPortrait.Saving;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class RunSaveStoreTests
    {
        private string directory;
        private RunSaveStore store;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "fp-run-" + Guid.NewGuid().ToString("N"));
            store = new RunSaveStore(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [TestCase(SavedPsyche.Eligible)]
        [TestCase(SavedPsyche.Consolation)]
        [TestCase(SavedPsyche.Breakdown)]
        public void PsycheOutcomePersistsOnlyOnCurrentChildhoodRoutes(SavedPsyche state)
        {
            RunSnapshot first = Example(9514);
            Assert.AreEqual(SavedPsyche.Legacy, first.psyche);
            first.psyche = state;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(first).Status);
            first.routeVersion = first.roomFormatVersion = 1;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(first).Status);
            Assert.AreEqual(state, store.Load().Snapshot.psyche);
            first.psyche = (SavedPsyche)4;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(first).Status);
            first.psyche = state;
            first.challengeId = "test-run";
            first.challengeRevision = 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(first).Status);

            RunSnapshot second = SecondFloor(9514, 7219);
            second.psyche = state;
            second.routeVersion = second.roomFormatVersion = 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.specialRoomVersion = 1;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(second).Status);
            Assert.AreEqual(state, store.Load().Snapshot.psyche);

            RunSnapshot school = ThirdFloor(9514, 3113);
            school.psyche = state;
            school.routeVersion = school.roomFormatVersion = 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(school).Status);
        }

        [TestCase(0, RunSaveStatus.Saved)]
        [TestCase(1, RunSaveStatus.Saved)]
        [TestCase(2, RunSaveStatus.Saved)]
        [TestCase(3, RunSaveStatus.Saved)]
        [TestCase(4, RunSaveStatus.InvalidSnapshot)]
        public void SchoolRoomFormatsRoundTripWithoutChangingApartmentRecipes(int version, RunSaveStatus expected)
        {
            var school = ThirdFloor(9514, 3113);
            school.roomFormatVersion = version;
            Assert.AreEqual(expected, store.Save(school).Status);
            if (expected == RunSaveStatus.Saved)
            {
                var restored = store.Load(school.layoutSignature).Snapshot;
                Assert.IsTrue(restored.IsThirdFloor);
                Assert.AreEqual(version, restored.roomFormatVersion);
                Assert.AreEqual(school.currentRoomId, restored.currentRoomId);
                Assert.AreEqual(school.checkpointAnchorId, restored.checkpointAnchorId);
                Assert.AreEqual(0, restored.encounterVersion);
                Assert.AreEqual(0, restored.hazardVersion);
            }
            var first = Example(9514);
            var second = SecondFloor(9514, 7219);
            foreach (var legacy in new[] { first, second })
            {
                legacy.roomFormatVersion = version;
                Assert.AreEqual(version <= 1 || version == 3 ? RunSaveStatus.Saved : RunSaveStatus.InvalidSnapshot,
                    store.Save(legacy).Status, legacy.floorId);
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void FirstFloorPackRecipesRoundTripWithoutLeakingIntoFloorTwo(int recipe)
        {
            RunSnapshot first = Example(9514);
            first.encounterVersion = recipe;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(first).Status);
            Assert.AreEqual(recipe, store.Load().Snapshot.encounterVersion);
            RunSnapshot second = SecondFloor(first.seed, 7219);
            second.encounterVersion = recipe;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            first.encounterVersion = 7;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(first).Status);
        }

        [TestCase(0, RunSaveStatus.Saved)]
        [TestCase(1, RunSaveStatus.Saved)]
        [TestCase(7, RunSaveStatus.Saved)]
        [TestCase(8, RunSaveStatus.Saved)]
        [TestCase(9, RunSaveStatus.InvalidSnapshot)]
        public void SecondFloorMinorRecipeDoesNotReplaceOldSecondFloorSaves(int recipe, RunSaveStatus result)
        {
            RunSnapshot second = SecondFloor(9514, 7219);
            second.encounterVersion = recipe;
            if (recipe == 8)
            {
                second.player.balanceRevision = 1;
                second.player.maxHealth = 3f;
                second.player.health = Math.Min(3f, second.player.health);
            }
            Assert.AreEqual(result, store.Save(second).Status);
            if (result == RunSaveStatus.Saved)
                Assert.AreEqual(recipe, store.Load().Snapshot.encounterVersion);
        }

        [Test]
        public void OptionalHistoryRemainsAbsentAfterUnityRoundTrip()
        {
            RunSnapshot run = Example(9515);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(run).Status);
            Assert.IsNull(store.Load().Snapshot.history);
        }

        [Test]
        public void MalformedNonemptyHistoryIsRejected()
        {
            RunSnapshot run = Example(9516);
            run.history = new RunReport { damageTaken = 1f };
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.PrimaryPath, UnityEngine.JsonUtility.ToJson(run));
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Load().Status);
        }

        [Test]
        public void PresentHistoryIsPreserved()
        {
            RunSnapshot run = Example(9517);
            run.history = new RunReport
            {
                id = Guid.NewGuid().ToString("N"),
                startedUtcTicks = DateTime.UtcNow.Ticks,
                seed = run.seed,
                seconds = 100f,
                damageTaken = 1f
            };
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(run).Status);
            var journal = store.Load().Snapshot.history;
            Assert.AreEqual(run.history.id, journal.id);
            Assert.AreEqual(1f, journal.damageTaken);
        }

        [Test]
        public void FloorTwoKeepsRootSeedCountersAndExitMarkerAsRecoveryBackup()
        {
            RunSnapshot handoff = Example(0);
            handoff.advanceToSecondFloor = true;
            handoff.handoffCombatClears = 1;
            handoff.boss.rewardClaimed = false; // Taking the boss reward is optional.
            handoff.history = Journal(handoff.seed);
            handoff.history.bossDefeated = true;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(handoff).Status);
            Assert.IsTrue(store.Load().Snapshot.advanceToSecondFloor);
            Assert.AreEqual(1, store.Load().Snapshot.handoffCombatClears);

            RunSnapshot second = SecondFloor(handoff.seed, 7219);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(second).Status);
            RunSnapshot read = store.Load().Snapshot;
            Assert.IsTrue(read.IsSecondFloor);
            Assert.IsFalse(read.advanceToSecondFloor);
            Assert.AreEqual(7219, read.seed);
            Assert.AreEqual(0, read.RootSeed, "The signed root seed needs no special sentinel.");
            Assert.AreEqual(read.RootSeed, read.history.seed);
            Assert.AreEqual(read.player.health, handoff.player.health);
            CollectionAssert.AreEqual(handoff.player.itemIds, read.player.itemIds);
            Assert.AreEqual(2, read.history.priorFloorVisited);
            Assert.AreEqual(1, read.history.priorFloorCleared);
            Assert.AreEqual(1, read.history.priorFloorCombatClears);

            RunReport clone = read.history.Clone();
            clone.completedFloorIds[0] = "changed";
            CollectionAssert.AreEqual(new[] { RunSnapshot.ChildhoodFirstFloor }, read.history.completedFloorIds);

            File.WriteAllText(store.PrimaryPath, "{");
            RunSaveResult recovered = store.Load();
            Assert.AreEqual(RunSaveStatus.RecoveredBackup, recovered.Status);
            Assert.IsFalse(recovered.Snapshot.IsSecondFloor);
            Assert.IsTrue(recovered.Snapshot.advanceToSecondFloor);
        }

        [Test]
        public void CampaignEnvelopeRejectsImproperFloorTwoOrHandoff()
        {
            RunSnapshot second = SecondFloor(-331, 7788);
            second.history.seed = second.seed;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.history.seed = second.campaignSeed;
            second.history.priorFloorCombatClears = second.history.priorFloorCleared + 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.history.priorFloorCombatClears = second.history.priorFloorCleared;
            second.history.completedFloorIds = Array.Empty<string>();
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.history.completedFloorIds = new[] { RunSnapshot.ChildhoodFirstFloor };
            second.advanceToSecondFloor = true;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);

            RunSnapshot handoff = Example(-331);
            handoff.advanceToSecondFloor = true;
            handoff.history = Journal(handoff.seed);
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(handoff).Status,
                "The floor-I boss was not recorded as defeated.");
            handoff.history.bossDefeated = true;
            handoff.handoffCombatClears = handoff.history.cleared + 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(handoff).Status);
            handoff.handoffCombatClears = 0;
            handoff.history.practice = true;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(handoff).Status);
        }

        [TestCase(0, RunDifficulty.Normal, 0)]
        [TestCase(-214321, RunDifficulty.Hard, 1)]
        public void SchoolHandoffKeepsTheWholeRunAndRecoversOnce(int rootSeed, RunDifficulty difficulty, int revision)
        {
            RunSnapshot handoff = SecondFloor(rootSeed, 9211);
            handoff.advanceToThirdFloor = true;
            handoff.handoffCombatClears = 2;
            handoff.history.visited = 7;
            handoff.history.cleared = 5;
            handoff.history.bossDefeated = true;
            handoff.boss.rewardClaimed = false;
            handoff.player.activeItemId = "dead_pixels";
            handoff.player.activeCharges = 2;
            handoff.player.coins = 11;
            handoff.difficulty = handoff.history.difficulty = difficulty;
            handoff.difficultyRevision = handoff.history.difficultyRevision = revision;
            handoff.hardRewardUnlock = handoff.history.hardRewardUnlock = difficulty == RunDifficulty.Hard;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(handoff).Status);
            Assert.AreEqual(2, store.Load().Snapshot.PendingFloorIndex);

            RunSnapshot school = ThirdFloor(rootSeed, 15784);
            school.player = handoff.player;
            school.difficulty = school.history.difficulty = difficulty;
            school.difficultyRevision = school.history.difficultyRevision = revision;
            school.hardRewardUnlock = school.history.hardRewardUnlock = difficulty == RunDifficulty.Hard;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(school).Status);
            RunSnapshot saved = store.Load().Snapshot;
            Assert.IsTrue(saved.IsThirdFloor);
            Assert.IsFalse(saved.IsSecondFloor);
            Assert.IsFalse(saved.HasFloorHandoff);
            Assert.AreEqual(2, saved.FloorIndex);
            Assert.AreEqual(2, saved.PendingFloorIndex);
            Assert.AreEqual(rootSeed, saved.RootSeed);
            Assert.AreEqual(15784, saved.seed);
            Assert.AreEqual(difficulty, saved.difficulty);
            Assert.AreEqual(handoff.player.health, saved.player.health);
            Assert.AreEqual(handoff.player.maxHealth, saved.player.maxHealth);
            Assert.AreEqual(11, saved.player.coins);
            Assert.AreEqual("dead_pixels", saved.player.activeItemId);
            Assert.AreEqual(2, saved.player.activeCharges);
            CollectionAssert.AreEqual(handoff.player.itemIds, saved.player.itemIds);
            CollectionAssert.AreEqual(handoff.player.spentGiftIds, saved.player.spentGiftIds);
            Assert.AreEqual(-.16f, saved.player.statExchanges[0].deltas[0].ratioDelta);
            Assert.AreEqual(7, saved.history.priorFloorVisited);
            Assert.AreEqual(5, saved.history.priorFloorCleared);
            Assert.AreEqual(3, saved.history.priorFloorCombatClears);

            File.WriteAllText(store.PrimaryPath, "{");
            RunSaveResult recovered = store.Load();
            Assert.AreEqual(RunSaveStatus.RecoveredBackup, recovered.Status);
            Assert.IsTrue(recovered.Snapshot.IsSecondFloor);
            Assert.IsTrue(recovered.Snapshot.advanceToThirdFloor);
            Assert.AreEqual(2, recovered.Snapshot.handoffCombatClears);
            Assert.AreEqual(1, recovered.Snapshot.history.priorFloorCombatClears);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(school).Status);
            Assert.AreEqual(3, store.Load().Snapshot.history.priorFloorCombatClears);
        }

        [Test]
        public void SchoolRejectsAmbiguousMarkersWrongSourceAndIncorrectFloorOrder()
        {
            var school = ThirdFloor(1981, 371);
            school.advanceToThirdFloor = true;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(school).Status);
            school.advanceToThirdFloor = false;
            school.history.completedFloorIds = new[] { RunSnapshot.ChildhoodSecondFloor, RunSnapshot.ChildhoodFirstFloor };
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(school).Status);
            school.history.completedFloorIds = new[] { RunSnapshot.ChildhoodFirstFloor, RunSnapshot.ChildhoodSecondFloor };
            school.history.floorIndex = 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(school).Status);
            school.history.floorIndex = 2;
            school.hazardVersion = 1; // SCHOOL cannot load CHILDHOOD II content state.
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(school).Status);
            school.hazardVersion = 0;
            school.challengeId = school.history.challengeId = "glass-child";
            school.challengeRevision = school.history.challengeRevision = 1;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(school).Status);

            var first = Example(1981);
            first.advanceToThirdFloor = true;
            first.history = Journal(first.seed);
            first.history.bossDefeated = true;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(first).Status);

            var second = SecondFloor(1981, 6811);
            second.advanceToSecondFloor = second.advanceToThirdFloor = true;
            second.history.bossDefeated = true;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.advanceToSecondFloor = false;
            second.handoffCombatClears = 1; // All cleared rooms so far came from I.
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.history.cleared++;
            second.history.bossDefeated = false;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
            second.history.bossDefeated = true;
            second.boss.status = SavedBossStatus.NotEncountered;
            second.boss.rewardClaimed = false;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(second).Status);
        }

        [Test]
        public void LegacyFloorTwoDoesNotImplicitlyArmSchoolHandoff()
        {
            var second = SecondFloor(761, 31213);
            string json = UnityEngine.JsonUtility.ToJson(second).Replace("\"advanceToThirdFloor\":false,", "");
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.PrimaryPath, json);
            RunSaveResult result = store.Load();
            Assert.AreEqual(RunSaveStatus.Loaded, result.Status);
            Assert.IsTrue(result.Snapshot.IsSecondFloor);
            Assert.IsFalse(result.Snapshot.HasFloorHandoff);
            Assert.AreEqual(1, result.Snapshot.PendingFloorIndex);
        }

        [Test]
        public void LegacyFloorOneJournalLoadsWithoutCampaignFields()
        {
            RunSnapshot run = Example(-1159);
            run.history = Journal(run.seed);
            string json = UnityEngine.JsonUtility.ToJson(run);
            foreach (string field in new[] { "campaignSeed", "advanceToSecondFloor", "advanceToThirdFloor", "handoffCombatClears",
                         "floorIndex", "priorFloorVisited", "priorFloorCleared", "priorFloorCombatClears", "completedFloorIds" })
                json = System.Text.RegularExpressions.Regex.Replace(json,
                    $"\"{field}\":(?:-?\\d+|true|false|\\[\\]),", "");
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.PrimaryPath, json);
            RunSaveResult result = store.Load();
            Assert.AreEqual(RunSaveStatus.Loaded, result.Status);
            Assert.IsFalse(result.Snapshot.advanceToSecondFloor);
            Assert.AreEqual(run.seed, result.Snapshot.RootSeed);
            Assert.AreEqual(0, result.Snapshot.history.floorIndex);
        }

        private static RunReport Journal(int seed) => new RunReport
        {
            id = "954475ebab88419e909f2d2a23b6e4cc",
            startedUtcTicks = 630822816000000000L,
            seed = seed,
            seconds = 100f,
            visited = 2,
            cleared = 1
        };

        private static RunSnapshot SecondFloor(int rootSeed, int floorSeed)
        {
            RunSnapshot run = Example(floorSeed);
            run.floorId = RunSnapshot.ChildhoodSecondFloor;
            run.campaignSeed = rootSeed;
            run.layoutSignature = LayoutSignature.Compute(run.floorId, Identity());
            run.history = Journal(rootSeed);
            run.history.floorIndex = 1;
            run.history.priorFloorVisited = 2;
            run.history.priorFloorCleared = 1;
            run.history.priorFloorCombatClears = 1;
            run.history.visited = 3;
            run.history.completedFloorIds = new[] { RunSnapshot.ChildhoodFirstFloor };
            return run;
        }

        private static RunSnapshot ThirdFloor(int rootSeed, int floorSeed)
        {
            RunSnapshot run = Example(floorSeed);
            run.floorId = RunSnapshot.SchoolFirstFloor;
            run.campaignSeed = rootSeed;
            run.layoutSignature = LayoutSignature.Compute(run.floorId, Identity());
            run.history = Journal(rootSeed);
            run.history.floorIndex = 2;
            run.history.priorFloorVisited = 7;
            run.history.priorFloorCleared = 5;
            run.history.priorFloorCombatClears = 3;
            run.history.visited = 8;
            run.history.cleared = 5;
            run.history.completedFloorIds = new[] { RunSnapshot.ChildhoodFirstFloor, RunSnapshot.ChildhoodSecondFloor };
            return run;
        }

        [Test]
        public void RoundTripPreservesAllState()
        {
            RunSnapshot expected = Example(9515);
            Assert.AreEqual(RunSaveStatus.NotFound, store.Load().Status);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(expected).Status);
            RunSaveResult actual = store.Load(expected.layoutSignature);
            Assert.AreEqual(RunSaveStatus.Loaded, actual.Status);
            RunSnapshot got = actual.Snapshot;
            Assert.AreEqual(expected.schemaVersion, got.schemaVersion);
            Assert.AreEqual(expected.floorId, got.floorId);
            Assert.AreEqual(expected.seed, got.seed);
            Assert.AreEqual(expected.layoutSignature, got.layoutSignature);
            Assert.AreEqual(expected.currentRoomId, got.currentRoomId);
            Assert.AreEqual(expected.checkpointAnchorId, got.checkpointAnchorId);
            Assert.AreEqual(expected.elapsedSeconds, got.elapsedSeconds);
            Assert.AreEqual(expected.rooms[1].status, got.rooms[1].status);
            Assert.AreEqual(expected.rooms[1].flags, got.rooms[1].flags);
            Assert.AreEqual(expected.rooms[1].actions[0].actionId, got.rooms[1].actions[0].actionId);
            Assert.AreEqual(expected.rooms[1].actions[0].flags, got.rooms[1].actions[0].flags);
            Assert.AreEqual(expected.rooms[1].grantedRewardIds[0], got.rooms[1].grantedRewardIds[0]);
            Assert.AreEqual(expected.rooms[1].destroyedBreakableIds[0], got.rooms[1].destroyedBreakableIds[0]);
            Assert.AreEqual(expected.player.health, got.player.health);
            Assert.AreEqual(expected.player.maxHealth, got.player.maxHealth);
            Assert.AreEqual(2, got.player.itemIds.Length);
            Assert.AreEqual("gift-spent", got.player.spentGiftIds[0]);
            Assert.AreEqual("pact-a", got.player.statExchanges[0].exchangeId);
            Assert.AreEqual("fireRate", got.player.statExchanges[0].deltas[0].statId);
            Assert.AreEqual(-.16f, got.player.statExchanges[0].deltas[0].ratioDelta);
            Assert.AreEqual(expected.boss.bossId, got.boss.bossId);
            Assert.AreEqual(SavedBossStatus.Defeated, got.boss.status);
            Assert.AreEqual(true, got.boss.rewardClaimed);
        }

        [Test]
        public void TruncatedPrimaryFallsBackAndLaterWritePreservesValidBackup()
        {
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(Example(11)).Status);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(Example(12)).Status);
            File.WriteAllText(store.PrimaryPath, "{\"schema");
            Assert.AreEqual(RunSaveStatus.RecoveredBackup, store.Load().Status);
            Assert.AreEqual(11, store.Load().Snapshot.seed);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(Example(13)).Status);
            Assert.AreEqual(13, store.Load().Snapshot.seed);
            File.WriteAllBytes(store.PrimaryPath, new byte[] { 0xff, 0x00, 0xfe });
            Assert.AreEqual(RunSaveStatus.RecoveredBackup, store.Load().Status);
            Assert.AreEqual(11, store.Load().Snapshot.seed);
        }

        [Test]
        public void NewerVersionOrMismatchedLayoutDoesNotSilentlyRestoreDifferentRun()
        {
            store.Save(Example(21));
            store.Save(Example(22));
            var different = LayoutSignature.Compute("other", new[]
            {
                new LayoutRoomIdentity { roomId = "bedroom", templateId = "bedroom-a" }
            });
            Assert.AreEqual(RunSaveStatus.LayoutMismatch, store.Load(different).Status);
            File.WriteAllText(store.PrimaryPath, "{\"schemaVersion\":99}");
            Assert.AreEqual(RunSaveStatus.UnsupportedVersion, store.Load().Status);
            Assert.AreEqual(RunSaveStatus.UnsupportedVersion, store.Save(Example(23)).Status);
        }

        [Test]
        public void ClearCannotResurrectBackup_AndFreshRunCanSave()
        {
            store.Save(Example(31));
            store.Save(Example(32));
            byte[] residualBackup = File.ReadAllBytes(store.BackupPath);
            Assert.AreEqual(RunSaveStatus.Cleared, store.Clear().Status);
            Assert.AreEqual(false, File.Exists(store.PrimaryPath));
            Assert.AreEqual(false, File.Exists(store.BackupPath));
            // Simulate a surviving pre-clear file after the marker was committed.
            File.WriteAllBytes(store.BackupPath, residualBackup);
            Assert.AreEqual(RunSaveStatus.NotFound, store.Load().Status);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(Example(33)).Status);
            Assert.AreEqual(RunSaveStatus.Loaded, store.Load().Status);
            Assert.AreEqual(33, store.Load().Snapshot.seed);
            Assert.AreEqual(false, File.Exists(store.BackupPath));
            Assert.AreEqual(false, File.Exists(store.ClearedPath));
        }

        [Test]
        public void MalformedCheckpointIsRejectedWithoutReplacingPrimary()
        {
            store.Save(Example(41));
            RunSnapshot invalid = Example(42);
            invalid.currentRoomId = "not-in-layout";
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(invalid).Status);
            invalid.currentRoomId = invalid.rooms[1].roomId;
            invalid.player.health = float.NaN;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(invalid).Status);
            invalid.player.health = 3;
            invalid.rooms[1].destroyedBreakableIds = new[] { "ab", "ab" };
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(invalid).Status);
            Assert.AreEqual(41, store.Load().Snapshot.seed);
        }

        [Test]
        public void RestoresExactRewardVisibilityAndEligibleBossPool()
        {
            RunSnapshot expected = Example(62);
            expected.tookDamage = true;
            RoomSnapshot room = expected.rooms[1];
            room.rewards = new[]
            {
                new RoomRewardSnapshot { slotId = "primary", itemId = "mic", taken = true },
                new RoomRewardSnapshot { slotId = "bonus", itemId = "feedback", visible = true }
            };
            expected.boss.templateId = "no-signal-arena";
            expected.boss.eligibleTemplateIds = new[] { "dinner-arena", "no-signal-arena" };
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(expected).Status);
            RunSnapshot actual = store.Load().Snapshot;
            Assert.AreEqual(true, actual.tookDamage);
            Assert.AreEqual("no-signal-arena", actual.boss.templateId);
            Assert.AreEqual("dinner-arena", actual.boss.eligibleTemplateIds[0]);
            Assert.AreEqual(true, actual.rooms[1].rewards[0].taken);
            Assert.AreEqual(false, actual.rooms[1].rewards[0].visible);
            Assert.AreEqual("feedback", actual.rooms[1].rewards[1].itemId);
            Assert.AreEqual(true, actual.rooms[1].rewards[1].visible);
            room.rewards[0].visible = true;
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(expected).Status);
        }

        [Test]
        public void SignatureIsIndependentOfEnumerationOrderButChangesOnLayoutDrift()
        {
            LayoutRoomIdentity[] layout = Identity();
            string ordered = LayoutSignature.Compute("childhood-i", layout);
            Array.Reverse(layout);
            Assert.AreEqual(ordered, LayoutSignature.Compute("childhood-i", layout));
            layout[0].contentSeed++;
            Assert.AreNotEqual(ordered, LayoutSignature.Compute("childhood-i", layout));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConfirmedReplacementPreservesUnreadablePrimaryAndBackupByteForByte(bool futureVersion)
        {
            store.Save(Example(601));
            store.Save(Example(602));
            byte[] primary = futureVersion ? System.Text.Encoding.UTF8.GetBytes("{\"schemaVersion\":99}") :
                new byte[] { 0xff, 0x03, 0x00, 0xe7 };
            File.WriteAllBytes(store.PrimaryPath, primary);
            byte[] backup = File.ReadAllBytes(store.BackupPath);
            Assert.AreEqual(futureVersion ? RunSaveStatus.UnsupportedVersion : RunSaveStatus.RecoveredBackup,
                store.Load().Status);

            Assert.AreEqual(RunSaveStatus.Cleared, store.PrepareNewRun().Status);
            Assert.AreEqual(RunSaveStatus.NotFound, store.Load().Status);
            string recovery = Directory.GetDirectories(Path.Combine(directory, "RunRecovery"))[0];
            CollectionAssert.AreEqual(primary, File.ReadAllBytes(Path.Combine(recovery, Path.GetFileName(store.PrimaryPath))));
            CollectionAssert.AreEqual(backup, File.ReadAllBytes(Path.Combine(recovery, Path.GetFileName(store.BackupPath))));

            Assert.AreEqual(RunSaveStatus.Saved, store.Save(Example(603)).Status);
            Assert.AreEqual(603, store.Load().Snapshot.seed);
        }

        [Test]
        public void BlockedRecoveryFolderLeavesBothLiveFilesUntouched()
        {
            store.Save(Example(610));
            store.Save(Example(611));
            File.WriteAllText(store.PrimaryPath, "{\"schema");
            string backup = File.ReadAllText(store.BackupPath);
            File.WriteAllText(Path.Combine(directory, "RunRecovery"), "blocks directory creation");
            Assert.AreEqual(RunSaveStatus.StorageError, store.PrepareNewRun().Status);
            Assert.AreEqual("{\"schema", File.ReadAllText(store.PrimaryPath));
            Assert.AreEqual(backup, File.ReadAllText(store.BackupPath));
            Assert.IsFalse(File.Exists(store.ClearedPath));
            Assert.AreEqual(610, store.Load().Snapshot.seed);
        }

        [Test]
        public void RepeatedSaveContinueAndNewRunLeaveOnlyTheLatestTwoFiles()
        {
            for (int run = 0; run < 16; run++)
            {
                Assert.AreEqual(RunSaveStatus.Cleared, store.PrepareNewRun().Status);
                Assert.AreEqual(RunSaveStatus.NotFound, store.Load().Status);
                for (int checkpoint = 0; checkpoint < 32; checkpoint++)
                {
                    RunSnapshot snapshot = Example(run * 100 + 1);
                    snapshot.elapsedSeconds += checkpoint * 5f;
                    snapshot.player.coins = checkpoint % (PlayerSnapshot.CoinLimit + 1);
                    snapshot.player.activeItemId = "broken-megaphone";
                    snapshot.player.activeCharges = checkpoint % 4;
                    Assert.AreEqual(RunSaveStatus.Saved, store.Save(snapshot).Status);
                    var reopened = new RunSaveStore(directory);
                    var result = reopened.Load(snapshot.layoutSignature);
                    Assert.AreEqual(RunSaveStatus.Loaded, result.Status);
                    Assert.AreEqual(snapshot.seed, result.Snapshot.seed);
                    Assert.AreEqual(snapshot.elapsedSeconds, result.Snapshot.elapsedSeconds);
                    Assert.AreEqual(snapshot.player.coins, result.Snapshot.player.coins);
                    Assert.AreEqual(snapshot.player.activeItemId, result.Snapshot.player.activeItemId);
                    Assert.AreEqual(snapshot.player.activeCharges, result.Snapshot.player.activeCharges);
                }
                Assert.That(Directory.GetFiles(directory), Is.EquivalentTo(new[] { store.PrimaryPath, store.BackupPath }));
            }
        }

        private static LayoutRoomIdentity[] Identity() => new[]
        {
            new LayoutRoomIdentity { roomId = "bedroom", templateId = "bedroom-a", roomKind = 1, exits = 2 },
            new LayoutRoomIdentity { roomId = "workshop", templateId = "workshop-green", cellX = 1,
                roomKind = 7, exits = 8, contentSeed = 415 }
        };

        private static RunSnapshot Example(int seed) => new RunSnapshot
        {
            floorId = "childhood-i", seed = seed, currentRoomId = "workshop", checkpointAnchorId = "west-entry",
            layoutSignature = LayoutSignature.Compute("childhood-i", Identity()),
            elapsedSeconds = 146.5f,
            rooms = new[]
            {
                new RoomSnapshot { roomId = "bedroom", status = SavedRoomStatus.Visited },
                new RoomSnapshot { roomId = "workshop", status = SavedRoomStatus.Cleared,
                    flags = RoomActionFlags.ChallengeWon | RoomActionFlags.RewardTaken,
                    actions = new[] { new RoomActionSnapshot { actionId = "clerk", flags = RoomActionFlags.CostPaid } },
                    grantedRewardIds = new[] { "workshop-prize" },
                    destroyedBreakableIds = new[] { "red-vase" } }
            },
            player = new PlayerSnapshot { health = 3.5f, maxHealth = 6, itemIds = new[] { "mic", "mic" },
                spentGiftIds = new[] { "gift-spent" },
                statExchanges = new[] { new SavedStatExchange { exchangeId = "pact-a",
                    deltas = new[] { new SavedStatDelta { statId = "fireRate", ratioDelta = -.16f } } } } },
            boss = new BossSnapshot { bossId = "no-signal", status = SavedBossStatus.Defeated, rewardClaimed = true }
        };
    }
}
