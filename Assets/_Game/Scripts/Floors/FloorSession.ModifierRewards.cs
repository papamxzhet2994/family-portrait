using FamilyPortrait.Childhood;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        // Unlocks are based on run progress so mid-run profile changes cannot shift a fixed seed.
        private int ExpansionRewardTier =>
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            0;
#else
            challenge != null || replayRecipe != null || run.DailyRecipe != null || run.IsDemoCampaign ? 0 : IsSecondFloor ? 2 : 1;
#endif

        private CatalogPickup PickModifiedReward(FloorRoom room, bool treasure)
        {
            // Existing builds without modifiers retain the old paired reward route.
            int chance = configuration.RareRewardChance + (HasModifier(FloorModifier.EmptyPockets) ? 35 : 0) +
                (HasModifier(FloorModifier.LuckyChildhood) ? 40 : 0) +
                (HasModifier(FloorModifier.FamilyPressure) && room.Depth >= 3 ? 15 : 0);
            int tier = ExpansionRewardTier;
            if (tier > 0)
            {
                uint expansionRoll = ExpansionItemCatalog.Roll(Layout.Seed, room.ContentSeed,
                    treasure ? 0x32AE8645u : 0x61C029ABu);
                bool rareExpansion = expansionRoll % 100u < (uint)Mathf.Clamp(tier * 7 + chance / 3, 0, 29);
                if (rareExpansion && ExpansionItemCatalog.Pick(Layout.Seed, room.ContentSeed, tier, true,
                    treasure, run.Player) is CatalogPickup rareReward)
                    return rareReward;
                if ((expansionRoll >> 9) % 100u < (uint)(treasure ? 46 : 34) &&
                    ExpansionItemCatalog.Pick(Layout.Seed, room.ContentSeed, tier, false, treasure,
                        run.Player) is CatalogPickup expanded)
                    return expanded;
            }
            if (chance > 0)
            {
                uint roll = unchecked((uint)Layout.Seed ^ (uint)room.ContentSeed ^ 0xF9B8B8DDu);
                unchecked
                {
                    roll ^= roll >> 16;
                    roll *= 0x7FEB352Du;
                    roll ^= roll >> 15;
                    roll *= 0x846CA68Bu;
                    roll ^= roll >> 16;
                }
                if (roll % 100u < (uint)Mathf.Min(chance, 65) &&
                    catalog.PickRareBonus(Layout.Seed, treasure) is CatalogPickup rare)
                    return rare;
            }
            return catalog.Pick(Layout.Seed, treasure);
        }

        private int ModifyOptionalCoins(int baseline)
        {
            if (HasModifier(FloorModifier.EmptyPockets))
                baseline = Mathf.Max(0, baseline - 1);
            if (HasModifier(FloorModifier.QuietDay))
                baseline = Mathf.Max(0, baseline - 1);
            return Mathf.Max(0, baseline - (difficulty?.CoinDropReduction ?? 0));
        }

        // Must be called only after this room's first committed clear, before saving.
        // Coins share the same transaction as the clear; revisits can't duplicate them.
        internal int GrantPressurePremium()
        {
            if (!HasModifier(FloorModifier.FamilyPressure) || Current?.Kind != RoomKind.Combat ||
                Current.Depth < 3 || ExploredModifierRooms() < 4)
                return 0;
            return run.Player.AddCoins(1);
        }
    }
}
