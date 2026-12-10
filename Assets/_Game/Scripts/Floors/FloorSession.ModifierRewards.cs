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
            challenge != null || replayRecipe != null || run.DailyRecipe != null || run.IsDemoCampaign ? 0 : (IsSecondFloor || IsThirdFloor ? 2 : 1);
#endif

        private bool UseCampaignRewardPolicy => ExpansionRewardTier > 0 &&
            configuration.CampaignRareRewardChance > 0 && (roomFormatVersion != 0 || IsThirdFloor);

        private CatalogPickup PickModifiedReward(FloorRoom room, bool treasure)
        {
            int modifierBonus = (HasModifier(FloorModifier.EmptyPockets) ? 35 : 0) +
                (HasModifier(FloorModifier.LuckyChildhood) ? 40 : 0) +
                (HasModifier(FloorModifier.FamilyPressure) && room.Depth >= 3 ? 15 : 0);
            int tier = ExpansionRewardTier;
            if (UseCampaignRewardPolicy)
                return PickCampaignReward(room, treasure, tier, modifierBonus);

            // Demo, historical layout recipes and challenges keep the original roll.
            int chance = configuration.RareRewardChance + modifierBonus;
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

        private CatalogPickup PickCampaignReward(FloorRoom room, bool treasure, int tier, int modifierBonus)
        {
            int seed = Layout.Seed;
            var pool = CampaignRewardPolicy.Select(seed, room.ContentSeed, treasure, tier,
                configuration.CampaignRareRewardChance, modifierBonus);
            CatalogPickup BaseRare() => catalog.PickRareBonus(seed, treasure, run.Player);
            CatalogPickup Expansion(bool rare) => ExpansionItemCatalog.Pick(seed, room.ContentSeed, tier,
                rare, treasure, run.Player);
            CatalogPickup BaseCommon() => catalog.PickAvailableCommon(seed, room.ContentSeed, treasure, run.Player);

            // Exhaust the intended rarity before rolling down. Only spill upwards if every
            // common choice is already owned, so the slot doesn't become a dead reward.
            return pool switch
            {
                CampaignRewardPolicy.Pool.ExpansionRare => Expansion(true) ?? BaseRare() ?? Expansion(false) ?? BaseCommon(),
                CampaignRewardPolicy.Pool.BaseRare => BaseRare() ?? Expansion(true) ?? BaseCommon() ?? Expansion(false),
                CampaignRewardPolicy.Pool.ExpansionCommon => Expansion(false) ?? BaseCommon() ?? BaseRare() ?? Expansion(true),
                _ => BaseCommon() ?? Expansion(false) ?? BaseRare() ?? Expansion(true)
            };
        }

        private int ModifyOptionalCoins(int baseline)
        {
            bool empty = HasModifier(FloorModifier.EmptyPockets), quiet = HasModifier(FloorModifier.QuietDay);
            int reduction = difficulty?.CoinDropReduction ?? 0;
            return UseCampaignRewardPolicy
                ? CampaignRewardPolicy.OptionalCoins(baseline, empty, quiet, reduction)
                : Mathf.Max(0, baseline - (empty ? 1 : 0) - (quiet ? 1 : 0) - reduction);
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
