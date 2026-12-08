using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using FamilyPortrait.Progression;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class ProfileFileStoreTests
    {
        private string directory;
        private ProfileFileStore store;
        private const string OldProfile = "1|item:chorus|defeated:big_mouth|runs:4";
        private const string NewProfile = "1|item:chorus|defeated:big_mouth|runs:5";
        private const string Future = "2|new-format";

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "FP-profile-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            // The store treats JSON as opaque; runtime supplies the Unity JSON validator.
            store = new ProfileFileStore(directory, 1, body =>
                body == null || body.Length < 3 || body[1] != '|' || !char.IsDigit(body[0])
                    ? 0 : body[0] - '0');
        }

        [TearDown]
        public void TearDown() => Directory.Delete(directory, recursive: true);

        [Test]
        public void LegacyBackupIsCopiedAndSubsequentLoadsIgnorePrefs()
        {
            var first = store.LoadOrMigrate(() => "broken", () => OldProfile);
            Assert.That(first, Is.EqualTo((OldProfile, true, false)));
            Assert.That(File.ReadAllText(store.PrimaryPath), Is.EqualTo(OldProfile));
            Assert.That(store.TryWrite(NewProfile), Is.True);
            Assert.That(store.LoadOrMigrate(() => throw new AssertionException("Legacy read after migration"),
                () => throw new AssertionException("Legacy backup read after migration")).Json, Is.EqualTo(NewProfile));
        }

        [Test]
        public void CorruptPrimaryRecoversWithoutDiscardingTheGoodBackup()
        {
            Assert.That(store.TryWrite(OldProfile), Is.True);
            Assert.That(store.TryWrite(NewProfile), Is.True);
            File.WriteAllBytes(store.PrimaryPath, new byte[] { 0xff, 0xff });
            Assert.That(store.Load(), Is.EqualTo((OldProfile, true, false)));
            Assert.That(store.TryWrite(NewProfile), Is.True);
            Assert.That(File.ReadAllText(store.PrimaryPath), Is.EqualTo(NewProfile));
            Assert.That(File.ReadAllText(store.BackupPath), Is.EqualTo(OldProfile));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FutureSnapshotIsNeverOverwritten(bool futureInPrimary)
        {
            string protectedPath = futureInPrimary ? store.PrimaryPath : store.BackupPath;
            File.WriteAllText(protectedPath, Future);
            File.WriteAllText(futureInPrimary ? store.BackupPath : store.PrimaryPath, OldProfile);
            Assert.That(store.Load(), Is.EqualTo((OldProfile, false, false)));
            Assert.That(store.TryWrite(NewProfile), Is.False);
            Assert.That(File.ReadAllText(protectedPath), Is.EqualTo(Future));
        }

        [Test]
        public void DamagedFilesStayUntouchedEvenWithLegacyFallback()
        {
            File.WriteAllText(store.PrimaryPath, "bad body");
            File.WriteAllText(store.BackupPath, "bad backup");
            Assert.That(store.LoadOrMigrate(() => OldProfile, () => ""), Is.EqualTo((OldProfile, false, false)));
            Assert.That(store.TryWrite(NewProfile), Is.False);
            Assert.That(File.ReadAllText(store.PrimaryPath), Is.EqualTo("bad body"));
            Assert.That(File.ReadAllText(store.BackupPath), Is.EqualTo("bad backup"));
        }

        [Test]
        public void ForeignLegacyVersionDoesNotCreateAnEmptyProfile()
        {
            Assert.That(store.LoadOrMigrate(() => Future, () => OldProfile), Is.EqualTo((OldProfile, false, false)));
            Assert.That(File.Exists(store.PrimaryPath), Is.False);
        }

        [Test]
        public void MigratesRealAlbumWithUnlocksAndLifetimeStatistics()
        {
            var profile = Type.GetType("FamilyPortrait.Progression.ProfileProgress, Assembly-CSharp", true);
            var validator = profile.GetMethod("ReadVersion", BindingFlags.Static | BindingFlags.NonPublic);
            var read = (Func<string, int>)validator.CreateDelegate(typeof(Func<string, int>));
            var slot = new ProfileFileStore(directory, ProgressBook.FormatVersion, read);
            const string legacy = "{\"version\":1,\"facts\":[\"defeated:big_mouth\",\"memory:shared-music\",\"item:chorus\"]," +
                "\"statistics\":{\"started\":4,\"activeSeconds\":185.5}}";
            var loaded = slot.LoadOrMigrate(() => "broken", () => legacy);
            Assert.That(loaded, Is.EqualTo((legacy, true, false)));
            Assert.That(File.ReadAllText(slot.PrimaryPath), Is.EqualTo(legacy));
            var document = JsonUtility.FromJson(File.ReadAllText(slot.PrimaryPath),
                profile.GetNestedType("Document", BindingFlags.NonPublic));
            var facts = (string[])document.GetType().GetField("facts").GetValue(document);
            var book = new ProgressBook(facts);
            Assert.That(book.Awarded("big_mouth"), Is.True);
            Assert.That(book.Has("memory", "shared-music"), Is.True);
            Assert.That(book.Has("item", "chorus"), Is.True);
            var ledger = document.GetType().GetField("statistics").GetValue(document);
            Assert.That(ledger.GetType().GetField("started").GetValue(ledger), Is.EqualTo(4));
            Assert.That(ledger.GetType().GetField("activeSeconds").GetValue(ledger), Is.EqualTo(185.5d));
        }

        [Test]
        public void CheckpointFilesAreNeverTouched()
        {
            string run = Path.Combine(directory, "childhood-i-run.json");
            File.WriteAllText(run, "run data");
            Assert.That(store.TryWrite(NewProfile), Is.True);
            File.Delete(run);
            Assert.That(store.Load().Json, Is.EqualTo(NewProfile));
            File.WriteAllText(run, "another run");
            Assert.That(store.TryWrite(OldProfile), Is.True);
            Assert.That(File.ReadAllText(run), Is.EqualTo("another run"));
        }
    }
}
