using FamilyPortrait.Challenges;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private DailyRunLaunch.Ticket dailyTicket;
        private bool dailyTerminalSaved;
        private float nextDailyTerminalSave;

        internal DailyRunRecipe DailyRecipe => dailyTicket?.Recipe;
        internal bool RankedDaily => dailyTicket != null && !HistoryPractice;
        internal string DailyHeading => DailyRecipe == null ? null :
            $"Daily Run · {DailyRunRules.Date(DailyRecipe.day):dd.MM.yyyy} UTC" +
                (HistoryPractice ? " · вне зачёта" : "");

        private void PersistDailyTerminal()
        {
            if (!RankedDaily || dailyTerminalSaved || ResultReport == null ||
                ResultReport.deathReason == "unplayable")
                return;
            nextDailyTerminalSave = Time.unscaledTime + 2f;
            // Publish the score to the local album first. If the process
            // dies before cleanup, the terminal album entry owns the ticket.
            if (!ProfileProgress.CompleteDailyAttempt(ResultReport))
                return;
            dailyTerminalSaved = true;
            TryDeleteRunCheckpoint();
        }
    }
}
