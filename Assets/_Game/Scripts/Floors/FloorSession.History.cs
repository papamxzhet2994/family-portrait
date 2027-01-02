using System;
using System.Linq;
using FamilyPortrait.Saving;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private RunReport replayRecipe;

        internal bool RunJournalBossDefeated => Layout != null && instances != null &&
            Layout.Rooms.Any(room => room.Kind == RoomKind.Boss && instances[room.Id]?.Combat.Boss?.Cleared == true);

        internal void FillDailyCounts(RunReport report)
        {
            report.dailyCombatClears = 0;
            report.routeTrials = 0;
            foreach (var room in Layout.Rooms)
            {
                var entry = instances[room.Id];
                if (entry?.State != Visit.Cleared)
                    continue;
                bool rehearsal = entry.Combat.IsChallenge;
                if (room.Kind == RoomKind.Combat || rehearsal)
                    report.dailyCombatClears++;
                if (entry.RouteTrialWon)
                    report.routeTrials++;
                if (rehearsal)
                    report.routeTrials++;
            }
        }

        internal void FillRunRecipe(RunReport report)
        {
            EnsureLayoutIdentity();
            report.layoutSignature = checkpointSignature;
            report.bossTemplateId = bossTemplateForCheckpoint;
            report.eligibleBossTemplateIds = (string[])checkpointBossPool.Clone();
            report.roomFormatVersion = roomFormatVersion;
            report.encounterVersion = encounterVersion;
            report.itemRecipeVersion = itemRecipeVersion;
            report.routeVersion = routeVersion;
            report.initialModifiers = (int)InitialModifiers;
            report.seedRecipe = !string.IsNullOrEmpty(report.bossTemplateId) && checkpointBossPool.Length > 0;
        }

        private FloorLayout GenerateReplayLayout(FloorConfiguration source, int seed)
        {
            checkpointBossPool = (string[])replayRecipe.eligibleBossTemplateIds.Clone();
            var allowed = new System.Collections.Generic.HashSet<string>(checkpointBossPool, StringComparer.Ordinal);
            FloorLayout layout = FloorGenerator.Generate(source, seed, template => allowed.Contains(template.Identifier),
                InitialModifiers, routeVersion != 0);
            string boss = layout.Rooms.FirstOrDefault(room => room.Kind == RoomKind.Boss)?.Template.Identifier;
            return string.Equals(boss, replayRecipe.bossTemplateId, StringComparison.Ordinal) ? layout : null;
        }
    }
}
