using System;
using System.Collections.Generic;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Progression
{
    internal readonly struct DailyRunStats
    {
        internal readonly int Attempts, Completed, Wins, Losses, CurrentStreak, BestStreak, BestScore;
        internal readonly float BestSeconds, TotalSeconds;

        internal DailyRunStats(int attempts, int completed, int wins, int current, int longest,
            int bestScore, float bestSeconds, float totalSeconds)
        {
            Attempts = attempts;
            Completed = completed;
            Wins = wins;
            Losses = completed - wins;
            CurrentStreak = current;
            BestStreak = longest;
            BestScore = bestScore;
            BestSeconds = bestSeconds;
            TotalSeconds = totalSeconds;
        }
    }

    [Serializable]
    internal sealed class DailyRunEntry
    {
        public DailyRunRecipe recipe;
        public string attemptId;
        public bool checkpointSeen;
        public RunReport report;

        internal DailyRunEntry WithReport(RunReport final) => new()
        {
            recipe = recipe,
            attemptId = attemptId,
            checkpointSeen = checkpointSeen,
            report = final
        };

        // Daily archive cards retain the rolling score inputs and outcome, not the
        // full RPG inventory nor the room graph already kept in the checkpoint.
        internal RunReport Compact(RunReport source)
        {
            if (source == null || source.practice || source.id != attemptId ||
                !SameRecipe(source.dailyRecipe, recipe) || source.seed != recipe.seed ||
                source.outcome is not (RunOutcome.Victory or RunOutcome.Defeat or RunOutcome.Abandoned) ||
                source.outcome == RunOutcome.Victory && !source.bossDefeated ||
                !Finite(source.seconds) || !Finite(source.damageTaken) ||
                source.visited < 0 || source.cleared < 0 || source.dailyCombatClears < 0 ||
                source.dailyCombatClears > source.cleared || source.cleared > source.visited ||
                source.kills < 0 || source.routeTrials < 0 || source.dailyScore < 0)
                return null;

            var secrets = new List<string>();
            foreach (string secret in source.secretIds ?? Array.Empty<string>())
            {
                if (secrets.Count == 128)
                    break;
                if (RunHistoryLedger.ValidId(secret) && !secrets.Contains(secret))
                    secrets.Add(secret);
            }

            return new RunReport
            {
                id = attemptId, dailyRecipe = recipe, dailyScore = source.dailyScore, routeTrials = source.routeTrials,
                seed = recipe.seed, seconds = source.seconds, damageTaken = source.damageTaken,
                outcome = source.outcome, bossDefeated = source.bossDefeated,
                bossId = RunHistoryLedger.ValidId(source.bossId) ? source.bossId : null,
                cleared = source.cleared, kills = source.kills, visited = source.visited,
                dailyCombatClears = source.dailyCombatClears,
                startedUtcTicks = source.startedUtcTicks, endedUtcTicks = source.endedUtcTicks,
                secretIds = secrets.ToArray()
            };
        }

        private static bool Finite(float value) => value >= 0f && value <= 1e9f;

        private static bool SameRecipe(DailyRunRecipe a, DailyRunRecipe b) => a != null && b != null &&
            a.day == b.day && a.seed == b.seed && a.revision == b.revision &&
            a.modifierIndex == b.modifierIndex && StringComparer.Ordinal.Equals(a.gameVersion, b.gameVersion);
    }

    /// <summary>One ranked reservation per UTC day. Keeps calendar records separate from other run history.</summary>
    [Serializable]
    internal sealed class DailyRunLedger
    {
        internal const int ArchiveLimit = 730;
        internal const int StreakMilestone = 3;
        internal const int ScoreMilestone = 3500, HighScoreMilestone = 4500;
        private static readonly int LastCalendarDay = DailyRunRules.LastDay;

        [SerializeField] private int latestDay;
        [SerializeField] private int rolledAttempts, rolledCompleted, rolledWins, rolledBestScore;
        [SerializeField] private int rolledLastWinDay = -2, rolledLastStreak, rolledBestStreak;
        [SerializeField] private float rolledFastest, rolledSeconds;
        [SerializeField] private List<DailyRunEntry> entries = new();

        internal int LatestDay => latestDay;
        internal DailyRunEntry[] Entries
        {
            get
            {
                var copy = entries.ToArray();
                Array.Reverse(copy);
                return copy;
            }
        }

        internal DailyRunEntry Find(int day)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].recipe.day == day)
                    return entries[i];
                if (entries[i].recipe.day < day)
                    break;
            }
            return null;
        }

        internal DailyRunStats Stats
        {
            get
            {
                int attempts = rolledAttempts + entries.Count, completed = rolledCompleted, wins = rolledWins;
                int streak = rolledLastStreak, bestStreak = rolledBestStreak, lastWinDay = rolledLastWinDay;
                int bestScore = rolledBestScore;
                float fastest = rolledFastest, seconds = rolledSeconds;
                foreach (var entry in entries)
                    Accumulate(entry, ref completed, ref wins, ref lastWinDay, ref streak,
                        ref bestStreak, ref bestScore, ref fastest, ref seconds);
                // Today's pending/unstarted attempt doesn't end yesterday's streak. A loss does.
                var today = entries.Count > 0 && entries[entries.Count - 1].recipe.day == latestDay
                    ? entries[entries.Count - 1].report : null;
                if (lastWinDay < latestDay - 1 || today != null && today.outcome != RunOutcome.Victory)
                    streak = 0;
                return new DailyRunStats(attempts, completed, wins, streak, bestStreak, bestScore, fastest, seconds);
            }
        }

        internal bool Observe(int day)
        {
            if (day <= latestDay || day > LastCalendarDay)
                return false;
            latestDay = day;
            return true;
        }

        internal bool Reserve(DailyRunRecipe recipe, string id)
        {
            if (recipe == null || !recipe.IsValid() || recipe.day != latestDay || Find(recipe.day) != null ||
                !Guid.TryParseExact(id, "N", out _))
                return false;
            entries.Add(new DailyRunEntry { recipe = recipe, attemptId = id });
            Trim();
            return true;
        }

        internal bool MarkCheckpoint(int day, string id)
        {
            var entry = Find(day);
            if (entry == null || entry.attemptId != id || entry.checkpointSeen || entry.report != null)
                return false;
            entry.checkpointSeen = true;
            return true;
        }

        internal bool Complete(RunReport original)
        {
            var entry = original?.dailyRecipe != null ? Find(original.dailyRecipe.day) : null;
            if (entry == null || entry.report != null)
                return false;
            // Do not accept client-supplied scores over the canonical score calculator.
            var final = entry.Compact(original);
            if (final == null)
                return false;
            final.dailyScore = DailyRunRules.Score(final);
            entries[entries.IndexOf(entry)] = entry.WithReport(final);
            return true;
        }

        internal DailyRunLedger Copy()
        {
            var staged = (DailyRunLedger)MemberwiseClone();
            // Reserve and complete replace list elements; checkpoint marking is performed
            // against the live ledger because it follows an already durable save.
            staged.entries = new List<DailyRunEntry>(entries);
            return staged;
        }

        internal void Normalize()
        {
            latestDay = Math.Clamp(latestDay, 0, LastCalendarDay);
            rolledAttempts = Math.Clamp(rolledAttempts, 0, LastCalendarDay);
            rolledCompleted = Math.Clamp(rolledCompleted, 0, rolledAttempts);
            rolledWins = Math.Clamp(rolledWins, 0, rolledCompleted);
            rolledBestScore = Math.Max(0, rolledBestScore);
            rolledBestStreak = Math.Clamp(rolledBestStreak, 0, rolledWins);
            rolledLastStreak = Math.Clamp(rolledLastStreak, 0, rolledBestStreak);
            rolledLastWinDay = rolledLastStreak > 0 && rolledLastWinDay > 0 && rolledLastWinDay <= latestDay
                ? rolledLastWinDay : -2;
            if (rolledLastWinDay < 0)
                rolledLastStreak = 0;
            rolledFastest = SafeSeconds(rolledFastest);
            rolledSeconds = SafeSeconds(rolledSeconds);
            var valid = new List<DailyRunEntry>();
            var days = new HashSet<int>();
            if (entries != null)
                foreach (var entry in entries)
                {
                    if (entry?.recipe == null || !entry.recipe.IsArchiveValid() ||
                        !Guid.TryParseExact(entry.attemptId, "N", out _) || !days.Add(entry.recipe.day))
                        continue;
                    bool hadTerminal = entry.report != null &&
                        (entry.report.outcome != RunOutcome.InProgress || !string.IsNullOrEmpty(entry.report.id));
                    entry.report = entry.Compact(entry.report);
                    // A broken terminal cannot silently become a brand new run.
                    entry.checkpointSeen |= hadTerminal;
                    valid.Add(entry);
                    latestDay = Math.Max(latestDay, entry.recipe.day);
                }
            valid.Sort((a, b) => a.recipe.day.CompareTo(b.recipe.day));
            entries = valid;
            Trim();
        }

        private void Trim()
        {
            for (int i = 0; i < entries.Count - ArchiveLimit; i++)
            {
                rolledAttempts++;
                Accumulate(entries[i], ref rolledCompleted, ref rolledWins, ref rolledLastWinDay,
                    ref rolledLastStreak, ref rolledBestStreak, ref rolledBestScore, ref rolledFastest, ref rolledSeconds);
            }
            if (entries.Count > ArchiveLimit)
                entries.RemoveRange(0, entries.Count - ArchiveLimit);
        }

        private static void Accumulate(DailyRunEntry entry, ref int completed, ref int wins,
            ref int lastWinDay, ref int streak, ref int bestStreak, ref int bestScore,
            ref float fastest, ref float seconds)
        {
            var result = entry.report;
            if (result == null)
                return;
            completed++;
            bestScore = Math.Max(bestScore, result.dailyScore);
            seconds = SafeSeconds(seconds + result.seconds);
            if (result.outcome != RunOutcome.Victory)
                return;
            wins++;
            streak = lastWinDay + 1 == entry.recipe.day ? streak + 1 : 1;
            lastWinDay = entry.recipe.day;
            bestStreak = Math.Max(bestStreak, streak);
            if (result.seconds > 0f && (fastest == 0f || result.seconds < fastest))
                fastest = result.seconds;
        }

        private static float SafeSeconds(float value) => float.IsNaN(value) ? 0f : Math.Clamp(value, 0f, 1e12f);
    }
}
