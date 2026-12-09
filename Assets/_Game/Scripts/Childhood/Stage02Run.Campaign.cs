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
        private FloorConfiguration secondConfiguration;
        private RunSnapshot floorHandoff;
        private float revealControlAt;
        public bool IsSecondFloor => Floor?.IsSecondFloor == true;
        internal string FloorTitle => IsSecondFloor ? "CHILDHOOD II" : "CHILDHOOD I";
        internal int CampaignSeed => Floor?.OriginalSeed ?? 0;
        internal bool IsDemoCampaign => ChildhoodCampaign.Demo || gameObject.scene.path != StartScene
#if UNITY_EDITOR
            || UnityEditor.SessionState.GetBool("FamilyPortrait.TestSingleFloor", false)
#endif
            ;
        internal bool AdvancesToSecondFloor => !IsDemoCampaign && !IsSecondFloor &&
            !HistoryPractice && Challenge == null && Floor != null;

        private int WholeRunCombatClears => (history?.priorFloorCombatClears ?? 0) +
            (Floor?.CountRegularClears() ?? 0);

        private void SelectCampaignFloor()
        {
            if (IsDemoCampaign || Challenge != null || ReplayRecipe != null ||
                requestedCheckpoint == null ||
                !(requestedCheckpoint.IsSecondFloor || requestedCheckpoint.advanceToSecondFloor))
                return;
            string configurationPath = requestedCheckpoint.advanceToSecondFloor
                ? ChildhoodCampaign.SecondConfiguration
                : ChildhoodCampaign.SecondConfigurationForSavedBoss(requestedCheckpoint.boss?.templateId);
            secondConfiguration = Resources.Load<FloorConfiguration>(configurationPath);
            if (secondConfiguration != null && requestedCheckpoint.advanceToSecondFloor)
                floorHandoff = requestedCheckpoint;
            else if (configurationPath == ChildhoodCampaign.SecondConfiguration &&
                !MatchesSecondFloorLayout(secondConfiguration, requestedCheckpoint))
            {
                // Older runs may have reached II before the art catalogue was expanded.
                // Match the exact layout, not just the boss or seed, before choosing that catalogue.
                var previous = Resources.Load<FloorConfiguration>(ChildhoodCampaign.BeforeArtSecondConfiguration);
                if (MatchesSecondFloorLayout(previous, requestedCheckpoint))
                    secondConfiguration = previous;
            }
        }

        private static bool MatchesSecondFloorLayout(FloorConfiguration configuration, RunSnapshot saved)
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
                    FloorSession.ComputeCheckpointSignature(layout, ChildhoodCampaign.SecondFloorId), StringComparison.Ordinal);
            }
            catch (FloorGenerationException)
            {
                return false;
            }
        }

        private bool TryAdvanceCampaign()
        {
            var next = Resources.Load<FloorConfiguration>(ChildhoodCampaign.SecondConfiguration);
            if (next == null || transition == null || checkpointDisabled || checkpointStore == null)
            {
                hud.Announce("ЛЮК НЕ ОТКРЫЛСЯ", "Не удалось подготовить следующий этаж. Сейв не изменён.", 3f);
                return true;
            }

            var snapshot = Floor.CaptureCheckpoint(checkpointSeconds, tookDamage);
            if (snapshot == null || snapshot.boss?.status != SavedBossStatus.Defeated)
                return false;
            snapshot.history = CaptureRunJournal();
            snapshot.difficulty = Difficulty;
            snapshot.difficultyRevision = DifficultyRules.Revision;
            snapshot.hardRewardUnlock = HardRewardsEnabled;
            snapshot.advanceToSecondFloor = true;
            snapshot.handoffCombatClears = Floor.CountRegularClears();

            // Validate the next catalog before replacing the current safe save. The same seed,
            // starting modifiers and second-floor boss rule are used after reloading.
            try
            {
                var layout = FloorGenerator.Generate(next, ChildhoodCampaign.SecondSeed(snapshot.seed),
                    template => ChildhoodCampaign.AllowsSecondBoss(template, snapshot.boss.templateId), (FloorModifier)snapshot.initialModifierFlags,
                    true);
                if (layout.Rooms[0].Template.Environment == null)
                {
                    hud.Announce("ЛЮК НЕ ОТКРЫЛСЯ", "Не найдено помещение за люком. Сейв не изменён.", 3f);
                    return true;
                }
            }
            catch (FloorGenerationException exception)
            {
                Debug.LogWarning(exception.Message, this);
                hud.Announce("ЛЮК НЕ ОТКРЫЛСЯ", "Следующий этаж не загрузился. Сейв не изменён.", 3f);
                return true;
            }

            var animation = FloorTransitionCatalog.Pick();
            if (!transition.LoadChapter(StartScene, () =>
                {
                    if (checkpointStore.Save(snapshot).Status != RunSaveStatus.Saved)
                        return false;
                    PendingRunCheckpoint.Set(snapshot);
                    return true;
                }, animation, FloorTitle, "CHILDHOOD II", stageAudio != null ? stageAudio.TransitionMusicOutput : null,
                () => stageAudio?.StopForFloorTransition()))
            {
                hud.Announce("ЛЮК НЕ ОТКРЫЛСЯ", "Не удалось обновить сохранение. Попробуй ещё раз.", 3f);
                return true;
            }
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
            if (!IsSecondFloor || carried.history == null || !combat.CanRestoreCheckpoint(carried.player))
            {
                checkpointDisabled = true;
                return null;
            }
            checkpointSeconds = carried.elapsedSeconds;
            tookDamage = carried.tookDamage;
            resumedCheckpoint = true;
            combat.RestoreCheckpoint(carried.player);
            RestoreRunJournal(carried.history);
            history.floorIndex = 1;
            history.completedFloorIds = new[] { ChildhoodCampaign.FirstFloorId };
            history.priorFloorVisited = history.visited;
            history.priorFloorCleared = history.cleared;
            history.priorFloorCombatClears = carried.handoffCombatClears;
            // The final card should name the boss encountered on the active floor, not the prior one.
            history.bossId = null;
            history.bossDefeated = false;
            return Floor.CurrentRoomComponent;
        }

        private void CompleteCampaignArrival()
        {
            transition?.RevealChapter();
            combat.SetControlEnabled(false);
            revealControlAt = Time.unscaledTime + 1.3f;
            hud.Announce(FloorTitle, "За люком", 3.2f);
            MarkCheckpointDirty();
            SaveStableCheckpoint();
        }

        private void AwardCampaignArrival(RunSnapshot stable)
        {
            if (stable?.IsSecondFloor != true || floorHandoff == null)
                return;
            bool undamaged = !floorHandoff.tookDamage;
            bool lowHealth = floorHandoff.player.health <= 1f;
            floorHandoff = null;
            ProfileProgress.FloorCompleted(undamaged);
            ProfileProgress.DifficultyFloorCompleted(Difficulty, undamaged, lowHealth);
            ProfileProgress.ReachedChildhoodSecondFloor();
        }
    }
}
