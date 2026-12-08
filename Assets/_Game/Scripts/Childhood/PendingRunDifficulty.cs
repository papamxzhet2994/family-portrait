using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static class PendingRunDifficulty
    {
        private static RunDifficulty next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => next = RunDifficulty.Normal;

        internal static void Set(RunDifficulty difficulty) =>
            next = difficulty == RunDifficulty.Hard ? RunDifficulty.Hard : RunDifficulty.Normal;

        internal static RunDifficulty Consume()
        {
            RunDifficulty value = next;
            Reset();
            return value;
        }
    }
}
