using FamilyPortrait.Difficulty;
using FamilyPortrait.Childhood;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private DifficultyDefinition difficulty;

        private void AddDemandingCombatReward(FloorRoom room, RoomInstance entry, EnemyEncounter.Plan plan)
        {
            bool environmentElite = hazardVersion != 0 && plan?.Style == EncounterStyle.Elite;
            if ((!TacticalEncounter && !environmentElite && difficulty.DemandingRewardChance <= 0) || catalog?.Ready != true ||
                plan == null || plan.Roster.Length == 0 || plan.Style == EncounterStyle.Group ||
                room.Depth < 3 || entry.Bonus != null || room.Id == Layout.Routes.DangerRoomId)
                return;
            if (UseBuildRecipe && (room.Id != BuildDemandingRewardRoom() || entry.Reward != null || activeOffers.ContainsKey(room.Id))) return;
            int chance = TacticalEncounter ? difficulty.TacticalDemandingRewardChance :
                difficulty.DemandingRewardChance + (run.HardRewardsEnabled ? 12 : 0);
            if ((TacticalEncounter || !environmentElite) && RouteRoll(room, 0x7763CBBB) % 100u >= chance)
                return;
            var owner = UseCampaignRewardPolicy ? run.Player : null;
            var reward = UseBuildRecipe ? DrawBuildPassive(room, 0x75F3C821u, BuildPool.Combat, true) :
                catalog.PickRareBonus(unchecked((int)RouteRoll(room, 0x75F3C821)), false, owner);
            if (!UseBuildRecipe && reward == null && owner != null)
                reward = PickChildhoodIISpecialPrize(room, 0xCC0F68BEu, true);
            if (reward == null)
                return;
            entry.Bonus = Instantiate(reward, entry.Root.transform);
            entry.Bonus.transform.localPosition = RoomPoint(room, CombatRewardPoint(room.Template));
            entry.Bonus.gameObject.SetActive(false);
        }
    }
}
