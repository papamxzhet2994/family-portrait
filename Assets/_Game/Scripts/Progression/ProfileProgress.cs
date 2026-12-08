using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FamilyPortrait.Progression
{
    /// <summary>Local album owned by this profile, independent of suspended runs.</summary>
    public static class ProfileProgress
    {
        private const string Key = "family-portrait.profile.album";
        private const string PreviousKey = Key + ".previous";

        [Serializable]
        private sealed class Document
        {
            public int version;
            public string[] facts;
            public ProfileRunLedger statistics;
        }

        private static ProgressBook book;
        private static ProfileRunLedger ledger;
        private static bool ledgerDirty;
        private static ProfileFileStore files;
        private static bool readOnly;
        private static bool writeWarning;
        private static readonly HashSet<string> reported = new(StringComparer.Ordinal);

        public static event Action<string> AchievementUnlocked;

        private static ProgressBook Book
        {
            get
            {
                if (book != null)
                    return book;
                if (Ephemeral)
                {
                    ledger = new ProfileRunLedger();
                    return book = new ProgressBook();
                }
                files = new ProfileFileStore(Path.Combine(Application.persistentDataPath, "FamilyPortrait"),
                    ProgressBook.FormatVersion, ReadVersion);
                // Leave the older build's snapshots untouched, even after copying one.
                var loaded = files.LoadOrMigrate(() => PlayerPrefs.GetString(Key),
                    () => PlayerPrefs.GetString(PreviousKey));
                readOnly = !loaded.CanWrite;
                ledgerDirty = loaded.NeedsWrite;
                Document candidate = Read(loaded.Json);
                book = new ProgressBook(candidate?.facts);
                ledger = candidate?.statistics ?? new ProfileRunLedger();
                ledger.Normalize();
                if (readOnly)
                    Debug.LogWarning("FAMILY PORTRAIT: архив профиля открыт без записи; исходные данные сохранены.");
                foreach (var achievement in ProfileAlbumEntries.Achievements)
                    if (book.Awarded(achievement.Id))
                        reported.Add(achievement.Id);
                return book;
            }
        }

        internal static ProfileRunLedger Statistics
        {
            get
            {
                _ = Book;
                return ledger;
            }
        }

        internal static int KnownSecrets => Book.Count("secret");
        internal static int KnownMemories => Book.Count("memory");

        public static void PickedUp(string itemId)
        {
            Statistics.CollectItem();
            ledgerDirty = true;
            Record("item", itemId);
        }

        public static void Encountered(string enemyId) => RecordCreature(enemyId, "enemy");
        internal static void EncounteredBoss(string id) => RecordCreature(id, "enemy", boss: true);
        public static void EncounterVariant(string variantId) => RecordCreature(variantId, "variant");

        private static void RecordCreature(string id, string category, bool boss = false)
        {
            Statistics.See(id, boss);
            ledgerDirty = true;
            Record(category, id);
        }

        public static void Defeated(string enemyId)
        {
            Statistics.Win(enemyId);
            ledgerDirty = true;
            Record("defeated", enemyId);
        }

        internal static void DefeatedBoss(string id, float duration)
        {
            Statistics.Win(id, boss: true, seconds: duration);
            ledgerDirty = true;
            Record("defeated", id);
        }

        public static void DefeatVariant(string variantId)
        {
            Statistics.Win(variantId, variant: true);
            ledgerDirty = true;
            bool changed = Book.Record("variant", variantId);
            changed |= Book.Record("variant_defeated", variantId);
            Store(changed);
        }
        public static void Visited(string roomKindId) => Record("room", roomKindId);
        public static void ChallengeCleared() => Record("milestone", "challenge_cleared");
        internal static void DangerousRouteCleared() => Record("milestone", ProgressBook.DangerousRouteFact);
        internal static void RouteTrialWon() => Record("milestone", ProgressBook.RouteTrialFact);
        internal static void RouteEpilogueFound() => SecretFound(ProgressBook.RouteEpilogueSecretId);
        public static void MirrorAccepted() => Record("milestone", "mirror_accepted");
        public static void FoundMemory(string memoryId)
        {
            bool changed = Book.Record("memory", memoryId);
            if (memoryId == "childhood-photograph")
                changed |= Book.Record("secret", memoryId);
            Store(changed);
        }

        internal static void SecretFound(string id) => Record("secret", id);
        internal static void RunStarted()
        {
            Statistics.Start();
            ledgerDirty = true;
        }

        internal static void RunDied(string bossId)
        {
            Statistics.Die(bossId);
            ledgerDirty = true;
        }

        internal static void CompletedRun(float duration)
        {
            Statistics.Finish(duration);
            ledgerDirty = true;
        }

        internal static void AddActiveTime(float seconds)
        {
            Statistics.AddTime(seconds);
            ledgerDirty = true;
        }

        internal static void FlushStatistics()
        {
            if (ledgerDirty)
                SaveDocument();
        }
        public static void ExchangeCompleted() => Record("milestone", "exchange_completed");

        public static void FloorCompleted(bool damageFree = false)
        {
            bool changed = Book.Record("milestone", "floor_completed");
            if (damageFree)
                changed |= Book.Record("milestone", "damage_free_floor");
            Store(changed);
        }

        public static bool Has(string category, string id) => Book.Has(category, id);
        public static bool Awarded(string achievement) => Book.Awarded(achievement);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            book = null;
            ledger = null;
            ledgerDirty = false;
            files = null;
            readOnly = false;
            writeWarning = false;
            reported.Clear();
            AchievementUnlocked = null;
        }

        private static void Record(string category, string id) => Store(Book.Record(category, id));

        private static void Store(bool changed)
        {
            if (!changed)
                return;
            SaveDocument();
            foreach (var achievement in ProfileAlbumEntries.Achievements)
                if (Book.Awarded(achievement.Id) && reported.Add(achievement.Id))
                    AchievementUnlocked?.Invoke(achievement.Id);
        }

        private static void SaveDocument()
        {
            if (readOnly || Ephemeral)
            {
                ledgerDirty = false;
                return;
            }

            string current = JsonUtility.ToJson(new Document
            {
                version = ProgressBook.FormatVersion,
                facts = Book.Export(),
                statistics = Statistics
            });
            ledgerDirty = !files.TryWrite(current);
            if (ledgerDirty && !writeWarning)
                Debug.LogWarning("FAMILY PORTRAIT: не удалось записать архив профиля, повторим при следующем сохранении.");
            writeWarning = ledgerDirty;
        }

        private static bool Ephemeral
        {
            get
            {
                // Both GUI and headless Editor test runs must avoid shared persistent state.
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
                return true;
#else
                if (Application.isBatchMode || System.Environment.GetEnvironmentVariable("FP_EPHEMERAL_PROFILE") == "1")
                    return true;
                foreach (string argument in System.Environment.GetCommandLineArgs())
                    if (argument is "-runTests" or "-testPlatform")
                        return true;
                return false;
#endif
            }
        }

        private static int ReadVersion(string json)
        {
            Document document = Read(json);
            if (document == null)
                return 0;
            return document.version > ProgressBook.FormatVersion || document.facts != null
                ? document.version : 0;
        }

        private static Document Read(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            try { return JsonUtility.FromJson<Document>(text); }
            catch (ArgumentException) { return null; }
        }
    }
}
