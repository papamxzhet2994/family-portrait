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
