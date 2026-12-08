using System;
using System.IO;
using System.Text;

namespace FamilyPortrait.Progression
{
    /// <summary>Local profile slot, independent of the run and game settings.</summary>
    public sealed class ProfileFileStore
    {
        private const long MaxBytes = 4 * 1024 * 1024;
        private static readonly UTF8Encoding Utf8 = new(false, true);
        private static readonly object Gate = new();
        private readonly Func<string, int> readVersion;
        private readonly int version;

        public string PrimaryPath { get; }
        public string BackupPath => PrimaryPath + ".backup";

        public ProfileFileStore(string directory, int version, Func<string, int> readVersion)
        {
            PrimaryPath = Path.Combine(directory, "profile.json");
            this.version = version;
            this.readVersion = readVersion;
        }

        // A missing installation and an unreadable one are deliberately different.
        public (string Json, bool CanWrite, bool Missing) Load()
        {
            lock (Gate)
            {
                try
                {
                    var primary = Read(PrimaryPath);
                    var backup = Read(BackupPath);
                    bool missing = !primary.Exists && !backup.Exists;
                    bool future = primary.Version > version || backup.Version > version;
                    string json = primary.Version == version ? primary.Json :
                        backup.Version == version ? backup.Json : null;
                    return (json, !future && (missing || json != null), missing);
                }
                catch (Exception ex) when (StorageFailure(ex))
                {
                    return (null, false, false);
                }
            }
        }

        /// <summary>Copy a valid legacy snapshot only when neither file exists.</summary>
        public (string Json, bool CanWrite, bool NeedsWrite) LoadOrMigrate(
            Func<string> legacyPrimary, Func<string> legacyBackup)
        {
            lock (Gate)
            {
                var loaded = Load();
                if (loaded.Json != null)
                    return (loaded.Json, loaded.CanWrite, false);
                string current = legacyPrimary();
                string previous = legacyBackup();
                int currentVersion = readVersion(current);
                int previousVersion = readVersion(previous);
                string legacy = currentVersion == version ? current : previousVersion == version ? previous : null;
                bool canWrite = loaded.CanWrite && currentVersion <= version && previousVersion <= version;
                bool needsWrite = loaded.Missing && canWrite && legacy != null && !TryWrite(legacy);
                return (legacy, canWrite, needsWrite);
            }
        }

        public bool TryWrite(string json)
        {
            if (string.IsNullOrEmpty(json) || Utf8.GetByteCount(json) > MaxBytes || readVersion(json) != version)
                return false;
            lock (Gate)
            {
                string temporary = null;
                try
                {
                    if (!Load().CanWrite)
                        return false;
                    var primary = Read(PrimaryPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(PrimaryPath));
                    temporary = PrimaryPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        byte[] bytes = Utf8.GetBytes(json);
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush(true);
                    }
                    if (!primary.Exists)
                        File.Move(temporary, PrimaryPath);
                    else
                        File.Replace(temporary, PrimaryPath, primary.Version == version ? BackupPath : null);
                    return true;
                }
                catch (Exception ex) when (StorageFailure(ex))
                {
                    return false;
                }
                finally
                {
                    if (temporary != null)
                        try { File.Delete(temporary); }
                        catch (Exception ex) when (StorageFailure(ex)) { }
                }
            }
        }

        private (bool Exists, int Version, string Json) Read(string path)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (stream.Length == 0 || stream.Length > MaxBytes)
                    return (true, 0, null);
                using var reader = new StreamReader(stream, Utf8, detectEncodingFromByteOrderMarks: false);
                string json = reader.ReadToEnd();
                return (true, readVersion(json), json);
            }
            catch (FileNotFoundException) { return (false, 0, null); }
            catch (DirectoryNotFoundException) { return (false, 0, null); }
            catch (DecoderFallbackException) { return (true, 0, null); }
        }

        private static bool StorageFailure(Exception ex) =>
            ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException;
    }
}
