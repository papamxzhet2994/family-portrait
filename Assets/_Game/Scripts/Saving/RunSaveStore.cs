using System;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.Profiling;

namespace FamilyPortrait.Saving
{
    public enum RunSaveStatus
    {
        Saved,
        Loaded,
        RecoveredBackup,
        Cleared,
        NotFound,
        InvalidSnapshot,
        UnsupportedVersion,
        LayoutMismatch,
        StorageError
    }

    public readonly struct RunSaveResult
    {
        public RunSaveStatus Status { get; }
        public RunSnapshot Snapshot { get; }
        public string Detail { get; }

        internal RunSaveResult(RunSaveStatus status, RunSnapshot snapshot = null, string detail = null)
        {
            Status = status;
            Snapshot = snapshot;
            Detail = detail;
        }
    }

    /// <summary>One checkpoint slot. Call only when no encounter, transition or reward choice is in flight.</summary>
    public sealed class RunSaveStore
    {
        private static readonly ProfilerMarker SaveSample = new("FP.Checkpoint.Save");
        private static readonly ProfilerMarker LoadSample = new("FP.Checkpoint.Load");
        private const int MaxBytes = 2 * 1024 * 1024;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly Lazy<string> EmptyHistoryJson = new(() => JsonUtility.ToJson(new RunReport()));
        // All stores in this game process share the lock. Simultaneous game processes are not supported.
        private static readonly object Gate = new object();

        private readonly string directory;
        public string PrimaryPath { get; }
        public string BackupPath { get; }
        public string ClearedPath { get; }

        private const string TestRootKey = "FP_TEST_RUN_CHECKPOINT_ROOT";
        public static bool UsesIsolatedTestRoot => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(TestRootKey));
        public static bool RuntimeEnabled => UsesIsolatedTestRoot ||
            !Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-runTests") < 0;

        private static string ProfileDirectory
        {
            get
            {
                string testRoot = Environment.GetEnvironmentVariable(TestRootKey);
                return !string.IsNullOrEmpty(testRoot) ? testRoot :
                    Path.Combine(Application.persistentDataPath, "FamilyPortrait");
            }
        }

        public static RunSaveStore ForCurrentProfile() => new RunSaveStore(ProfileDirectory);

        public static RunSaveStore ForChallenge(string id)
        {
            if (!SnapshotValidation.IsChallengeId(id))
                throw new ArgumentException("Expected a stable challenge ID.", nameof(id));
            return new RunSaveStore(Path.Combine(ProfileDirectory, "Challenges", id));
        }

