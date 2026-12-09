namespace FamilyPortrait.Floors
{
    public static class ChildhoodCampaign
    {
        public const string DemoSymbol = "FAMILY_PORTRAIT_CHILDHOOD_DEMO";
        public const string FirstFloorId = "childhood-i", SecondFloorId = "childhood-ii";
        public const string SecondConfiguration = "ChildhoodII/ChildhoodIIFloor";
        internal const string BeforeArtSecondConfiguration = "ChildhoodII/ChildhoodIIFloorBeforeArt";
        public const string LegacySecondConfiguration = "ChildhoodII/ChildhoodIIFloorLegacy";
        public const string SecondNoSignal = "ch2-static-archive", SecondCuddles = "ch2-nursery-stage";

        public static string SecondConfigurationForSavedBoss(string templateId) =>
            templateId is "dinner-arena" or "no-signal-arena" or "mr-cuddles-arena"
                ? LegacySecondConfiguration : SecondConfiguration;

        // Both existing encounters are campaign content even on a fresh profile. Floor I's
        // unlocks, results and preview remain untouched. Freeze this new pool in the II save.
        public static bool AllowsSecondBoss(RoomTemplate room, string previousTemplate) =>
            room.Identifier switch
            {
                SecondNoSignal => previousTemplate != "no-signal-arena",
                SecondCuddles => previousTemplate != "mr-cuddles-arena",
                _ => false
            };
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
        public const bool Demo = true;
#else
        public const bool Demo = false;
#endif

        // Do not advance the global random stream or change any of the first-floor seeds.
        public static int SecondSeed(int runSeed) => unchecked((int)
            FloorRoutePlan.RollForRoom(runSeed, 0, 0xC8192A6Du));
    }
}
