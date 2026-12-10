using System;
using System.Collections.Generic;
using System.IO;
using FamilyPortrait.Challenges;
using FamilyPortrait.Saving;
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
            public ChallengeRunLedger challenges;
            public RunHistoryLedger runHistory;
            public DailyRunLedger dailyRuns;
        }

        private static ProgressBook book;
        private static ProfileRunLedger ledger;
        private static ChallengeRunLedger challengeLedger;
        private static RunHistoryLedger runHistory;
        private static DailyRunLedger dailyRuns;
        private static bool ledgerDirty;
        private static ProfileFileStore files;
        private static bool readOnly;
        private static bool writeWarning;
        private static readonly HashSet<string> reported = new(StringComparer.Ordinal);

        public static event Action<string> AchievementUnlocked;
        internal static bool SuppressOrdinaryRunStats { get; set; }

        private static ProgressBook Book
        {
            get
            {
                if (book != null)
                    return book;
                if (Ephemeral)
                {
                    ledger = new ProfileRunLedger();
                    challengeLedger = new ChallengeRunLedger();
                    runHistory = new RunHistoryLedger();
                    dailyRuns = new DailyRunLedger();
                    book = new ProgressBook();
                    book.ImportLegacyNormalMarks();
                    return book;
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
                ledgerDirty |= book.ImportLegacyNormalMarks();
                ledger = candidate?.statistics ?? new ProfileRunLedger();
                ledger.Normalize();
                challengeLedger = candidate?.challenges ?? new ChallengeRunLedger();
                challengeLedger.Normalize();
                runHistory = candidate?.runHistory ?? new RunHistoryLedger();
                runHistory.Normalize();
                dailyRuns = candidate?.dailyRuns ?? new DailyRunLedger();
                dailyRuns.Normalize();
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

        internal static ChallengeRunLedger ChallengeStatistics
        {
            get
            {
                _ = Book;
                return challengeLedger;
            }
        }

        internal static RunHistoryLedger RunHistory
        {
            get
            {
                _ = Book;
                return runHistory;
            }
        }

        internal static DailyRunLedger DailyRuns
        {
            get
            {
                _ = Book;
                return dailyRuns;
            }
        }

        internal static void ObserveDailyDay(int day)
        {
            if (!DailyRuns.Observe(day))
                return;
            ledgerDirty = true;
            SaveDocument();
        }

        internal static bool ReserveDailyAttempt(DailyRunRecipe recipe, string attemptId)
        {
            var staged = DailyRuns.Copy();
            if (!staged.Reserve(recipe, attemptId) || !TryWriteDocument(Book, staged))
                return false;
            dailyRuns = staged;
            return true;
        }

        internal static void MarkDailyCheckpoint(int day, string attemptId)
        {
            if (!DailyRuns.MarkCheckpoint(day, attemptId))
                return;
            ledgerDirty = true;
            SaveDocument();
        }

        internal static bool CompleteDailyAttempt(RunReport report)
        {
            var staged = DailyRuns.Copy();
            if (!staged.Complete(report))
                return false;
            var facts = new ProgressBook(Book.Export());
            var stats = staged.Stats;
            if (stats.Wins >= 1)
                facts.Record("daily", "first-win");
            if (stats.BestStreak >= DailyRunLedger.StreakMilestone)
                facts.Record("daily", "three-wins");
            if (stats.BestScore >= DailyRunLedger.ScoreMilestone)
                facts.Record("daily", "score");
            if (stats.BestScore >= DailyRunLedger.HighScoreMilestone)
                facts.Record("daily", "high-score");
            if (!TryWriteDocument(facts, staged))
                return false;

            book = facts;
            dailyRuns = staged;
            AnnounceAchievements();
            return true;
        }

        // Terminal challenge and ordinary reports use the same archive with separate counters.
        // Querying an in-progress report never writes anything; the caller owns debug/replay eligibility.
        internal static bool RecordRunReport(RunReport report)
        {
            if (report?.HasDailyRecipe == true || !RunHistory.Add(report))
                return false;
            ledgerDirty = true;
            SaveDocument();
            return true;
        }

        internal static void SaveChallengeStatistics()
        {
            ledgerDirty = true;
            SaveDocument();
        }

        internal static bool RecordChallengeWin(string id)
        {
            bool first = Book.Record(ChallengeProgress.RewardFactCategory, id);
            if (first)
            {
                ledgerDirty = true;
                Store(true);
            }
            else
                SaveChallengeStatistics();
            return first;
        }

        internal static int KnownSecrets => Book.Count("secret");
        internal static int KnownMemories => Book.Count("memory");

        public static void PickedUp(string itemId)
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.CollectItem();
            ledgerDirty = true;
            Record("item", itemId);
        }

        public static void Encountered(string enemyId) => RecordCreature(enemyId, "enemy");
        internal static void EncounteredBoss(string id) => RecordCreature(id, "enemy", boss: true);
        public static void EncounterVariant(string variantId) => RecordCreature(variantId, "variant");

        private static void RecordCreature(string id, string category, bool boss = false)
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.See(id, boss);
            ledgerDirty = true;
            Record(category, id);
        }

        public static void Defeated(string enemyId)
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.Win(enemyId);
            ledgerDirty = true;
            Record("defeated", enemyId);
        }

        internal static void DefeatedBoss(string id, float duration)
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.Win(id, boss: true, seconds: duration);
            ledgerDirty = true;
            Record("defeated", id);
        }

        public static void DefeatVariant(string variantId)
        {
            if (SuppressOrdinaryRunStats) return;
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
            if (SuppressOrdinaryRunStats) return;
            bool changed = Book.Record("memory", memoryId);
            if (memoryId == "childhood-photograph")
                changed |= Book.Record("secret", memoryId);
            Store(changed);
        }

        internal static void SecretFound(string id) => Record("secret", id);
        internal static void CompletedChildhoodIISpecial(string id) => Record("childhood_ii_special", id);
        internal static void RunStarted()
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.Start();
            ledgerDirty = true;
        }

        internal static void RunDied(string bossId)
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.Die(bossId);
            ledgerDirty = true;
        }

        internal static void CompletedRun(float duration)
        {
            if (SuppressOrdinaryRunStats) return;
            Statistics.Finish(duration);
            ledgerDirty = true;
        }

        internal static void AddActiveTime(float seconds)
        {
            if (SuppressOrdinaryRunStats) return;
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
            if (SuppressOrdinaryRunStats) return;
            bool changed = Book.Record("milestone", "floor_completed");
            if (damageFree)
                changed |= Book.Record("milestone", "damage_free_floor");
            Store(changed);
        }

        internal static void ReachedChildhoodSecondFloor() => Record("milestone", ProgressBook.ChildhoodSecondReached);
        internal static void CompletedChildhoodSecondFloor() => Record("milestone", ProgressBook.ChildhoodSecondCompleted);
        internal static void ReachedSchoolFirstFloor() => Record("milestone", ProgressBook.SchoolFirstReached);
        internal static void CompletedSchoolFirstFloor() => Record("milestone", ProgressBook.SchoolFirstCompleted);

        internal static bool HardRewardsUnlocked => Awarded("hard_childhood_done");

        internal static bool HasDifficultyBossMark(RunDifficulty difficulty, string bossId) =>
            Has(difficulty == RunDifficulty.Hard ? "hard_boss" : "normal_boss", bossId);

        internal static bool HasDifficultyItemMark(RunDifficulty difficulty, string itemId) =>
            Has(difficulty == RunDifficulty.Hard ? "hard_item" : "normal_item", itemId);

        internal static void DifficultyBossDefeated(RunDifficulty difficulty, string bossId)
        {
            if (difficulty is RunDifficulty.Normal or RunDifficulty.Hard)
                Record(difficulty == RunDifficulty.Hard ? "hard_boss" : "normal_boss", bossId);
        }

        internal static void DifficultyItemPickedUp(RunDifficulty difficulty, string itemId)
        {
            if (difficulty is RunDifficulty.Normal or RunDifficulty.Hard)
                Record(difficulty == RunDifficulty.Hard ? "hard_item" : "normal_item", itemId);
        }

        internal static void DifficultyFloorCompleted(RunDifficulty difficulty, bool flawless, bool lowHealth)
        {
            if (SuppressOrdinaryRunStats || difficulty is not (RunDifficulty.Normal or RunDifficulty.Hard))
                return;

            string category = difficulty == RunDifficulty.Hard ? "hard_clear" : "normal_clear";
            bool changed = Book.Record(category, "childhood-i");
            if (flawless)
                changed |= Book.Record(category, "flawless");
            if (lowHealth)
                changed |= Book.Record(category, "low-health");
            if (difficulty == RunDifficulty.Hard)
                changed |= Book.Record(ProgressBook.HardTrophyCategory, ProgressBook.HardClearTrophyId);
            Store(changed);
        }

        public static bool Has(string category, string id) => Book.Has(category, id);
        public static bool Awarded(string achievement) => Book.Awarded(achievement);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            book = null;
            ledger = null;
            challengeLedger = null;
            runHistory = null;
            dailyRuns = null;
            SuppressOrdinaryRunStats = false;
            ChallengeProgress.ResetAttempt();
            ledgerDirty = false;
            files = null;
            readOnly = false;
            writeWarning = false;
            reported.Clear();
            AchievementUnlocked = null;
        }

        private static void Record(string category, string id)
        {
            if (!SuppressOrdinaryRunStats)
                Store(Book.Record(category, id));
        }

        private static void Store(bool changed)
        {
            if (!changed)
                return;
            SaveDocument();
            AnnounceAchievements();
        }

        private static void AnnounceAchievements()
        {
            foreach (var achievement in ProfileAlbumEntries.Achievements)
                if (Book.Awarded(achievement.Id) && reported.Add(achievement.Id))
                    AchievementUnlocked?.Invoke(achievement.Id);
        }

        private static void SaveDocument() => TryWriteDocument(Book, DailyRuns);

        // A daily reservation/result is only accepted after both the record and
        // its corresponding achievement facts are written to the same profile.
        private static bool TryWriteDocument(ProgressBook progress, DailyRunLedger daily)
        {
            if (readOnly || Ephemeral)
            {
                ledgerDirty = false;
                return !readOnly;
            }

            string current = JsonUtility.ToJson(new Document
            {
                version = ProgressBook.FormatVersion,
                facts = progress.Export(),
                statistics = Statistics,
                challenges = ChallengeStatistics,
                runHistory = RunHistory,
                dailyRuns = daily
            });
            ledgerDirty = !files.TryWrite(current);
            if (ledgerDirty && !writeWarning)
                Debug.LogWarning("FAMILY PORTRAIT: не удалось записать архив профиля. Проверь доступ к сохранениям.");
            writeWarning = ledgerDirty;
            return !ledgerDirty;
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
