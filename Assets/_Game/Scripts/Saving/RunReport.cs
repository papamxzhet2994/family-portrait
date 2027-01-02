using System;

namespace FamilyPortrait.Saving
{
    public enum RunOutcome { InProgress, Victory, Defeat, Abandoned }

    [Serializable]
    public sealed class RunBuildStats
    {
        public float health, maxHealth, damage, fireRate, moveSpeed, projectileSpeed, range, radius,
            spread, knockback, invulnerability, effectChance;
        public int coins, impulses;
        public bool giftSpent;

        internal RunBuildStats Clone() => (RunBuildStats)MemberwiseClone();
    }

    /// <summary>The resumable journal and the terminal album card share the same data.</summary>
    [Serializable]
    public sealed class RunReport
    {
        public string id, challengeId, bossId, lastAttackerId, deathReason, activeItemId, bossTemplateId, layoutSignature;
        public long startedUtcTicks, endedUtcTicks;
        public int seed, activeCharges, modifiers, kills, visited, cleared;
        public float seconds, damageDealt, damageTaken;
        public RunOutcome outcome;
        public RunDifficulty difficulty;
        public int difficultyRevision;
        public bool hardRewardUnlock;
        public bool bossDefeated, partialHistory, seedRecipe, practice;
        public int routeVersion, roomFormatVersion, initialModifiers, challengeRevision;
        public int encounterVersion;
        public int itemRecipeVersion;
        public int floorIndex; // Zero-based; old histories implicitly belong to CHILDHOOD I.
        // Cumulative totals from all floors before floorIndex.
        public int priorFloorVisited, priorFloorCleared, priorFloorCombatClears;
        public string[] itemIds = Array.Empty<string>(), mutationIds = Array.Empty<string>(),
            companionIds = Array.Empty<string>(), secretIds = Array.Empty<string>(),
            collectedActiveIds = Array.Empty<string>(), eligibleBossTemplateIds = Array.Empty<string>(),
            completedFloorIds = Array.Empty<string>();
        public RunBuildStats build;
        public DailyRunRecipe dailyRecipe;
        public int dailyScore, dailyCombatClears, routeTrials;
        public bool HasDailyRecipe => dailyRecipe != null && !dailyRecipe.IsEmpty;

        public RunReport Clone()
        {
            var copy = (RunReport)MemberwiseClone();
            copy.itemIds = Copy(itemIds);
            copy.mutationIds = Copy(mutationIds);
            copy.companionIds = Copy(companionIds);
            copy.secretIds = Copy(secretIds);
            copy.collectedActiveIds = Copy(collectedActiveIds);
            copy.eligibleBossTemplateIds = Copy(eligibleBossTemplateIds);
            copy.completedFloorIds = Copy(completedFloorIds);
            copy.build = build?.Clone();
            copy.dailyRecipe = HasDailyRecipe ? new DailyRunRecipe { day = dailyRecipe.day, seed = dailyRecipe.seed,
                    revision = dailyRecipe.revision, modifierIndex = dailyRecipe.modifierIndex,
                    gameVersion = dailyRecipe.gameVersion } : null;
            return copy;
        }

        public bool IsValidCheckpoint() => !practice && outcome == RunOutcome.InProgress && endedUtcTicks == 0 &&
            SnapshotValidation.ValidDifficulty(difficulty, difficultyRevision) &&
            (!hardRewardUnlock || difficulty == RunDifficulty.Hard) &&
            id != null && id.Length == 32 && Guid.TryParseExact(id, "N", out _) &&
            startedUtcTicks > 0 && startedUtcTicks <= DateTime.MaxValue.Ticks &&
            Finite(seconds) && Finite(damageDealt) && Finite(damageTaken) &&
            kills >= 0 && visited >= 0 && cleared >= 0 && cleared <= visited && activeCharges >= 0 &&
            HasValidCheckpointProgress() &&
            dailyScore == 0 && dailyCombatClears >= 0 && dailyCombatClears <= cleared && routeTrials >= 0 &&
            (!HasDailyRecipe ? challengeId != DailyRunRules.ChallengeId && dailyCombatClears == 0 :
                challengeId == DailyRunRules.ChallengeId && dailyRecipe.IsValid() &&
                dailyRecipe.seed == seed && challengeRevision == dailyRecipe.revision) &&
            ValidIds(itemIds) && ValidIds(mutationIds) && ValidIds(companionIds) && ValidIds(secretIds) &&
            ValidIds(collectedActiveIds) && ValidIds(eligibleBossTemplateIds);

        private bool HasValidCheckpointProgress()
        {
            if (floorIndex == 0)
                return priorFloorVisited == 0 && priorFloorCleared == 0 && priorFloorCombatClears == 0 &&
                    (completedFloorIds == null || completedFloorIds.Length == 0);

            return floorIndex is 1 or 2 && string.IsNullOrEmpty(challengeId) &&
                priorFloorVisited >= 0 && priorFloorVisited <= visited &&
                priorFloorCleared >= 0 && priorFloorCleared <= priorFloorVisited &&
                priorFloorCleared <= cleared && priorFloorCombatClears >= 0 &&
                priorFloorCombatClears <= priorFloorCleared &&
                completedFloorIds?.Length == floorIndex &&
                string.Equals(completedFloorIds[0], RunSnapshot.ChildhoodFirstFloor, StringComparison.Ordinal) &&
                (floorIndex != 2 || string.Equals(completedFloorIds[1], RunSnapshot.ChildhoodSecondFloor, StringComparison.Ordinal));
        }

        private static bool ValidIds(string[] values)
        {
            if (values == null || values.Length > 128)
                return false;
            foreach (string value in values)
                if (string.IsNullOrEmpty(value) || value.Length > 128)
                    return false;
            return true;
        }

        private static bool Finite(float value) => value >= 0f && !float.IsInfinity(value) && !float.IsNaN(value);
        private static string[] Copy(string[] value) => value != null ? (string[])value.Clone() : Array.Empty<string>();
    }
}
