using System;
using System.IO;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Challenges
{
    // One scene hand-off, just like ChallengeLaunch. Ranking lives in the album
    // and checkpoint data stays in the existing safe-room store, in its own day slot.
    internal static class DailyRunLaunch
    {
        internal sealed class Ticket
        {
            internal DailyRunRecipe Recipe;
            internal bool Practice;
            internal string AttemptId;
            internal RunSnapshot Snapshot;
        }

        private static Ticket pending;

        internal static DailyRunRecipe Today
        {
            get
            {
                int utc = DailyRunRules.Day(DateTime.UtcNow);
                ProfileProgress.ObserveDailyDay(utc);
                int day = Math.Max(utc, ProfileProgress.DailyRuns.LatestDay);
                return DailyRunRules.RecipeFor(DailyRunRules.Date(day), Application.version);
            }
        }

        internal static bool ClockBehind =>
            DailyRunRules.Day(DateTime.UtcNow) < ProfileProgress.DailyRuns.LatestDay;

        internal static bool RankedAvailable
        {
            get
            {
                if (!RunSaveStore.RuntimeEnabled)
                    return false;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
                // Editor statistics are deliberately ephemeral. Do not mix
                // them with persistent ranked checkpoints in the real profile.
                return RunSaveStore.UsesIsolatedTestRoot;
#else
                return true;
#endif
            }
        }

        internal static bool HasUnstartedAttempt(DailyRunRecipe recipe) =>
            RankedAvailable && recipe?.IsCompatible(Application.version) == true &&
            recipe.day == DailyRunRules.Day(DateTime.UtcNow) && !ClockBehind &&
            ProfileProgress.DailyRuns.Find(recipe.day) == null;

        internal static bool CanContinue(DailyRunRecipe recipe) => TryContinue(recipe, out _);

        internal static bool CanPractice(DailyRunRecipe recipe) =>
            recipe?.IsCompatible(Application.version) == true &&
            recipe.day <= Math.Max(DailyRunRules.Day(DateTime.UtcNow), ProfileProgress.DailyRuns.LatestDay);

        internal static bool PrepareNew(DailyRunRecipe recipe)
        {
            // Validate again on click: a card displayed at 23:59 UTC is not a
            // ticket for yesterday once midnight has passed.
            _ = Today;
            if (!HasUnstartedAttempt(recipe))
                return false;
            var slot = RunSaveStore.ForDaily(recipe.day);
            if (File.Exists(slot.ClearedPath) || slot.Load().Status != RunSaveStatus.NotFound)
                return false;
            string attempt = Guid.NewGuid().ToString("N");
            if (!ProfileProgress.ReserveDailyAttempt(recipe, attempt))
                return false;
            Set(new Ticket { Recipe = recipe, AttemptId = attempt });
            return true;
        }

        internal static bool PrepareContinue(DailyRunRecipe recipe)
        {
            if (!TryContinue(recipe, out Ticket ticket))
                return false;
            Set(ticket);
            return true;
        }

        internal static bool PreparePractice(DailyRunRecipe recipe)
        {
            if (!CanPractice(recipe))
                return false;
            Set(new Ticket { Recipe = recipe, Practice = true });
            return true;
        }

        internal static Ticket Consume()
        {
            Ticket result = pending;
            pending = null;
            return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => pending = null;

        private static void Set(Ticket next)
        {
            PendingRunCheckpoint.Set(null);
            pending = next;
        }

        private static bool TryContinue(DailyRunRecipe recipe, out Ticket ticket)
        {
            ticket = null;
            if (!RankedAvailable || recipe?.IsCompatible(Application.version) != true)
                return false;
            var entry = ProfileProgress.DailyRuns.Find(recipe.day);
            if (entry == null || entry.report != null ||
                entry.recipe?.IsCompatible(Application.version) != true || entry.recipe.seed != recipe.seed)
                return false;

            var saved = RunSaveStore.ForDaily(recipe.day).Load();
            RunSnapshot snapshot = saved.Snapshot;
            bool validSnapshot = saved.Status is RunSaveStatus.Loaded or RunSaveStatus.RecoveredBackup &&
                snapshot?.history?.dailyRecipe != null && snapshot.history.id == entry.attemptId &&
                snapshot.history.dailyRecipe.day == recipe.day &&
                snapshot.history.dailyRecipe.IsCompatible(Application.version) &&
                snapshot.seed == recipe.seed && snapshot.challengeId == DailyRunRules.ChallengeId;
            // A process killed during the initial fade may have reserved the ticket
            // without a checkpoint. Continue that same ticket, never create a new one.
            if (!validSnapshot && (entry.checkpointSeen || File.Exists(RunSaveStore.ForDaily(recipe.day).ClearedPath) ||
                saved.Status != RunSaveStatus.NotFound))
                return false;
            ticket = new Ticket { Recipe = entry.recipe, AttemptId = entry.attemptId,
                Snapshot = validSnapshot ? snapshot : null };
            return true;
        }
    }
}
