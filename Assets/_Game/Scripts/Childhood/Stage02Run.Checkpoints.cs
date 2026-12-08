using FamilyPortrait.Saving;
using FamilyPortrait.Challenges;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private RunSaveStore checkpointStore;
        private RunSnapshot requestedCheckpoint, lastChallengeCheckpoint;
        private float nextTimerFlush;
        private bool checkpointDirty, checkpointDisabled, checkpointFailureLogged;
        private float checkpointSeconds, checkpointRetryAfter;

        private void PrepareRunCheckpoint()
        {
            bool inChildhood = gameObject.scene.path == PendingRunCheckpoint.ChildhoodScene;
            if (inChildhood)
            {
                Challenge = ChallengeLaunch.Consume(out int seed, out var saved);
                ChallengeSeed = seed;
                requestedCheckpoint = Challenge != null ? saved : PendingRunCheckpoint.Consume();
                if (requestedCheckpoint != null && !string.Equals(requestedCheckpoint.challengeId ?? "",
                        Challenge?.Id ?? "", System.StringComparison.Ordinal))
                {
                    requestedCheckpoint = null;
                    checkpointDisabled = true;
                }
                if (requestedCheckpoint != null)
                    floor?.PrepareCheckpoint(requestedCheckpoint);
            }
            if (!RunSaveStore.RuntimeEnabled || !inChildhood)
            {
                checkpointDisabled = true;
                return;
            }

            checkpointStore = Challenge != null ? RunSaveStore.ForChallenge(Challenge.Id) : RunSaveStore.ForCurrentProfile();
            if (requestedCheckpoint != null)
                return;

            // Opening a scene or developer preview directly must not replace the player's real run.
            checkpointDisabled |= checkpointStore.Load().Status != RunSaveStatus.NotFound;
        }

        private Stage02Room RestoreRunCheckpoint()
        {
            if (requestedCheckpoint == null)
                return rooms[0];

            RunSnapshot requested = requestedCheckpoint;
            requestedCheckpoint = null;
            if (Floor != null && floor.TryRestoreCheckpoint(requested, out Stage02Room restored))
            {
                checkpointSeconds = requested.elapsedSeconds;
                resumedCheckpoint = true;
                tookDamage = requested.tookDamage;
                if (Challenge != null)
                {
                    lastChallengeCheckpoint = requested;
                    challengeBossTime = requested.boss.status == SavedBossStatus.Defeated
                        ? requested.challengeBossDefeatedAt : -1f;
                }
                return restored;
            }

            checkpointDisabled = true;
            hud.Announce("ЗАБЕГ НЕ ВОССТАНОВЛЕН",
                "Сохранение не подходит этой сборке. Открыта спальня; старый файл не изменён.", 5f);
            return rooms[0];
        }

        internal void MarkCheckpointDirty() => checkpointDirty = true;

        private void TickRunCheckpoint()
        {
            checkpointSeconds += Time.deltaTime;
            bool timedFlush = Challenge?.TimeLimitSeconds > 0f && challengeBossTime < 0f &&
                Time.unscaledTime >= nextTimerFlush;
            if ((checkpointDirty || timedFlush) && Time.unscaledTime >= checkpointRetryAfter)
                SaveStableCheckpoint();
        }

        private void SaveStableCheckpoint()
        {
            if (checkpointStore == null || checkpointDisabled || Dead || Completed || Floor == null)
                return;

            bool safe = floor.CanCaptureCheckpoint;
            RunSnapshot snapshot = safe ? floor.CaptureCheckpoint(checkpointSeconds, tookDamage) :
                Challenge?.TimeLimitSeconds > 0f ? lastChallengeCheckpoint : null;
            if (snapshot == null)
                return;
            // Do not save an active encounter. Only carry elapsed time forward on its last safe snapshot.
            snapshot.elapsedSeconds = Mathf.Max(snapshot.elapsedSeconds, checkpointSeconds);
            snapshot.challengeId = Challenge?.Id;
            snapshot.challengeRevision = Challenge?.Revision ?? 0;
            if (safe)
                snapshot.challengeBossDefeatedAt = Mathf.Max(0f, challengeBossTime);
            nextTimerFlush = Time.unscaledTime + 5f;
            RunSaveResult result = checkpointStore.Save(snapshot);
            if (Challenge != null && result.Status == RunSaveStatus.Saved)
                lastChallengeCheckpoint = snapshot;
            checkpointDirty = result.Status == RunSaveStatus.StorageError;
            if (checkpointDirty)
                checkpointRetryAfter = Time.unscaledTime + 2f;
            if (result.Status == RunSaveStatus.Saved)
                checkpointFailureLogged = false;
            else
                LogCheckpointFailure(result);
        }

        private bool TryDeleteRunCheckpoint()
        {
            if (checkpointStore == null || checkpointDisabled)
                return true;

            RunSaveResult result = checkpointStore.Clear();
            if (result.Status != RunSaveStatus.Cleared)
            {
                LogCheckpointFailure(result);
                // The terminal marker may already be durable even if removal of an old
                // file failed. Proceed only when the slot can no longer be loaded.
                if (checkpointStore.Load().Status != RunSaveStatus.NotFound)
                    return false;
            }
            checkpointDisabled = true;
            return true;
        }

        private void LogCheckpointFailure(RunSaveResult result)
        {
            if (checkpointFailureLogged)
                return;
            checkpointFailureLogged = true;
            Debug.LogWarning($"CHILDHOOD I: could not update run checkpoint ({result.Status}).", this);
        }
    }
}
