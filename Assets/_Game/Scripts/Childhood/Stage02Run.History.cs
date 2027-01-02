using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        internal RunReport ReplayRecipe { get; private set; }
        internal RunReport ResultReport { get; private set; }
        private RunReport history;
        private RunCombatTelemetry historyCombat;
        private bool debugRun;
        private bool HistoryPractice => ReplayRecipe != null || dailyTicket?.Practice == true || debugRun;
        internal string RunModeStatus => DailyRecipe != null ? DailyHeading : ReplayRecipe != null
            ? "Повтор сида · вне рекордов" + (ChallengeStatus != null ? "   ·   " + ChallengeStatus : "")
            : ChallengeStatus;

        private void BeginRunJournal()
        {
            if (Floor == null || history != null)
                return;
            history = new RunReport
            {
                id = dailyTicket?.AttemptId ?? Guid.NewGuid().ToString("N"),
                dailyRecipe = DailyRecipe,
                startedUtcTicks = DateTime.UtcNow.Ticks,
                seed = CampaignSeed,
                difficulty = Difficulty,
                difficultyRevision = DifficultyRules.Revision,
                hardRewardUnlock = HardRewardsEnabled,
                challengeId = Challenge?.Id,
                challengeRevision = Challenge?.Revision ?? 0,
                practice = HistoryPractice,
                partialHistory = resumedCheckpoint
            };
            Floor.FillRunRecipe(history);
        }

        internal void MarkDebugRun()
        {
            if (debugRun)
                return;
            debugRun = true;
            checkpointDisabled = true;
            ProfileProgress.SuppressOrdinaryRunStats = true;
            if (history != null)
                history.practice = true;
        }

        private void RestoreRunJournal(RunReport saved)
        {
            if (saved == null)
                return;
            history = saved.Clone();
            historyCombat?.Restore(history.damageDealt, history.damageTaken, history.lastAttackerId,
                history.deathReason, history.kills);
        }

        internal void RecordRunSecret(string id)
        {
            if (history != null)
                history.secretIds = AddUnique(history.secretIds, id);
        }

        private void RecordRunActiveItem(string id)
        {
            if (history != null)
                history.collectedActiveIds = AddUnique(history.collectedActiveIds, id);
        }

        private void RecordEncounteredBoss(BossEncounter boss)
        {
            if (history != null && boss != null)
                history.bossId = boss.EncounterId;
        }

        private RunReport CaptureRunJournal()
        {
            if (history == null || Floor == null)
                return null;
            var stamp = history.Clone();
            stamp.seconds = checkpointSeconds;
            stamp.modifiers = (int)Floor.ActiveModifiers;
            stamp.bossDefeated = Floor.RunJournalBossDefeated;
            stamp.damageDealt = historyCombat?.DamageDealt ?? 0f;
            stamp.damageTaken = historyCombat?.DamageTaken ?? 0f;
            stamp.lastAttackerId = historyCombat?.LastAttackerId;
            stamp.deathReason = historyCombat?.DeathReason;
            stamp.kills = historyCombat?.Kills ?? 0;
            stamp.visited = stamp.priorFloorVisited;
            stamp.cleared = stamp.priorFloorCleared;
            foreach (var room in Floor.Layout.Rooms)
            {
                if (Floor.Status(room) == FloorSession.Visit.Unvisited)
                    continue;
                stamp.visited++;
                if (Floor.Status(room) == FloorSession.Visit.Cleared)
                    stamp.cleared++;
            }
            if (DailyRecipe != null)
                Floor.FillDailyCounts(stamp);
            var actor = combat.CaptureCheckpoint();
            stamp.itemIds = actor.itemIds;
            stamp.mutationIds = combat.VisibleRunMutations();
            stamp.activeItemId = actor.activeItemId;
            stamp.activeCharges = actor.activeCharges;
            int companions = Challenge?.CompanionCount ?? 0;
            stamp.companionIds = new string[companions];
            for (int i = 0; i < companions; i++)
                stamp.companionIds[i] = i % 2 == 0 ? "toy-rabbit" : "plush-fox";
            PlayerStatValues stats = combat.Stats;
            stamp.build = new RunBuildStats
            {
                health = actor.health, maxHealth = actor.maxHealth,
                coins = actor.coins, giftSpent = combat.SisterGiftSpent,
                damage = stats.Damage, fireRate = stats.FireRate, moveSpeed = stats.MoveSpeed,
                projectileSpeed = stats.ProjectileSpeed, range = stats.Range, radius = stats.Radius,
                spread = stats.Spread, knockback = stats.Knockback, invulnerability = stats.Invulnerability, effectChance = stats.EffectChance,
                impulses = stats.Impulses
            };
            return stamp;
        }

        private void CloseRunJournal(RunOutcome outcome)
        {
            if (ResultReport != null)
                return;
            var final = CaptureRunJournal();
            if (final == null)
                return;
            final.outcome = outcome;
            final.endedUtcTicks = DateTime.UtcNow.Ticks;
            if (outcome != RunOutcome.Defeat)
            {
                final.deathReason = outcome == RunOutcome.Abandoned ? "abandoned" : null;
                final.lastAttackerId = null;
            }
            else
            {
                if (string.IsNullOrEmpty(final.deathReason))
                    final.deathReason = "unknown";
                if (final.deathReason is "time-limit" or "unplayable")
                    final.lastAttackerId = null;
            }
            ResultReport = final;
            if (DailyRecipe != null)
            {
                final.dailyScore = DailyRunRules.Score(final);
                PersistDailyTerminal();
                return;
            }
            if (!final.practice)
                ProfileProgress.RecordRunReport(final);
        }

        internal static void ArchiveAbandonedCheckpoint(RunSnapshot saved)
        {
            if (saved?.history == null || !saved.history.IsValidCheckpoint())
                return;
            var final = saved.history.Clone();
            final.seconds = saved.elapsedSeconds;
            final.outcome = RunOutcome.Abandoned;
            final.endedUtcTicks = DateTime.UtcNow.Ticks;
            final.deathReason = "abandoned";
            final.lastAttackerId = null;
            ProfileProgress.RecordRunReport(final);
        }

        private static string[] AddUnique(string[] source, string id)
        {
            if (string.IsNullOrEmpty(id) || Array.IndexOf(source, id) >= 0 || source.Length >= 128)
                return source;
            var result = new string[source.Length + 1];
            Array.Copy(source, result, source.Length);
            result[source.Length] = id;
            return result;
        }
    }
}
