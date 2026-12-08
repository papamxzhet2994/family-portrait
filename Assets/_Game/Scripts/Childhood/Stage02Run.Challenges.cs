using FamilyPortrait.Challenges;
using FamilyPortrait.Progression;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        internal ChallengeDefinition Challenge { get; private set; }
        internal int ChallengeSeed { get; private set; }
        private bool trialResolved, trialRegistered;
        private float challengeBossTime = -1f;
        private ChallengeCompanions challengeCompanions;
        internal string ChallengeFailure { get; private set; }
        internal string ResultReward { get; private set; }
        internal string ChallengeStatus
        {
            get
            {
                if (Challenge == null)
                    return null;
                if (Challenge.TimeLimitSeconds <= 0f || challengeBossTime >= 0f)
                    return Challenge.Title;
                int left = Mathf.CeilToInt(Mathf.Max(0f, Challenge.TimeLimitSeconds - checkpointSeconds));
                return $"{Challenge.Title}   {left / 60}:{left % 60:00}";
            }
        }

        private void PrepareChallengeStats()
        {
            ProfileProgress.SuppressOrdinaryRunStats = Challenge != null || HistoryPractice;
            if (Challenge == null)
                return;
            combat.SetChallengeRules(Challenge);
        }

        private void BeginChallengeContent()
        {
            if (Challenge == null)
                return;
            if (!resumedCheckpoint)
            {
                foreach (string id in Challenge.StartingItemsForSeed(ChallengeSeed))
                    combat.EquipItem(id);
                var catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
                if (catalog != null && catalog.FindActive(Challenge.StartingActiveItemForSeed(ChallengeSeed)) is ActiveItemDefinition active)
                {
                    combat.EquipActiveItem(active, active.Capacity);
                    RecordRunActiveItem(active.Id);
                }
                if (!HistoryPractice && DailyRecipe == null)
                    ChallengeProgress.Started(Challenge.Id);
            }
            else if (!HistoryPractice && DailyRecipe == null)
                ChallengeProgress.Resumed(Challenge.Id);
            trialRegistered = !HistoryPractice && DailyRecipe == null;
            if (Challenge.CompanionCount > 0)
            {
                challengeCompanions = gameObject.AddComponent<ChallengeCompanions>();
                challengeCompanions.Configure(combat, projectiles, Challenge.CompanionCount);
            }
            hud.Announce(Challenge.Title, Challenge.Description, 4.2f);
        }

        private bool TickChallenge()
        {
            if (Challenge == null)
                return true;
            if (Challenge.TimeLimitSeconds > 0f && challengeBossTime < 0f &&
                checkpointSeconds >= Challenge.TimeLimitSeconds)
            {
                EndFailedChallenge("Время вышло", "time-limit");
                return false;
            }
            challengeCompanions?.Tick(current);
            return !Dead;
        }

        private void OnChallengeBossDefeated()
        {
            if (Challenge != null && challengeBossTime < 0f)
                challengeBossTime = checkpointSeconds;
        }

        private void EndFailedChallenge(string reason, string historyReason = "damage-rule")
        {
            if (Dead || Completed)
                return;
            ChallengeFailure = reason;
            historyCombat?.SetDeathReason(historyReason);
            Die(health);
        }

        private void ReportChallengeFailure()
        {
            if (Challenge == null || trialResolved || !trialRegistered || HistoryPractice)
                return;
            trialResolved = true;
            ChallengeProgress.Failed(Challenge.Id);
        }

        private void RecordChallengeVictory()
        {
            trialResolved = true;
            if (HistoryPractice || DailyRecipe != null)
                return;
            float seconds = Challenge.TimeLimitSeconds > 0f ? challengeBossTime : checkpointSeconds;
            if (ChallengeProgress.Won(Challenge, Mathf.Max(0f, seconds)))
            {
                ResultReward = Challenge.RewardTitle;
                completionSummary += $"\nНаграда: {ResultReward}";
            }
        }
    }
}
