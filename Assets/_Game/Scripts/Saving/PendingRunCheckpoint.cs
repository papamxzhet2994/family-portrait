using UnityEngine;

namespace FamilyPortrait.Saving
{
    // One hand-off between scenes. Opening Childhood directly does not resume a saved run.
    public static class PendingRunCheckpoint
    {
        public const string ChildhoodScene = "Assets/_Game/Scenes/Childhood.unity";
        private static RunSnapshot next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => next = null;

        public static void Set(RunSnapshot snapshot) => next = snapshot;

        public static RunSnapshot Consume()
        {
            RunSnapshot result = next;
            next = null;
            return result;
        }
    }
}
