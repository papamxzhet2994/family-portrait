using System;
using System.Collections.Generic;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Progression
{
    // Bounded cards; aggregate records are never discarded when those cards age out.
    [Serializable]
    internal sealed class RunHistoryLedger
    {
        internal const int RecentLimit = 96;
        internal const int DedupeLimit = 8192;
        private const int MaxChallengeRows = 32;

        [Serializable]
        private sealed class ChallengeRow
        {
            public string id;
            public RunHistorySummary summary;
        }

        [SerializeField] private List<RunReport> records = new();
        [SerializeField] private List<string> acceptedRunIds = new();
        [SerializeField] private RunHistorySummary ordinary = new();
        [SerializeField] private int difficultyVersion;
        [SerializeField] private RunHistorySummary normal = new();
        [SerializeField] private RunHistorySummary hard = new();
        [SerializeField] private RunHistorySummary challenges = new();
        [SerializeField] private List<ChallengeRow> byChallenge = new();

        private static readonly RunHistorySummary Empty = new();
        [NonSerialized] private HashSet<string> accepted;
        [NonSerialized] private IReadOnlyList<RunReport> readOnlyRecords;

        internal IReadOnlyList<RunReport> Records => readOnlyRecords ??= records.AsReadOnly();
        internal RunHistorySummary Ordinary => ordinary;
        internal RunHistorySummary Normal => normal;
        internal RunHistorySummary Hard => hard;
        internal RunHistorySummary Challenges => challenges;

        internal RunHistorySummary ForChallenge(string id)
        {
            if (string.IsNullOrEmpty(id))
                return Empty;
            foreach (var row in byChallenge)
                if (string.Equals(row.id, id, StringComparison.Ordinal))
                    return row.summary;
            return Empty;
        }

        internal bool Add(RunReport original)
        {
            if (accepted == null)
                Normalize();
            var report = CopyReport(original);
            if (report == null || !accepted.Add(report.id))
                return false;

            records.Insert(0, report);
            if (records.Count > RecentLimit)
                records.RemoveAt(records.Count - 1);
            acceptedRunIds.Add(report.id);
            if (acceptedRunIds.Count > DedupeLimit)
            {
                accepted.Remove(acceptedRunIds[0]);
                acceptedRunIds.RemoveAt(0);
            }

            if (string.IsNullOrEmpty(report.challengeId))
            {
                ordinary.Count(report);
                (report.difficulty == RunDifficulty.Hard ? hard : normal).Count(report);
            }
            else
            {
                challenges.Count(report);
                RunHistorySummary specific = ForChallenge(report.challengeId);
                if (specific == Empty && byChallenge.Count < MaxChallengeRows)
                {
                    specific = new RunHistorySummary();
                    byChallenge.Add(new ChallengeRow { id = report.challengeId, summary = specific });
                }
                if (specific != Empty)
                    specific.Count(report);
            }
            return true;
        }

        internal void Normalize()
        {
            var cleanRecords = new List<RunReport>();
            var recordIds = new HashSet<string>(StringComparer.Ordinal);
            if (records != null)
                foreach (var source in records)
                {
                    if (cleanRecords.Count >= RecentLimit)
                        break;
                    var record = CopyReport(source);
                    if (record != null && recordIds.Add(record.id))
                        cleanRecords.Add(record);
                }
            records = cleanRecords;
            readOnlyRecords = null;

            // Prefer a card's identity and the most recent prior ID entries over stale ones.
            accepted = new HashSet<string>(recordIds, StringComparer.Ordinal);
            var prior = new List<string>();
            if (acceptedRunIds != null)
                for (int i = acceptedRunIds.Count - 1; i >= 0 && accepted.Count < DedupeLimit; i--)
                {
                    string id = acceptedRunIds[i];
                    if (ValidId(id) && accepted.Add(id))
                        prior.Add(id);
                }
            prior.Reverse();
            for (int i = records.Count - 1; i >= 0; i--)
                prior.Add(records[i].id);
            acceptedRunIds = prior;

            ordinary ??= new RunHistorySummary();
            ordinary.Normalize();
            if (difficultyVersion == 0)
            {
                // Older profiles only had one ordinary mode. Copy the full aggregate, not just
                // the recent cards (which may no longer cover the lifetime total).
                normal = ordinary.Copy();
                hard = new RunHistorySummary();
                difficultyVersion = 1;
            }
            normal ??= new RunHistorySummary();
            normal.Normalize();
            hard ??= new RunHistorySummary();
            hard.Normalize();
            challenges ??= new RunHistorySummary();
            challenges.Normalize();
            var cleanChallenges = new List<ChallengeRow>();
            var challengeIds = new HashSet<string>(StringComparer.Ordinal);
            if (byChallenge != null)
                foreach (var row in byChallenge)
                {
                    if (cleanChallenges.Count >= MaxChallengeRows)
                        break;
                    if (row?.summary == null || !ValidId(row.id) || !challengeIds.Add(row.id))
                        continue;
                    row.summary.Normalize();
                    cleanChallenges.Add(row);
                }
            byChallenge = cleanChallenges;
        }

        private static RunReport CopyReport(RunReport source)
        {
            if (source == null || source.practice || !ValidId(source.id) ||
                source.outcome is not (RunOutcome.Victory or RunOutcome.Defeat or RunOutcome.Abandoned))
                return null;

            RunReport report = source.Clone();
            report.difficulty = source.difficulty == RunDifficulty.Hard ? RunDifficulty.Hard : RunDifficulty.Normal;
            report.challengeId = IdOrNull(source.challengeId);
            report.bossId = IdOrNull(source.bossId);
            report.bossTemplateId = IdOrNull(source.bossTemplateId);
            report.lastAttackerId = IdOrNull(source.lastAttackerId);
            report.activeItemId = IdOrNull(source.activeItemId);
            report.deathReason = ShortText(source.deathReason);
            report.startedUtcTicks = Math.Clamp(source.startedUtcTicks, 0L, DateTime.MaxValue.Ticks);
            report.endedUtcTicks = Math.Clamp(source.endedUtcTicks, 0L, DateTime.MaxValue.Ticks);
            report.activeCharges = Math.Clamp(source.activeCharges, 0, 16);
            report.kills = Nonnegative(source.kills);
            report.visited = Nonnegative(source.visited);
            report.cleared = Nonnegative(source.cleared);
            report.seconds = Finite(source.seconds);
            report.damageDealt = Finite(source.damageDealt);
            report.damageTaken = Finite(source.damageTaken);
            report.itemIds = SanitizeIds(source.itemIds);
            report.mutationIds = SanitizeIds(source.mutationIds);
            report.companionIds = SanitizeIds(source.companionIds);
            report.secretIds = SanitizeIds(source.secretIds);
            report.collectedActiveIds = SanitizeIds(source.collectedActiveIds);
            report.eligibleBossTemplateIds = SanitizeIds(source.eligibleBossTemplateIds, 16);
            report.floorIndex = string.IsNullOrEmpty(report.challengeId) && !report.HasDailyRecipe &&
                source.floorIndex is 1 or 2 ? source.floorIndex : 0;
            report.completedFloorIds = NormalizeFloorIds(source.completedFloorIds, report.floorIndex, report.outcome);
            if (report.build is RunBuildStats stats)
            {
                stats.health = Finite(stats.health);
                stats.maxHealth = Finite(stats.maxHealth);
                stats.damage = Finite(stats.damage);
                stats.fireRate = Finite(stats.fireRate);
                stats.moveSpeed = Finite(stats.moveSpeed);
                stats.projectileSpeed = Finite(stats.projectileSpeed);
                stats.range = Finite(stats.range);
                stats.radius = Finite(stats.radius);
                stats.spread = Finite(stats.spread);
                stats.knockback = Finite(stats.knockback);
                stats.invulnerability = Finite(stats.invulnerability);
                stats.coins = Nonnegative(stats.coins);
                stats.impulses = Nonnegative(stats.impulses);
            }
            return report;
        }

        private static string[] NormalizeFloorIds(string[] values, int floorIndex, RunOutcome outcome)
        {
            if (floorIndex == 0 || values == null ||
                Array.IndexOf(values, RunSnapshot.ChildhoodFirstFloor) < 0)
                return Array.Empty<string>();

            if (Array.IndexOf(values, RunSnapshot.ChildhoodSecondFloor) < 0 ||
                floorIndex == 1 && outcome != RunOutcome.Victory)
                return new[] { RunSnapshot.ChildhoodFirstFloor };

            return floorIndex == 2 && outcome == RunOutcome.Victory &&
                Array.IndexOf(values, RunSnapshot.SchoolFirstFloor) >= 0
                ? new[] { RunSnapshot.ChildhoodFirstFloor, RunSnapshot.ChildhoodSecondFloor, RunSnapshot.SchoolFirstFloor }
                : new[] { RunSnapshot.ChildhoodFirstFloor, RunSnapshot.ChildhoodSecondFloor };
        }

        private static string[] SanitizeIds(string[] values, int limit = 64)
        {
            if (values == null || values.Length == 0)
                return Array.Empty<string>();
            var clean = new List<string>(Math.Min(values.Length, limit));
            foreach (string value in values)
            {
                if (clean.Count >= limit)
                    break;
                if (ValidId(value))
                    clean.Add(value); // A second copy of an item is meaningful.
            }
            return clean.ToArray();
        }

        private static string ShortText(string value)
        {
            if (string.IsNullOrEmpty(value))
                return null;
            int length = Math.Min(96, value.Length);
            for (int i = 0; i < length; i++)
                if (char.IsControl(value[i]) || char.IsSurrogate(value[i]))
                    return null;
            return value.Length > length ? value.Substring(0, length) : value;
        }

        private static string IdOrNull(string id) => ValidId(id) ? id : null;
        internal static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 80)
                return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') &&
                    !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.')
                    return false;
            return true;
        }

        internal static int Nonnegative(int count) => Math.Clamp(count, 0, 1000000000);
        internal static int Increment(int count) => count < 1000000000 ? count + 1 : count;
        private static float Finite(float value) => float.IsNaN(value) ? 0f : Math.Clamp(value, 0f, 1000000000f);
    }

    [Serializable]
    internal sealed class RunHistorySummary
    {
        private const int MaxKinds = 64;

        [SerializeField] private int wins, defeats, abandoned, currentWinStreak, longestWinStreak, mostItems;
        [SerializeField] private int secondFloorReached, secondFloorCompleted;
        [SerializeField] private int thirdFloorReached, thirdFloorCompleted;
        [SerializeField] private double totalPlaySeconds, longestRunSeconds, fastestVictorySeconds;
        [SerializeField] private double mostDamageTaken, mostDamageDealt;
        [SerializeField] private List<RunHistoryCount> bossVictories = new();
        [SerializeField] private List<RunHistoryCount> enemyDeaths = new();
        [SerializeField] private List<RunHistoryCount> itemFrequency = new();

        public int Runs => (int)Math.Min(int.MaxValue, (long)wins + defeats + abandoned);
        public int Wins => wins;
        public int Defeats => defeats;
        public int Abandoned => abandoned;
        public int SecondFloorReached => secondFloorReached;
        public int SecondFloorCompleted => secondFloorCompleted;
        public int ThirdFloorReached => thirdFloorReached;
        public int ThirdFloorCompleted => thirdFloorCompleted;
        public double WinRate => wins == 0 ? 0d : (double)wins / (wins + defeats);
        public int CurrentWinStreak => currentWinStreak;
        public int LongestWinStreak => longestWinStreak;
        public double TotalPlaySeconds => totalPlaySeconds;
        public double LongestRunSeconds => longestRunSeconds;
        public double FastestVictorySeconds => fastestVictorySeconds;
        public double MostDamageTaken => mostDamageTaken;
        public double MostDamageDealt => mostDamageDealt;
        public int MostItems => mostItems;
        public IReadOnlyList<RunHistoryCount> BossVictories => bossVictories.AsReadOnly();
        public IReadOnlyList<RunHistoryCount> EnemyDeaths => enemyDeaths.AsReadOnly();
        public IReadOnlyList<RunHistoryCount> ItemFrequency => itemFrequency.AsReadOnly();
        public string DeadliestEnemyId => Top(enemyDeaths).Id;
        public int DeadliestEnemyDeaths => Top(enemyDeaths).Count;
        public string TopBossId => Top(bossVictories).Id;
        public int TopBossWins => Top(bossVictories).Count;

        internal RunHistorySummary Copy()
        {
            var copy = (RunHistorySummary)MemberwiseClone();
            copy.bossVictories = new List<RunHistoryCount>(bossVictories);
            copy.enemyDeaths = new List<RunHistoryCount>(enemyDeaths);
            copy.itemFrequency = new List<RunHistoryCount>(itemFrequency);
            return copy;
        }

        internal void Count(RunReport report)
        {
            var completed = report.completedFloorIds ?? Array.Empty<string>();
            if (report.floorIndex >= 1)
            {
                secondFloorReached = RunHistoryLedger.Increment(secondFloorReached);
                if (Array.IndexOf(completed, RunSnapshot.ChildhoodSecondFloor) >= 0)
                    secondFloorCompleted = RunHistoryLedger.Increment(secondFloorCompleted);
            }
            if (report.floorIndex == 2)
            {
                thirdFloorReached = RunHistoryLedger.Increment(thirdFloorReached);
                if (Array.IndexOf(completed, RunSnapshot.SchoolFirstFloor) >= 0)
                    thirdFloorCompleted = RunHistoryLedger.Increment(thirdFloorCompleted);
            }
            totalPlaySeconds = GoodMetric(totalPlaySeconds + report.seconds);
            longestRunSeconds = Math.Max(longestRunSeconds, report.seconds);
            mostDamageTaken = Math.Max(mostDamageTaken, report.damageTaken);
            mostDamageDealt = Math.Max(mostDamageDealt, report.damageDealt);
            int activeItems = report.collectedActiveIds?.Length ?? 0;
            if (activeItems == 0 && report.activeItemId != null)
                activeItems = 1;
            mostItems = Math.Max(mostItems, (report.itemIds?.Length ?? 0) + activeItems);
            var obtained = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in report.itemIds ?? Array.Empty<string>())
                if (obtained.Add(id)) Increment(itemFrequency, id);
            foreach (string id in report.collectedActiveIds ?? Array.Empty<string>())
                if (obtained.Add(id)) Increment(itemFrequency, id);
            if (obtained.Add(report.activeItemId)) Increment(itemFrequency, report.activeItemId);

            if (report.bossDefeated)
                Increment(bossVictories, report.bossId);

            if (report.outcome == RunOutcome.Victory)
            {
                wins = RunHistoryLedger.Increment(wins);
                currentWinStreak = RunHistoryLedger.Increment(currentWinStreak);
                longestWinStreak = Math.Max(longestWinStreak, currentWinStreak);
                if (report.seconds > 0f && (fastestVictorySeconds == 0d || report.seconds < fastestVictorySeconds))
                    fastestVictorySeconds = report.seconds;
            }
            else if (report.outcome == RunOutcome.Defeat)
            {
                defeats = RunHistoryLedger.Increment(defeats);
                currentWinStreak = 0;
                if (report.deathReason is not ("hazard" or "self" or "time-limit" or "unplayable") &&
                    report.lastAttackerId is not ("unknown" or "adam" or "electrical_fault" or "toy_chest"))
                    Increment(enemyDeaths, report.lastAttackerId);
            }
            else
                abandoned = RunHistoryLedger.Increment(abandoned);
        }

        internal void Normalize()
        {
            wins = RunHistoryLedger.Nonnegative(wins);
            defeats = RunHistoryLedger.Nonnegative(defeats);
            abandoned = RunHistoryLedger.Nonnegative(abandoned);
            secondFloorReached = Math.Clamp(secondFloorReached, 0, Runs);
            // A loss on SCHOOL I can still have cleared CHILDHOOD II.
            secondFloorCompleted = Math.Clamp(secondFloorCompleted, 0, secondFloorReached);
            thirdFloorReached = Math.Clamp(thirdFloorReached, 0, secondFloorReached);
            thirdFloorCompleted = Math.Clamp(thirdFloorCompleted, 0, Math.Min(wins, thirdFloorReached));
            longestWinStreak = Math.Clamp(longestWinStreak, 0, wins);
            currentWinStreak = Math.Clamp(currentWinStreak, 0, longestWinStreak);
            mostItems = Math.Clamp(mostItems, 0, 128);
            totalPlaySeconds = GoodMetric(totalPlaySeconds);
            longestRunSeconds = GoodMetric(longestRunSeconds);
            fastestVictorySeconds = GoodMetric(fastestVictorySeconds);
            mostDamageTaken = GoodMetric(mostDamageTaken);
            mostDamageDealt = GoodMetric(mostDamageDealt);
            bossVictories = CleanCounts(bossVictories);
            enemyDeaths = CleanCounts(enemyDeaths);
            itemFrequency = CleanCounts(itemFrequency);
        }

        private static double GoodMetric(double value) => double.IsNaN(value) ? 0d : Math.Clamp(value, 0d, 1e15d);

        private static void Increment(List<RunHistoryCount> counts, string id)
        {
            if (!RunHistoryLedger.ValidId(id))
                return;
            for (int i = 0; i < counts.Count; i++)
                if (string.Equals(counts[i].Id, id, StringComparison.Ordinal))
                {
                    counts[i] = new RunHistoryCount(id, RunHistoryLedger.Increment(counts[i].Count));
                    return;
                }
            if (counts.Count < MaxKinds)
                counts.Add(new RunHistoryCount(id, 1));
        }

        private static RunHistoryCount Top(List<RunHistoryCount> counts)
        {
            RunHistoryCount best = default;
            foreach (var row in counts)
                if (row.Count > best.Count || row.Count == best.Count && string.CompareOrdinal(row.Id, best.Id) < 0)
                    best = row;
            return best;
        }

        private static List<RunHistoryCount> CleanCounts(List<RunHistoryCount> source)
        {
            var result = new List<RunHistoryCount>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (source != null)
                foreach (var row in source)
                {
                    if (result.Count >= MaxKinds)
                        break;
                    if (row.Count > 0 && RunHistoryLedger.ValidId(row.Id) && ids.Add(row.Id))
                        result.Add(new RunHistoryCount(row.Id, RunHistoryLedger.Nonnegative(row.Count)));
                }
            return result;
        }
    }

    [Serializable]
    internal struct RunHistoryCount
    {
        [SerializeField] private string id;
        [SerializeField] private int count;
        public string Id => id;
        public int Count => count;
        internal RunHistoryCount(string id, int count) => (this.id, this.count) = (id, count);
    }
}
