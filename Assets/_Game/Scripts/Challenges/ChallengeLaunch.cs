using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Challenges
{
    internal static class ChallengeLaunch
    {
        private static ChallengeDefinition pending;
        private static RunSnapshot snapshot;
        private static int seed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { pending = null; snapshot = null; seed = 0; }

        internal static bool CanResume(string id) =>
            ChallengeCatalog.Find(id) is ChallengeDefinition definition && ChallengeProgress.Unlocked(definition) &&
            TryRead(id, out _);

        internal static bool PrepareNew(string id) => Prepare(id, archive: true);

        internal static bool PrepareRestart(string id) => Prepare(id, archive: false);

        private static bool Prepare(string id, bool archive)
        {
            ChallengeDefinition definition = ChallengeCatalog.Find(id);
            if (definition == null || !ChallengeProgress.Unlocked(definition))
                return false;
            if (RunSaveStore.RuntimeEnabled)
            {
                var store = RunSaveStore.ForChallenge(id);
                var previous = archive ? store.Load().Snapshot : null;
                if (store.PrepareNewRun().Status != RunSaveStatus.Cleared)
                    return false;
                if (archive)
                    Childhood.Stage02Run.ArchiveAbandonedCheckpoint(previous);
            }
            PendingRunCheckpoint.Set(null);
            pending = definition;
            snapshot = null;
            seed = Floors.FloorGenerator.NewSeed();
            return true;
        }

        internal static bool PrepareContinue(string id)
        {
            ChallengeDefinition definition = ChallengeCatalog.Find(id);
            if (definition == null || !ChallengeProgress.Unlocked(definition) || !TryRead(id, out var saved))
                return false;
            PendingRunCheckpoint.Set(null);
            pending = definition;
            snapshot = saved;
            seed = saved.seed;
            return true;
        }

        internal static ChallengeDefinition Consume(out int runSeed, out RunSnapshot saved)
        {
            var result = pending;
            runSeed = seed;
            saved = snapshot;
            Reset();
            return result;
        }

        private static bool TryRead(string id, out RunSnapshot saved)
        {
            saved = null;
            if (!RunSaveStore.RuntimeEnabled)
                return false;
            var result = RunSaveStore.ForChallenge(id).Load();
            if ((result.Status is RunSaveStatus.Loaded or RunSaveStatus.RecoveredBackup) &&
                result.Snapshot?.challengeId == id &&
                result.Snapshot.challengeRevision == ChallengeCatalog.Find(id)?.Revision)
                saved = result.Snapshot;
            return saved != null;
        }
    }
}
