using System;
using FamilyPortrait.Progression;

namespace FamilyPortrait.Challenges
{
    internal readonly struct ChallengeStats
    {
        internal int Attempts { get; }
        internal int Deaths { get; }
        internal int Wins { get; }
        internal double BestSeconds { get; }

        internal ChallengeStats(int attempts, int deaths, int wins, double bestSeconds)
        {
            Attempts = attempts;
            Deaths = deaths;
            Wins = wins;
            BestSeconds = bestSeconds;
        }
    }

    internal static class ChallengeProgress
    {
        internal const string RewardFactCategory = "challenge";
        private static string activeAttempt;

        internal static bool Unlocked(ChallengeDefinition def) => def != null &&
            (!def.RequiresFloorClear || ProfileProgress.Awarded("childhood_done")) &&
            (string.IsNullOrEmpty(def.PrerequisiteId) || Completed(def.PrerequisiteId));

        internal static bool Completed(string id) => ProfileProgress.Has(RewardFactCategory, id);
        internal static ChallengeStats GetStats(string id) => ProfileProgress.ChallengeStatistics.Get(id);

        internal static void Started(string id)
        {
            if (ChallengeCatalog.Find(id) == null)
                return;
            if (ProfileProgress.ChallengeStatistics.Start(id))
            {
                activeAttempt = id;
                ProfileProgress.SaveChallengeStatistics();
            }
        }

        internal static void Resumed(string id)
        {
            if (ChallengeCatalog.Find(id) != null)
                activeAttempt = id;
        }

        internal static void Failed(string id)
        {
            if (!ConsumeAttempt(id))
                return;
            if (ProfileProgress.ChallengeStatistics.Fail(id))
                ProfileProgress.SaveChallengeStatistics();
        }

        // The lifetime trophy and win count are persisted together, before the screen changes.
        internal static bool Won(ChallengeDefinition def, float seconds)
        {
            if (def == null || !ConsumeAttempt(def.Id) || !ProfileProgress.ChallengeStatistics.Win(def.Id, seconds))
                return false;
            return ProfileProgress.RecordChallengeWin(def.Id);
        }

        internal static void ResetAttempt() => activeAttempt = null;

        private static bool ConsumeAttempt(string id)
        {
            if (activeAttempt == null || !string.Equals(id, activeAttempt, StringComparison.Ordinal))
                return false;
            ResetAttempt();
            return true;
        }
    }
}
