using System;

namespace FamilyPortrait.Floors
{
    internal static class CampaignRewardPolicy
    {
        internal enum Pool { BaseCommon, ExpansionCommon, BaseRare, ExpansionRare }

        internal static Pool Select(int seed, int contentSeed, bool treasure, int tier, int authored, int modifierBonus)
        {
            uint rarity = Roll(seed, contentSeed, 0xC64AA42Fu);
            if (rarity % 100u < (uint)Math.Min(65, authored + modifierBonus / 2))
            {
                // Both families share one rare roll, with a larger expansion share on floor II.
                int expansionShare = tier == 1 ? 50 : 67;
                return Roll(seed, contentSeed, 0xF5CD2831u) % 100u < (uint)expansionShare
                    ? Pool.ExpansionRare : Pool.BaseRare;
            }

            uint common = Roll(seed, contentSeed, treasure ? 0x32AE8645u : 0x61C029ABu);
            return (common >> 9) % 100u < (treasure ? 46u : 34u) ? Pool.ExpansionCommon : Pool.BaseCommon;
        }

        internal static uint Roll(int seed, int contentSeed, uint salt)
        {
            unchecked
            {
                uint value = (uint)seed ^ ((uint)contentSeed * 0x9E3779B9u) ^ salt;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                return value ^ (value >> 16);
            }
        }

        internal static int OptionalCoins(int authored, bool emptyPockets, bool quietDay, int difficultyReduction)
        {
            // Preserve a small payout when multiple modifiers would empty a normally full cache.
            // A natural zero still stays zero, and incidental single coins can still be suppressed.
            int minimum = authored >= 2 ? 1 : 0;
            return Math.Max(minimum, authored - (emptyPockets ? 1 : 0) -
                (quietDay ? 1 : 0) - difficultyReduction);
        }

        internal static int ActiveShopPrice(int authored, int surcharge) =>
            authored + Math.Min(surcharge, Math.Max(0, 5 - authored));
    }
}
