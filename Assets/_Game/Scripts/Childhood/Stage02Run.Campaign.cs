using System;
using System.Collections.Generic;
using FamilyPortrait.Controls;
using FamilyPortrait.Core;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private FloorConfiguration campaignConfiguration;
        private int campaignFloor;
        private RunSnapshot floorHandoff;
        private bool waitForChapterReveal;
        private float revealControlAt;
        public bool IsSecondFloor => Floor?.IsSecondFloor == true;
        public bool IsThirdFloor => Floor?.IsThirdFloor == true;
        internal string FloorTitle => IsThirdFloor ? ChildhoodCampaign.ThirdTitle : IsSecondFloor ? "CHILDHOOD II" : "CHILDHOOD I";
        internal int CampaignSeed => Floor?.OriginalSeed ?? 0;
        internal bool IsDemoCampaign => ChildhoodCampaign.Demo || gameObject.scene.path != StartScene
#if UNITY_EDITOR
            || UnityEditor.SessionState.GetBool("FamilyPortrait.TestSingleFloor", false)
#endif
            ;
        private bool CanAdvanceCampaign => !IsDemoCampaign && !HistoryPractice && Challenge == null && Floor != null;
        internal bool AdvancesToSecondFloor => CanAdvanceCampaign && !IsSecondFloor && !IsThirdFloor;
        internal bool AdvancesToThirdFloor => CanAdvanceCampaign && IsSecondFloor;

        private int WholeRunCombatClears => (history?.priorFloorCombatClears ?? 0) +
            (Floor?.CountRegularClears() ?? 0);

        private void SelectCampaignFloor()
        {
            if (IsDemoCampaign || Challenge != null || ReplayRecipe != null ||
                requestedCheckpoint == null || requestedCheckpoint.PendingFloorIndex == 0)
                return;

            campaignFloor = requestedCheckpoint.PendingFloorIndex;
            string configurationPath = campaignFloor == 2 ? ChildhoodCampaign.ThirdConfiguration :
                requestedCheckpoint.HasFloorHandoff ? ChildhoodCampaign.SecondConfiguration :
                ChildhoodCampaign.SecondConfigurationForSavedBoss(requestedCheckpoint.boss?.templateId);
            campaignConfiguration = Resources.Load<FloorConfiguration>(configurationPath);
            if (requestedCheckpoint.HasFloorHandoff)
                floorHandoff = requestedCheckpoint;
            else
            {
                string earlierCatalog = configurationPath == ChildhoodCampaign.ThirdConfiguration
                    ? ChildhoodCampaign.BeforeArtThirdConfiguration
                    : configurationPath == ChildhoodCampaign.SecondConfiguration
                        ? ChildhoodCampaign.BeforeArtSecondConfiguration : null;
                string floorId = campaignFloor == 2 ? ChildhoodCampaign.ThirdFloorId : ChildhoodCampaign.SecondFloorId;
                // Older runs keep their exact graph and rewards while using updated room artwork.
                if (earlierCatalog != null && !MatchesSavedCampaignLayout(campaignConfiguration, requestedCheckpoint, floorId))
                {
                    var previous = Resources.Load<FloorConfiguration>(earlierCatalog);
                    if (MatchesSavedCampaignLayout(previous, requestedCheckpoint, floorId))
                        campaignConfiguration = previous;
                }
            }
        }

        private static bool MatchesSavedCampaignLayout(FloorConfiguration configuration, RunSnapshot saved, string floorId)
        {
            if (configuration == null || saved.boss?.eligibleTemplateIds == null)
                return false;
            var allowed = new HashSet<string>(saved.boss.eligibleTemplateIds, StringComparer.Ordinal);
            var modifiers = saved.modifierStateVersion == 0 ? FloorModifier.None : (FloorModifier)saved.initialModifierFlags;
            try
            {
                var layout = FloorGenerator.Generate(configuration, saved.seed, room => allowed.Contains(room.Identifier),
                    modifiers, saved.routeVersion != 0);
                return string.Equals(saved.layoutSignature,
                    FloorSession.ComputeCheckpointSignature(layout, floorId), StringComparison.Ordinal);
            }
            catch (FloorGenerationException)
            {
                return false;
            }
        }

        private ResourceRequest nextFloorRequest;
        private string NextFloorPath => AdvancesToThirdFloor
            ? ChildhoodCampaign.ThirdConfiguration : ChildhoodCampaign.SecondConfiguration;

        private void PrepareNextFloor()
        {
            if (nextFloorRequest != null || checkpointDisabled || checkpointStore == null ||
                !(AdvancesToSecondFloor || AdvancesToThirdFloor))
                return;
            // Keep the request local to this run. No generation, roll or save until the exit is used.
            nextFloorRequest = Resources.LoadAsync<FloorConfiguration>(NextFloorPath);
        }

        private bool TryAdvanceCampaign()
        {
            if (!CanFinishFloor || !(AdvancesToSecondFloor || AdvancesToThirdFloor))
                return false;
            bool school = AdvancesToThirdFloor;
            string nextTitle = school ? ChildhoodCampaign.ThirdTitle : "CHILDHOOD II";
            var next = nextFloorRequest is { isDone: true } ? nextFloorRequest.asset as FloorConfiguration : null;
            if (!next)
                next = Resources.Load<FloorConfiguration>(NextFloorPath);
            if (next == null || transition == null || checkpointDisabled || checkpointStore == null)
            {
                hud.Announce("ПЕРЕХОД НЕ УДАЛСЯ", "Не удалось подготовить следующий этаж. Сейв не изменён.", 3f);
                return true;
            }

            var snapshot = Floor.CaptureCheckpoint(checkpointSeconds, tookDamage);
            if (snapshot == null || snapshot.boss?.status != SavedBossStatus.Defeated)
                return false;
            snapshot.history = CaptureRunJournal();
            snapshot.difficulty = Difficulty;
            snapshot.difficultyRevision = DifficultyRules.Revision;
            snapshot.hardRewardUnlock = HardRewardsEnabled;
            snapshot.advanceToSecondFloor = !school;
            snapshot.advanceToThirdFloor = school;
            snapshot.handoffCombatClears = Floor.CountRegularClears();

            // Validate the next catalog before replacing the current safe save. The same seed,
            // starting modifiers and second-floor boss rule are used after reloading.
            try
            {
                int nextSeed = school ? ChildhoodCampaign.ThirdSeed(snapshot.RootSeed) :
                    ChildhoodCampaign.SecondSeed(snapshot.RootSeed);
                var layout = FloorGenerator.Generate(next, nextSeed,
                    template => school ? ChildhoodCampaign.AllowsThirdBoss(template) :
                        ChildhoodCampaign.AllowsSecondBoss(template, snapshot.boss.templateId),
                    (FloorModifier)snapshot.initialModifierFlags, true);
                if (layout.Rooms[0].Template.Environment == null || school && layout.UsedFallback)
                {
                    hud.Announce("ПЕРЕХОД НЕ УДАЛСЯ", "Не найдено стартовое помещение. Сейв не изменён.", 3f);
                    return true;
                }
            }
            catch (FloorGenerationException exception)
            {
                Debug.LogWarning(exception.Message, this);
                hud.Announce("ПЕРЕХОД НЕ УДАЛСЯ", "Следующий этаж не загрузился. Сейв не изменён.", 3f);
                return true;
            }

            var animation = FloorTransitionCatalog.Pick();
            if (!transition.LoadChapter(StartScene, () =>
                {
                    if (checkpointStore.Save(snapshot).Status != RunSaveStatus.Saved)
                        return false;
                    PendingRunCheckpoint.Set(snapshot);
                    return true;
                }, animation, FloorTitle, nextTitle, stageAudio != null ? stageAudio.TransitionMusicOutput : null,
                () => stageAudio?.StopForFloorTransition()))
            {
                hud.Announce("ПЕРЕХОД НЕ УДАЛСЯ", "Не удалось обновить сохранение. Попробуй ещё раз.", 3f);
                return true;
            }
            current.Boss?.MemoryExit?.EnterMemory(frame, animation);
            leaving = true;
            FlushProfileLedger();
            GameControls.StopRumble();
            combat.SetControlEnabled(false);
            health.DamageEnabled = false;
            combat.SetRoomBattle(false);
            projectiles?.Clear();
            stageAudio?.FadeOut();
            hud.gameObject.SetActive(false);
            return true;
        }

        private Stage02Room RestoreCampaignHandoff(RunSnapshot carried)
        {
            if (!(IsSecondFloor && carried.advanceToSecondFloor || IsThirdFloor && carried.advanceToThirdFloor) ||
                carried.history == null || !combat.CanRestoreCheckpoint(carried.player))
            {
                checkpointDisabled = true;
                return null;
            }
            checkpointSeconds = carried.elapsedSeconds;
            tookDamage = carried.tookDamage;
            resumedCheckpoint = true;
            combat.RestoreCheckpoint(carried.player);
            RestoreRunJournal(carried.history);
            history.floorIndex = IsThirdFloor ? 2 : 1;
            history.completedFloorIds = IsThirdFloor
                ? new[] { ChildhoodCampaign.FirstFloorId, ChildhoodCampaign.SecondFloorId }
                : new[] { ChildhoodCampaign.FirstFloorId };
            history.priorFloorVisited = history.visited;
            history.priorFloorCleared = history.cleared;
            history.priorFloorCombatClears += carried.handoffCombatClears;
            // The final card should name the boss encountered on the active floor, not the prior one.
            history.bossId = null;
            history.bossDefeated = false;
            return Floor.CurrentRoomComponent;
        }

        private void CompleteCampaignArrival()
        {
            transition?.RevealChapter();
            combat.SetControlEnabled(false);
            waitForChapterReveal = true;
            hud.Announce(FloorTitle, string.Empty, 3.2f);
            MarkCheckpointDirty();
            SaveStableCheckpoint();
        }

        private void AwardCampaignArrival(RunSnapshot stable)
        {
            if (stable == null || floorHandoff == null || stable.FloorIndex != floorHandoff.PendingFloorIndex)
                return;
            bool undamaged = !floorHandoff.tookDamage;
            bool lowHealth = floorHandoff.player.health <= 1f;
            floorHandoff = null;
            if (stable.IsThirdFloor)
            {
                ProfileProgress.CompletedChildhoodSecondFloor();
                ProfileProgress.ReachedSchoolFirstFloor();
            }
            else
            {
                ProfileProgress.FloorCompleted(undamaged);
                ProfileProgress.DifficultyFloorCompleted(Difficulty, undamaged, lowHealth);
                ProfileProgress.ReachedChildhoodSecondFloor();
            }
        }
    }
}
