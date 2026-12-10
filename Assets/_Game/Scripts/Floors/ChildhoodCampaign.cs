namespace FamilyPortrait.Floors
{
    public static class ChildhoodCampaign
    {
        public const string DemoSymbol = "FAMILY_PORTRAIT_CHILDHOOD_DEMO";
        public const string FirstFloorId = "childhood-i", SecondFloorId = "childhood-ii", ThirdFloorId = "school-i";
        public const string SecondConfiguration = "ChildhoodII/ChildhoodIIFloor";
        public const string ThirdConfiguration = "SchoolI/SchoolIFloor";
        public const string BeforeArtThirdConfiguration = "SchoolI/SchoolIFloorBeforeArt";
        public const string ThirdArena = "school1-assembly-hall";
        public const string ThirdTitle = "SCHOOL I";
        public static bool AllowsThirdBoss(RoomTemplate room) => room.Identifier == ThirdArena;
        internal const string BeforeArtSecondConfiguration = "ChildhoodII/ChildhoodIIFloorBeforeArt";
        public const string LegacySecondConfiguration = "ChildhoodII/ChildhoodIIFloorLegacy";
        public const string SecondNoSignal = "ch2-static-archive", SecondCuddles = "ch2-nursery-stage";

        public static string SecondConfigurationForSavedBoss(string templateId) =>
            templateId is "dinner-arena" or "no-signal-arena" or "mr-cuddles-arena"
                ? LegacySecondConfiguration : SecondConfiguration;

        public const string PuppetMasterArena = "ch2-puppet-master", OtherMeArena = "ch2-other-me",
            UninvitedArena = "ch2-uninvited";

        public static bool IsNewSecondBoss(string id) =>
            id is PuppetMasterArena or OtherMeArena or UninvitedArena;

        // A new campaign handoff uses only the new cast. Continue uses the exact eligible list
        // recorded in the save, including the two previous second-floor encounters.
        public static bool AllowsSecondBoss(RoomTemplate room, string previousTemplate) =>
            IsNewSecondBoss(room.Identifier);
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
        public const bool Demo = true;
#else
        public const bool Demo = false;
#endif

        // Do not advance the global random stream or change any of the first-floor seeds.
        public static int SecondSeed(int runSeed) => unchecked((int)
            FloorRoutePlan.RollForRoom(runSeed, 0, 0xC8192A6Du));

        public static int ThirdSeed(int runSeed) => unchecked((int)
            FloorRoutePlan.RollForRoom(runSeed, 0, 0x5C40011Bu));
    }
}
