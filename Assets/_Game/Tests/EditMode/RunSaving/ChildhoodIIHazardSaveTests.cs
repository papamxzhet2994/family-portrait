using System;
using System.IO;
using System.Text.RegularExpressions;
using FamilyPortrait.Saving;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIHazardSaveTests
    {
        private string directory;
        private RunSaveStore store;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "fp-hazards-" + Guid.NewGuid().ToString("N"));
            store = new RunSaveStore(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void ClearedRoomRoundTripsSpentPropsAndPartialDurability()
        {
            RunSnapshot expected = ExampleSecondFloor();
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(expected).Status);
            var result = store.Load(expected.layoutSignature);
            Assert.AreEqual(RunSaveStatus.Loaded, result.Status);
            Assert.AreEqual(1, result.Snapshot.hazardVersion);
            RoomSnapshot room = result.Snapshot.rooms[1];
            Assert.AreEqual(SavedRoomStatus.Cleared, room.status);
            Assert.AreEqual(2, room.hazards.Length);
            Assert.AreEqual("mirror-0", room.hazards[0].hazardId);
            Assert.AreEqual(true, room.hazards[0].spent);
            Assert.AreEqual(0f, room.hazards[0].remainingHealth);
            Assert.AreEqual("furniture-1", room.hazards[1].hazardId);
            Assert.AreEqual(false, room.hazards[1].spent);
            Assert.AreEqual(2.25f, room.hazards[1].remainingHealth);
            Assert.AreEqual(0, room.destroyedBreakableIds.Length);
            Assert.AreEqual(0, result.Snapshot.rooms[0].hazards.Length);
        }

        [Test]
        public void LegacyFloorTwoWithoutHazardFieldsRetainsTheOriginalRules()
        {
            RunSnapshot old = ExampleSecondFloor(0);
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(old).Status);
            string json = File.ReadAllText(store.PrimaryPath);
            json = StripEmptyField(StripEmptyField(json, "hazardVersion", "0"), "hazards", @"\[\]");
            File.WriteAllText(store.PrimaryPath, json);
            var result = store.Load(old.layoutSignature);
            Assert.AreEqual(RunSaveStatus.Loaded, result.Status);
            Assert.AreEqual(true, result.Snapshot.IsSecondFloor);
            Assert.AreEqual(0, result.Snapshot.hazardVersion);
            Assert.AreEqual(0, result.Snapshot.rooms[1].hazards?.Length ?? 0);
            Assert.AreEqual(old.campaignSeed, result.Snapshot.RootSeed);
        }

        [Test]
        public void InvalidHazardStateNeverReplacesThePreviousCheckpoint()
        {
            RunSnapshot valid = ExampleSecondFloor();
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(valid).Status);

            Reject(run => run.hazardVersion = -1);
            Reject(run => run.hazardVersion = 2);
            Reject(run => run.hazardVersion = 0);
            Reject(run => run.rooms[1].status = SavedRoomStatus.Visited);
            Reject(run => run.rooms[1].status = SavedRoomStatus.Unvisited);
            Reject(run => run.rooms[1].hazards[1].hazardId = run.rooms[1].hazards[0].hazardId);
            Reject(run => run.rooms[1].hazards[1].hazardId = "\n");
            Reject(run => run.rooms[1].hazards[1] = null);
            Reject(run => run.rooms[1].hazards = null);
            Reject(run => run.rooms[1].hazards[1].remainingHealth = -.01f);
            Reject(run => run.rooms[1].hazards[1].remainingHealth = float.NaN);
            Reject(run => run.rooms[1].hazards[1].remainingHealth = float.PositiveInfinity);
            Reject(run => run.rooms[1].hazards[1].remainingHealth = 32.01f);
            Reject(run => run.rooms[1].hazards[0].remainingHealth = 1f);
            Reject(run =>
            {
                var tooMany = new RoomHazardSnapshot[9];
                for (int i = 0; i < tooMany.Length; i++)
                    tooMany[i] = new RoomHazardSnapshot { hazardId = "oversized-" + i };
                run.rooms[1].hazards = tooMany;
            });
            Reject(run =>
            {
                run.floorId = RunSnapshot.ChildhoodFirstFloor;
                run.campaignSeed = 0;
                run.history = null;
                run.rooms[1].hazards = Array.Empty<RoomHazardSnapshot>();
            });
            Assert.AreEqual(6911, store.Load().Snapshot.seed);
            Assert.AreEqual(2.25f, store.Load().Snapshot.rooms[1].hazards[1].remainingHealth);
        }

        [Test]
        public void CorruptPrimaryRecoversThePreviousHazardSnapshot()
        {
            RunSnapshot previous = ExampleSecondFloor();
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(previous).Status);
            RunSnapshot next = ExampleSecondFloor();
            next.rooms[1].hazards[1].remainingHealth = .5f;
            Assert.AreEqual(RunSaveStatus.Saved, store.Save(next).Status);
            File.WriteAllText(store.PrimaryPath, "{");
            var result = store.Load(previous.layoutSignature);
            Assert.AreEqual(RunSaveStatus.RecoveredBackup, result.Status);
            Assert.AreEqual(true, result.Snapshot.rooms[1].hazards[0].spent);
            Assert.AreEqual(2.25f, result.Snapshot.rooms[1].hazards[1].remainingHealth);
        }

        private void Reject(Action<RunSnapshot> damage)
        {
            RunSnapshot run = ExampleSecondFloor();
            damage(run);
            Assert.AreEqual(RunSaveStatus.InvalidSnapshot, store.Save(run).Status);
        }

        private static string StripEmptyField(string json, string field, string pattern)
        {
            string entry = "\"" + Regex.Escape(field) + "\"" + @"\s*:\s*" + pattern;
            json = Regex.Replace(json, entry + @"\s*,\s*", "");
            return Regex.Replace(json, @",\s*" + entry + @"(?=\s*[}\]])", "");
        }

        private static RunSnapshot ExampleSecondFloor(int version = 1) => new()
        {
            floorId = RunSnapshot.ChildhoodSecondFloor, seed = 6911, campaignSeed = -19914,
            hazardVersion = version,
            currentRoomId = "entry", layoutSignature = new string('b', 64), elapsedSeconds = 13f,
            rooms = new[]
            {
                new RoomSnapshot { roomId = "entry", status = SavedRoomStatus.Visited },
                new RoomSnapshot
                {
                    roomId = "combat", status = SavedRoomStatus.Cleared,
                    hazards = version == 0 ? Array.Empty<RoomHazardSnapshot>() : new[]
                    {
                        new RoomHazardSnapshot { hazardId = "mirror-0", spent = true },
                        new RoomHazardSnapshot { hazardId = "furniture-1", remainingHealth = 2.25f }
                    }
                }
            },
            player = new PlayerSnapshot { health = 5f, maxHealth = 6f },
            boss = new BossSnapshot { status = SavedBossStatus.NotEncountered },
            history = new RunReport
            {
                id = "044a1322b1724a33a71225a41e7f60aa", startedUtcTicks = 1, seconds = 13f,
                seed = -19914, floorIndex = 1, visited = 3, cleared = 2,
                priorFloorVisited = 1, priorFloorCleared = 1, priorFloorCombatClears = 1,
                completedFloorIds = new[] { RunSnapshot.ChildhoodFirstFloor }
            }
        };
    }
}
