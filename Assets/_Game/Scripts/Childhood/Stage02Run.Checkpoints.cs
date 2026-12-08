using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private RunSaveStore checkpointStore;
        private RunSnapshot requestedCheckpoint;
        private bool checkpointDirty, checkpointDisabled, checkpointFailureLogged;
        private float checkpointSeconds, checkpointRetryAfter;

        private void PrepareRunCheckpoint()
        {
            if (!RunSaveStore.RuntimeEnabled || gameObject.scene.path != PendingRunCheckpoint.ChildhoodScene)
            {
                checkpointDisabled = true;
                return;
            }

            checkpointStore = RunSaveStore.ForCurrentProfile();
            requestedCheckpoint = PendingRunCheckpoint.Consume();
            if (requestedCheckpoint != null)
            {
                floor?.PrepareCheckpoint(requestedCheckpoint);
                return;
            }

            // Opening a scene or developer preview directly must not replace the player's real run.
            checkpointDisabled = checkpointStore.Load().Status != RunSaveStatus.NotFound;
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
            if (checkpointDirty && Time.unscaledTime >= checkpointRetryAfter)
                SaveStableCheckpoint();
        }

        private void SaveStableCheckpoint()
        {
            if (checkpointStore == null || checkpointDisabled || Dead || Completed ||
                Floor?.CanCaptureCheckpoint != true)
                return;

            RunSnapshot snapshot = floor.CaptureCheckpoint(checkpointSeconds, tookDamage);
            if (snapshot == null)
                return;

            RunSaveResult result = checkpointStore.Save(snapshot);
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
