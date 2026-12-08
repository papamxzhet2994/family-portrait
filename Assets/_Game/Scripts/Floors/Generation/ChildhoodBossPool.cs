using System;

namespace FamilyPortrait.Floors
{
    [Flags]
    public enum ChildhoodBossUnlocks
    {
        None = 0,
        NoSignal = 1,
        MrCuddles = 2
    }

    public static class ChildhoodBossPool
    {
        public static ChildhoodBossUnlocks FromProgress(bool defeatedBigMouth, bool clearedRehearsal) =>
            (defeatedBigMouth ? ChildhoodBossUnlocks.NoSignal : ChildhoodBossUnlocks.None) |
            (clearedRehearsal ? ChildhoodBossUnlocks.MrCuddles : ChildhoodBossUnlocks.None);

        public static bool Allows(this ChildhoodBossUnlocks unlocks, RoomTemplate template) =>
            template.Identifier switch
            {
                "no-signal-arena" => (unlocks & ChildhoodBossUnlocks.NoSignal) != 0,
                "mr-cuddles-arena" => (unlocks & ChildhoodBossUnlocks.MrCuddles) != 0,
                _ => true
            };

#if UNITY_EDITOR
        public const string PreviewSceneName = "ChildhoodFloorPreview";
        public const string PreviewOverrideKey = "FamilyPortrait.FloorPreview.BossUnlocks";
#endif
    }
}