        public static RunSaveStore ForDaily(int day)
        {
            if (day < 0 || day > DailyRunRules.LastDay)
                throw new ArgumentOutOfRangeException(nameof(day));
            return new RunSaveStore(Path.Combine(ProfileDirectory, "Daily",
                day.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        // An explicit directory is convenient for profile selection, tests and tooling.
        public RunSaveStore(string directory)
        {
            this.directory = Path.GetFullPath(directory);
            PrimaryPath = Path.Combine(this.directory, "childhood-i-run.json");
            BackupPath = PrimaryPath + ".backup";
            ClearedPath = PrimaryPath + ".cleared";
        }

        public RunSaveResult Save(RunSnapshot snapshot)
        {
            using var sample = SaveSample.Auto();
            if (snapshot != null && snapshot.schemaVersion != RunSnapshot.CurrentSchema)
                return Result(RunSaveStatus.UnsupportedVersion);
            if (!SnapshotValidation.IsValid(snapshot))
                return Result(RunSaveStatus.InvalidSnapshot);

            lock (Gate)
            {
                string temporary = null;
                try
                {
                    byte[] data = Utf8.GetBytes(JsonUtility.ToJson(snapshot));
                    if (data.Length > MaxBytes)
                        return Result(RunSaveStatus.InvalidSnapshot);
                    Directory.CreateDirectory(directory);
                    bool cleared = Exists(ClearedPath);
                    RunSaveResult previous = Read(PrimaryPath);
                    if (previous.Status == RunSaveStatus.UnsupportedVersion && !cleared)
                        return previous;
                    if (previous.Status == RunSaveStatus.StorageError)
                        return previous;

                    temporary = NewTemporaryPath();
                    FlushWrite(temporary, data);
                    // Validate the actual serialized bytes before moving the durable slot.
                    RunSaveResult staged = Read(temporary);
                    if (staged.Status != RunSaveStatus.Loaded)
                        return staged;

                    if (previous.Status == RunSaveStatus.NotFound)
                        File.Move(temporary, PrimaryPath);
                    else
                    {
                        // Never let a corrupt/tombstoned primary overwrite the last good backup.
                        File.Replace(temporary, PrimaryPath,
                            !cleared && previous.Status == RunSaveStatus.Loaded ? BackupPath : null);
                    }

                    if (cleared)
                    {
                        // Do not unhide older checkpoints from before Clear().
                        File.Delete(BackupPath);
                        File.Delete(ClearedPath);
                    }

                    return Result(RunSaveStatus.Saved);
                }
                catch (Exception ex) when (IsStorageFailure(ex))
                {
                    return Result(RunSaveStatus.StorageError, ex.GetType().Name);
                }
                finally
                {
                    TryRemoveTemporary(temporary);
                }
            }
        }

        public RunSaveResult Load(string expectedLayoutSignature = null)
        {
            using var sample = LoadSample.Auto();
            if (expectedLayoutSignature != null && !SnapshotValidation.IsSignature(expectedLayoutSignature))
                return Result(RunSaveStatus.InvalidSnapshot);
            lock (Gate)
            {
                try
                {
                    if (Exists(ClearedPath))
                        return Result(RunSaveStatus.NotFound);

                    RunSaveResult primary = Read(PrimaryPath);
                    if (primary.Status == RunSaveStatus.Loaded)
                        return Match(primary, expectedLayoutSignature);
                    if (primary.Status != RunSaveStatus.InvalidSnapshot && primary.Status != RunSaveStatus.NotFound)
                        return primary;

                    RunSaveResult backup = Read(BackupPath);
                    if (backup.Status == RunSaveStatus.Loaded)
                        return Match(new RunSaveResult(RunSaveStatus.RecoveredBackup, backup.Snapshot),
                            expectedLayoutSignature);

                    return backup.Status == RunSaveStatus.NotFound ? primary : backup;
                }
                catch (Exception ex) when (IsStorageFailure(ex))
                {
                    return Result(RunSaveStatus.StorageError, ex.GetType().Name);
                }
            }
        }

        /// <summary>Called after the user confirms a new run. Keep unreadable bytes available for repair.</summary>
        public RunSaveResult PrepareNewRun()
        {
            lock (Gate)
            {
                RunSaveResult old = Load();
                if (old.Status == RunSaveStatus.StorageError)
                    return old;
                if (NeedsArchive(old.Status))
                {
                    try
                    {
                        string archive = Path.Combine(directory, "RunRecovery",
                            DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture)
                            + "-" + Guid.NewGuid().ToString("N"));
                        Directory.CreateDirectory(archive);
                        Preserve(PrimaryPath, archive);
                        Preserve(BackupPath, archive);
                    }
                    catch (Exception ex) when (IsStorageFailure(ex))
                    {
                        // Do not touch the live slot unless every source was safely copied.
                        return Result(RunSaveStatus.StorageError, ex.GetType().Name);
                    }
                }
                return old.Status == RunSaveStatus.NotFound ? Result(RunSaveStatus.Cleared) : Clear();
            }
        }

        public static bool NeedsArchive(RunSaveStatus status) => status is RunSaveStatus.InvalidSnapshot or
            RunSaveStatus.UnsupportedVersion or RunSaveStatus.LayoutMismatch or RunSaveStatus.RecoveredBackup;

        private static void Preserve(string source, string archive)
        {
            if (!Exists(source))
                return;
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var output = new FileStream(Path.Combine(archive, Path.GetFileName(source)),
                FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output);
                output.Flush(true);
            }
        }

        public RunSaveResult Clear()
        {
            lock (Gate)
            {
                string temporary = null;
                try
                {
                    if (!Directory.Exists(directory))
                        return Result(RunSaveStatus.Cleared);

                    if (!Exists(ClearedPath))
                    {
                        // A durable tombstone prevents recovery even if the process dies between deletes.
                        temporary = NewTemporaryPath();
                        FlushWrite(temporary, new byte[] { 1 });
                        File.Move(temporary, ClearedPath);
                    }

                    File.Delete(BackupPath);
                    File.Delete(PrimaryPath);
                    return Result(RunSaveStatus.Cleared);
                }
                catch (Exception ex) when (IsStorageFailure(ex))
                {
                    return Result(RunSaveStatus.StorageError, ex.GetType().Name);
                }
                finally
                {
                    TryRemoveTemporary(temporary);
                }
            }
        }

        private string NewTemporaryPath() => PrimaryPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

        private static void FlushWrite(string path, byte[] bytes)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static bool Exists(string path)
        {
            try
            {
                return (File.GetAttributes(path) & FileAttributes.Directory) == 0;
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                return false;
            }
        }

        private static void TryRemoveTemporary(string path)
        {
            if (path == null) return;
            try { File.Delete(path); }
            catch (Exception ex) when (IsStorageFailure(ex)) { /* Never mask the original status. */ }
        }

        // Unity JsonUtility is used for the DTO, not for serializing live scene components/Unity objects.
        [Serializable]
        private sealed class Header { public int schemaVersion = 0; }

        private static RunSaveResult Read(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length == 0 || stream.Length > MaxBytes)
                        return Result(RunSaveStatus.InvalidSnapshot);
                    var bytes = new byte[(int)stream.Length];
                    int length = 0;
                    while (length < bytes.Length)
                    {
                        int read = stream.Read(bytes, length, bytes.Length - length);
                        if (read == 0) return Result(RunSaveStatus.InvalidSnapshot);
                        length += read;
                    }
                    if (stream.ReadByte() != -1) return Result(RunSaveStatus.InvalidSnapshot);
                    string json = Utf8.GetString(bytes);
                    Header header = JsonUtility.FromJson<Header>(json);
                    if (header == null || header.schemaVersion <= 0)
                        return Result(RunSaveStatus.InvalidSnapshot);
                    if (header.schemaVersion != RunSnapshot.CurrentSchema)
                        return Result(RunSaveStatus.UnsupportedVersion);
                    var snapshot = JsonUtility.FromJson<RunSnapshot>(json);
                    // Unity serializes a null inline class as a default object. Only
                    // normalize that exact placeholder; damaged journals still fail validation.
                    RunReport history = snapshot?.history;
                    if (history != null && string.IsNullOrEmpty(history.id) && history.startedUtcTicks == 0 &&
                        string.Equals(JsonUtility.ToJson(history), EmptyHistoryJson.Value, StringComparison.Ordinal))
                        snapshot.history = null;
                    return SnapshotValidation.IsValid(snapshot)
                        ? new RunSaveResult(RunSaveStatus.Loaded, snapshot)
                        : Result(RunSaveStatus.InvalidSnapshot);
                }
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                return Result(RunSaveStatus.NotFound);
            }
            catch (ArgumentException)
            {
                // Invalid JSON and an invalid UTF-8 byte stream both reach this branch.
                return Result(RunSaveStatus.InvalidSnapshot);
            }
            catch (Exception ex) when (IsStorageFailure(ex))
            {
                return Result(RunSaveStatus.StorageError, ex.GetType().Name);
            }
        }

        private static RunSaveResult Match(RunSaveResult result, string desired) =>
            desired != null && !StringComparer.Ordinal.Equals(desired, result.Snapshot.layoutSignature)
                ? Result(RunSaveStatus.LayoutMismatch)
                : result;

        private static bool IsStorageFailure(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException;

        private static RunSaveResult Result(RunSaveStatus status, string detail = null) =>
            new RunSaveResult(status, detail: detail);
    }
}
