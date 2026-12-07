using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Room
    {
        internal void RestoreCleared(Transform player, bool bossRewardTaken)
        {
            // No callbacks, achievements or rewards from CompleteCombat during a load.
            Remaining = 0;
            State = Progress.Cleared;
            nextWaveAt = -1f;
            foreach (var actor in enemies)
                if (actor != null)
                    actor.gameObject.SetActive(false);
            if (waves != null)
                foreach (var wave in waves)
                    foreach (var actor in wave)
                        if (actor != null)
                            actor.gameObject.SetActive(false);
            if (bell != null)
                bell.Ring();
            foreach (var door in doors)
                if (door != null)
                    door.SetState(DoorState.Open, false);
            Boss?.RestoreCheckpoint(player, bossRewardTaken);
        }
    }
}
