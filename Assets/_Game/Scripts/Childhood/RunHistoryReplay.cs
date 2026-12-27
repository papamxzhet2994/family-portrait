using FamilyPortrait.Challenges;
using FamilyPortrait.Difficulty;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static class RunHistoryReplay
    {
        private static RunReport pending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => pending = null;

        internal static bool CanReplay(RunReport record)
        {
            if (record == null || !record.seedRecipe ||
                record.difficulty is not (RunDifficulty.Normal or RunDifficulty.Hard) ||
                record.difficultyRevision != DifficultyDefinition.For(record.difficulty).Revision ||
                record.eligibleBossTemplateIds == null || record.eligibleBossTemplateIds.Length == 0 ||
                string.IsNullOrEmpty(record.bossTemplateId) ||
                System.Array.IndexOf(record.eligibleBossTemplateIds, record.bossTemplateId) < 0 ||
                record.routeVersion is < 0 or > 1 ||
                record.roomFormatVersion is < 0 or 2 or > 3 ||
                record.roomFormatVersion == 3 && !string.IsNullOrEmpty(record.challengeId))
                return false;
            return string.IsNullOrEmpty(record.challengeId) ||
                ChallengeCatalog.Find(record.challengeId)?.Revision == record.challengeRevision;
        }

        internal static bool Prepare(RunReport record)
        {
            if (!CanReplay(record))
                return false;
            PendingRunCheckpoint.Set(null);
            pending = record.Clone();
            return true;
        }

        internal static RunReport Consume()
        {
            var result = pending;
            pending = null;
            return result;
        }
    }
}
