using FamilyPortrait.Difficulty;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private DifficultyDefinition difficulty;
        internal void SetDifficultyRules(DifficultyDefinition rules) => difficulty = rules;
        internal int BandagePrice => 2 + (TacticalBalance ? difficulty?.TacticalShopSurcharge ?? 1 : difficulty?.ShopSurcharge ?? 0);
        internal float BandageHealing => TacticalBalance ? 1f : 2f;
    }
}
