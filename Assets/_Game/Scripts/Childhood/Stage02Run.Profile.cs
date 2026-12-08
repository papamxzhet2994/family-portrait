using FamilyPortrait.Progression;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Run
    {
        private bool resumedCheckpoint;
        private float pendingProfileSeconds, bossProfileSeconds;

        private void TickProfileLedger()
        {
            // This method is called only from the unpaused, live game loop.
            float step = Time.deltaTime;
            if (step <= 0f)
                return;
            pendingProfileSeconds += step;
            if (current?.Boss != null && current.State == Stage02Room.Progress.Active &&
                !current.Boss.IntroActive)
                bossProfileSeconds += step;
            if (pendingProfileSeconds >= 15f)
                FlushProfileLedger();
        }

        private void FlushProfileLedger()
        {
            if (pendingProfileSeconds > 0f)
            {
                ProfileProgress.AddActiveTime(pendingProfileSeconds);
                pendingProfileSeconds = 0f;
            }
            ProfileProgress.FlushStatistics();
        }

        private void OnApplicationQuit()
        {
            if (!started)
                return;
            if (!leaving)
            {
                if (RankedDaily && (Dead || Completed))
                    PersistDailyTerminal();
                else
                    SaveStableCheckpoint();
            }
            FlushProfileLedger();
        }
    }
}
