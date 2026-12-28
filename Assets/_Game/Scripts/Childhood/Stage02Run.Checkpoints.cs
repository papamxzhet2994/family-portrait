using FamilyPortrait.Saving;
using FamilyPortrait.Challenges;
using FamilyPortrait.Progression;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private RunSaveStore checkpointStore;
        private RunSnapshot requestedCheckpoint, lastStableCheckpoint;
        private float nextTimerFlush;
        private bool checkpointDirty, checkpointDisabled, checkpointFailureLogged;
        private float checkpointSeconds, checkpointRetryAfter;
        // Read-only values for the paused run's journal; use the existing checkpoint clock.
        internal int ElapsedRunSeconds => Mathf.Max(0, Mathf.FloorToInt(checkpointSeconds));
        internal int ClearedCombatRooms => WholeRunCombatClears;

#if UNITY_EDITOR
        public const string EditorPreviewFloorKey = "FamilyPortrait.FloorPreview.CampaignFloor";
        public const string EditorPreviewScenePath = "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity";
#endif

        private void PrepareRunCheckpoint()
        {
            bool inChildhood = gameObject.scene.path == PendingRunCheckpoint.ChildhoodScene;
            RunDifficulty launchMode = inChildhood ? PendingRunDifficulty.Consume() : RunDifficulty.Normal;
            if (!inChildhood)
                MarkDebugRun();
#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            // A one-shot request from the developer menu. It can only select a
            // later floor in the isolated preview scene, never in the campaign
            // or Continue. No pending checkpoint or profile reward is consumed.
            int previewFloor = UnityEditor.SessionState.GetInt(EditorPreviewFloorKey, 0);
            UnityEditor.SessionState.EraseInt(EditorPreviewFloorKey);
            if (!inChildhood && gameObject.scene.path == EditorPreviewScenePath && previewFloor is 1 or 2)
            {
                campaignFloor = previewFloor;
                campaignConfiguration = Resources.Load<FloorConfiguration>(previewFloor == 2
                    ? ChildhoodCampaign.ThirdConfiguration : ChildhoodCampaign.SecondConfiguration);
                checkpointDisabled = true;
            }
#endif
            if (inChildhood)
            {
                ReplayRecipe = RunHistoryReplay.Consume();
                if (ReplayRecipe != null)
                {
                    Difficulty = ReplayRecipe.difficulty;
                    HardRewardsEnabled = Difficulty == RunDifficulty.Hard && ReplayRecipe.hardRewardUnlock;
                    Challenge = ChallengeCatalog.Find(ReplayRecipe.challengeId);
                    ChallengeSeed = ReplayRecipe.seed;
                    checkpointDisabled = true;
                    return;
                }
                dailyTicket = DailyRunLaunch.Consume();
                if (dailyTicket != null)
                {
                    Challenge = ChallengeDefinition.CreateDaily(DailyRecipe);
                    ChallengeSeed = DailyRecipe.seed;
                    requestedCheckpoint = dailyTicket.Snapshot;
                    checkpointDisabled = dailyTicket.Practice;
                }
                else
                {
                    Challenge = ChallengeLaunch.Consume(out int seed, out var saved);
                    ChallengeSeed = seed;
                    requestedCheckpoint = Challenge != null ? saved : PendingRunCheckpoint.Consume();
                }
                if (requestedCheckpoint != null && !string.Equals(requestedCheckpoint.challengeId ?? "",
                        Challenge?.Id ?? "", System.StringComparison.Ordinal))
                {
                    requestedCheckpoint = null;
                    checkpointDisabled = true;
                }
                Difficulty = Challenge != null ? RunDifficulty.Normal : (requestedCheckpoint?.difficulty ?? launchMode);
                HardRewardsEnabled = Difficulty == RunDifficulty.Hard &&
                    (requestedCheckpoint?.hardRewardUnlock ?? ProfileProgress.HardRewardsUnlocked);
                SelectCampaignFloor();
                if (requestedCheckpoint != null && floorHandoff == null)
                    floor?.PrepareCheckpoint(requestedCheckpoint);
            }
            if (!RunSaveStore.RuntimeEnabled || !inChildhood)
            {
                checkpointDisabled = true;
                return;
            }

            checkpointStore = DailyRecipe != null ? RunSaveStore.ForDaily(DailyRecipe.day) :
                Challenge != null ? RunSaveStore.ForChallenge(Challenge.Id) : RunSaveStore.ForCurrentProfile();
            if (requestedCheckpoint != null)
                return;

            // Opening a scene or developer preview directly must not replace the player's real run.
            checkpointDisabled |= checkpointStore.Load().Status != RunSaveStatus.NotFound;
        }

        private Stage02Room RestoreRunCheckpoint()
        {
            if (floorHandoff != null)
            {
                requestedCheckpoint = null;
                return RestoreCampaignHandoff(floorHandoff);
            }
            if (requestedCheckpoint == null)
                return Floor?.CurrentRoomComponent ?? rooms[0];

            RunSnapshot requested = requestedCheckpoint;
            requestedCheckpoint = null;
            if (Floor != null && floor.TryRestoreCheckpoint(requested, out Stage02Room restored))
            {
                checkpointSeconds = requested.elapsedSeconds;
                resumedCheckpoint = true;
                tookDamage = requested.tookDamage;
                lastStableCheckpoint = requested;
                RestoreRunJournal(requested.history);
                if (requested.IsThirdFloor)
                {
                    ProfileProgress.CompletedChildhoodSecondFloor();
                    ProfileProgress.ReachedSchoolFirstFloor();
                }
                else if (requested.IsSecondFloor)
                    ProfileProgress.ReachedChildhoodSecondFloor();
                if (Challenge != null)
                {
                    challengeBossTime = requested.boss.status == SavedBossStatus.Defeated
                        ? requested.challengeBossDefeatedAt : -1f;
                }
                return restored;
            }

            checkpointDisabled = true;
            hud.Announce("ЗАБЕГ НЕ ВОССТАНОВЛЕН",
                "Сохранение не подходит этой сборке. Открыта спальня; старый файл не изменён.", 5f);
            if (requested.FloorIndex > 0)
                return null;
            return Floor?.CurrentRoomComponent ?? rooms[0];
        }

        internal void MarkCheckpointDirty() => checkpointDirty = true;

        private void TickRunCheckpoint()
        {
            checkpointSeconds += Time.deltaTime;
            bool timedFlush = !checkpointDisabled && lastStableCheckpoint != null &&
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
                lastStableCheckpoint;
            if (snapshot == null)
                return;
            // Do not save an active encounter. Only carry elapsed time forward on its last safe snapshot.
            snapshot.elapsedSeconds = Mathf.Max(snapshot.elapsedSeconds, checkpointSeconds);
            snapshot.tookDamage |= tookDamage;
            if (safe)
                snapshot.history = CaptureRunJournal();
            else if (snapshot.history != null)
            {
                snapshot.history.seconds = snapshot.elapsedSeconds;
                // No unsafe kills/rewards survive a resume. Keep the accrued
                // Daily damage penalty, even if the room itself will restart.
                if (RankedDaily && historyCombat != null)
                    snapshot.history.damageTaken = Mathf.Max(snapshot.history.damageTaken, historyCombat.DamageTaken);
            }
            snapshot.difficulty = Difficulty;
            snapshot.difficultyRevision = DifficultyRules.Revision;
            snapshot.hardRewardUnlock = HardRewardsEnabled;
            snapshot.challengeId = Challenge?.Id;
            snapshot.challengeRevision = Challenge?.Revision ?? 0;
            if (safe)
                snapshot.challengeBossDefeatedAt = Mathf.Max(0f, challengeBossTime);
            nextTimerFlush = Time.unscaledTime + 5f;
            RunSaveResult result = checkpointStore.Save(snapshot);
            if (result.Status == RunSaveStatus.Saved)
            {
                lastStableCheckpoint = snapshot;
                AwardCampaignArrival(snapshot);
                if (RankedDaily)
                    ProfileProgress.MarkDailyCheckpoint(DailyRecipe.day, dailyTicket.AttemptId);
            }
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
