namespace FamilyPortrait.Progression
{
    // Stable keys shared by profile facts, run loadout and the regular reward catalogue.
    public static class ExpansionItemProgress
    {
        public const string First = "first_distorted_signal";
        public const string Six = "six_distorted_signals";
        public const string Complete = "all_distorted_signals";

        internal static readonly string[] Ids =
        {
            "sound_collapse", "screaming_mirror", "broken_frequency", "nervous_system", "dead_channel",
            "inner_demons", "pressure_point", "damaged_eardrum", "aftershock", "uncontrolled_anger",
            "dead_pixels", "memory_loss"
        };
    }
}
