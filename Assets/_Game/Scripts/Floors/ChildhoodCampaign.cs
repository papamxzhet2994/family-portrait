namespace FamilyPortrait.Floors
{
    public static class ChildhoodCampaign
    {
        public const string DemoSymbol = "FAMILY_PORTRAIT_CHILDHOOD_DEMO";
        public const string FirstFloorId = "childhood-i", SecondFloorId = "childhood-ii";
        public const string SecondConfiguration = "ChildhoodII/ChildhoodIIFloor";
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
