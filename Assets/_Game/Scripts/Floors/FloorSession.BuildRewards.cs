using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Childhood;
using FamilyPortrait.Saving;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private int itemRecipeVersion;
        private readonly HashSet<string> buildHistory = new(StringComparer.Ordinal);
        private readonly Dictionary<string,string> buildDraws = new(StringComparer.Ordinal);
        private bool UseBuildRecipe => itemRecipeVersion == 1 && catalog != null && catalog.HasBuildRules;

        private void PrepareBuildRewards(RunSnapshot checkpoint, RunSnapshot handoff)
        {
            buildHistory.Clear();
            buildDraws.Clear();
            itemRecipeVersion = checkpoint?.itemRecipeVersion ?? handoff?.itemRecipeVersion ?? replayRecipe?.itemRecipeVersion ??
                (TacticalEncounter && ExpansionRewardTier > 0 && catalog?.HasBuildRules == true ? 1 : 0);
            run.Player.SetBuildRecipe(UseBuildRecipe ? catalog : null);
            if (!UseBuildRecipe) return;
            var saved = checkpoint ?? handoff;
            if (saved != null)
            {
                foreach (string id in saved.itemHistory) buildHistory.Add(id);
                if (checkpoint != null)
                {
                    foreach (var draw in saved.itemDraws) buildDraws.Add(draw.key, draw.itemId);
                }
                else
                {
                    // Reserve only items actually acquired on previous floors, not unseen offers.
                    buildHistory.UnionWith(saved.player.itemIds);
                    if (saved.history?.collectedActiveIds != null) buildHistory.UnionWith(saved.history.collectedActiveIds);
                    if (!string.IsNullOrEmpty(saved.player.activeItemId)) buildHistory.Add(saved.player.activeItemId);
                    foreach (var state in saved.rooms)
                    {
                        foreach (var reward in state.rewards)
                            if (reward.taken) buildHistory.Add(reward.itemId);
                        if (state.activeOfferState != 0 && !string.IsNullOrEmpty(state.offeredActiveItemId))
                            buildHistory.Add(state.offeredActiveItemId);
                        foreach (var action in state.actions)
                            if (SpecialTradedId(action) is string lost) buildHistory.Add(lost);
                    }
                }
            }
        }

        internal static int TreasureRewardRoll(int seed, int contentSeed) =>
            (int)(CampaignRewardPolicy.Roll(seed, contentSeed, 0xD24B8E99u) % 100u);
        private bool IsBuildTreasureActive(FloorRoom room) => UseBuildRecipe &&
            TreasureRewardRoll(Layout.Seed, room.ContentSeed) < 16;
        private bool IsBuildTreasureMic(FloorRoom room) => UseBuildRecipe &&
            buildDraws.TryGetValue(BuildKey(room, 0xB705EEDu), out var id) && id == "broken_microphone";
        private bool IsBuildTreasurePassive(FloorRoom room) => !UseBuildRecipe ||
            (!activeOffers.ContainsKey(room.Id) && !IsBuildTreasureMic(room));

        private int BuildDemandingRewardRoom()
        {
            // At most one rare pedestal after ordinary combat per floor; most floors have none.
            int chance = Math.Max(1, difficulty.TacticalDemandingRewardChance / 5);
            return Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && r.Depth >= 3 &&
                    r.Id != Layout.Routes.DangerRoomId && r.Id != Layout.Routes.GatedRoomId &&
                    r.Id != Layout.Routes.ConditionalRoomId && r.Id != Layout.Routes.PostBossRoomId &&
                    RouteRoll(r, 0x7763CBBB) % 100u < chance)
                .OrderBy(r => RouteRoll(r, 0xAD21F200u)).Select(r => r.Id).DefaultIfEmpty(-1).First();
        }

        private string[] BuildHistory() => buildHistory.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        private ItemDrawSnapshot[] BuildDraws() => buildDraws.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new ItemDrawSnapshot { key = pair.Key, itemId = pair.Value }).ToArray();

        private static string BuildKey(FloorRoom room, uint salt) => room.Id + ":" + salt.ToString("X8");
        private HashSet<string> BuildExclusions()
        {
            var result = new HashSet<string>(buildHistory, StringComparer.Ordinal);
            result.UnionWith(buildDraws.Values);
            foreach (var rule in catalog.BuildRules)
                if (run.Player.OwnsItem(rule.id)) result.Add(rule.id);
            return result;
        }

        private bool ReserveFixedBuildItem(FloorRoom room, string id)
        {
            string key = BuildKey(room, 0xB705EEDu);
            if (buildDraws.TryGetValue(key, out string previous)) return previous == id;
            if (BuildExclusions().Contains(id)) return false;
            buildDraws.Add(key, id);
            return true;
        }

        private CatalogPickup DrawBuildPassive(FloorRoom room, uint salt, BuildPool source, bool? rare,
            Func<string,bool> allow = null, bool strictRare = false)
        {
            string key = BuildKey(room, salt);
            if (buildDraws.TryGetValue(key, out string existing)) return catalog.FindBuildPassive(existing);
            string id = catalog.PickBuildId(Layout.Seed, room.ContentSeed, salt, source, rare, ExpansionRewardTier,
                BuildExclusions(), false, allow, strictRare);
            if (id == null) return null;
            CatalogPickup item = catalog.FindBuildPassive(id);
            if (item != null) buildDraws.Add(key, id);
            return item;
        }

        private ActiveItemDefinition DrawBuildActive(FloorRoom room, ActiveItemSource source, HashSet<string> excluded)
        {
            uint salt = 0xA7C10000u + (uint)source;
            string key = BuildKey(room, salt);
            if (buildDraws.TryGetValue(key, out string existing)) return catalog.FindActive(existing);
            var all = BuildExclusions();
            all.UnionWith(excluded);
            var pool = source == ActiveItemSource.Shop ? BuildPool.Shop :
                source == ActiveItemSource.Treasure ? BuildPool.Treasure : BuildPool.Combat;
            string id = catalog.PickBuildId(Layout.Seed, room.ContentSeed, salt, pool, null, ExpansionRewardTier,
                all, true, candidate => catalog.FindActive(candidate)?.AvailableFrom(source) == true);
            if (id == null) return null;
            var item = catalog.FindActive(id);
            if (item != null) buildDraws.Add(key, id);
            return item;
        }

        // Plan the guaranteed passive slots before the player moves. Other rewards depend on
        // actual challenge/route conditions and use the persisted, independently salted draw ledger.
        private void PlanFixedBuildRewards()
        {
            if (!UseBuildRecipe) return;
            foreach (var room in Layout.Rooms.OrderBy(r => r.Id))
            {
                if (room.Kind == RoomKind.Treasure && !activeOffers.ContainsKey(room.Id))
                {
                    int roll = TreasureRewardRoll(Layout.Seed, room.ContentSeed);
                    if (roll is >= 16 and < 28 && rewardSource != null && !buildHistory.Contains("broken_microphone"))
                        ReserveFixedBuildItem(room, "broken_microphone");
                    if (!IsBuildTreasureMic(room))
                        PickModifiedReward(room, true);
                }
                if (room.Kind == RoomKind.Curse && SpecialKind(room) == ChildhoodIISpecialRoomKind.None)
                    DrawBuildPassive(room, 0x1762D9CBu, BuildPool.Curse, true);
                if (room.Kind == RoomKind.Challenge && SpecialKind(room) == ChildhoodIISpecialRoomKind.None)
                    DrawBuildPassive(room, 0xE94A3661u, BuildPool.Challenge, false);
                if (room.Kind == RoomKind.Choice) TryPickBuildChoice(room, out _, out _);
                if (room.Kind == RoomKind.Boss && IsSecondFloor)
                    DrawBuildPassive(room, 0xB055F00Du, BuildPool.Boss, true);
                // Ordinary shops and hidden rooms also have a stable initial offer. A gated
                // route keeps its own reward semantics and can defer to its actual outcome.
                bool route = room.Id == Layout.Routes.DangerRoomId || room.Id == Layout.Routes.GatedRoomId ||
                    room.Id == Layout.Routes.ConditionalRoomId || room.Id == Layout.Routes.PostBossRoomId;
                if (!route && SpecialKind(room) == ChildhoodIISpecialRoomKind.None && room.Kind == RoomKind.Shop)
                    DrawBuildPassive(room, ShopPassiveSalt, BuildPool.Shop, RouteRoll(room, 0x92DA8113u) % 100u < 18u);
                else if (!route && SpecialKind(room) == ChildhoodIISpecialRoomKind.None && room.Kind == RoomKind.Secret &&
                    RouteRoll(room, 0x5EC2E700u) % 100u < 18u)
                    DrawBuildPassive(room, SecretPassiveSalt, BuildPool.Secret, RouteRoll(room, 0x92DA8113u) % 100u < 36u);
            }
        }

        private const uint ShopPassiveSalt = 0x5A09B117u, SecretPassiveSalt=0x5EC2E711u;

        private void ConfigureBuildPoolRoom(FloorRoom room, RoomInstance entry, int entryIndex)
        {
            if (!UseBuildRecipe || entry.Reward != null || room.Kind is not (RoomKind.Shop or RoomKind.Secret)) return;
            bool shop = room.Kind == RoomKind.Shop;
            // Secrets retain their authored resources. Some additionally hold a passive.
            if (!shop && RouteRoll(room, 0x5EC2E700u) % 100u >= 18u) return;
            var item = DrawBuildPassive(room, shop ? ShopPassiveSalt : SecretPassiveSalt,
                shop ? BuildPool.Shop : BuildPool.Secret, RouteRoll(room, 0x92DA8113u) % 100u < (shop ? 18u : 36u));
            if (item == null) return;
            var space = entry.SpawnSpace ?? BuildSpawnSpace(room, entry);
            var desired = RoomPoint(room, room.Template.RewardPoint) + new UnityEngine.Vector3(1.7f,0f,.65f);
            var reserved = RoomPoint(room, room.Template.RewardPoint);
            var location = space.ItemLocation(entryIndex, desired, reserved, reserved);
            if (!location.HasValue) return;
            entry.Reward = Instantiate(item, entry.Root.transform);
            entry.Reward.transform.localPosition = location.Value;
            entry.Reward.gameObject.SetActive(true);
        }

        internal bool PassiveShopPreferred(RunPickup pickup)
        {
            if (PassiveShopPrice(pickup) == 0) return true;
            var entry = instances[Current.Id];
            var at = motor.transform.position;
            float distance = UnityEngine.Vector3.ProjectOnPlane(pickup.transform.position-at,UnityEngine.Vector3.up).sqrMagnitude;
            if (entry.QuietProp?.NearbyAction(run.Player) != null && entry.QuietProp.DistanceSquared(at) < distance)
                return false;
            if (entry.ActivePickup != null && entry.ActivePickup.InRange(motor.transform) &&
                UnityEngine.Vector3.ProjectOnPlane(entry.ActivePickup.transform.position-at,UnityEngine.Vector3.up).sqrMagnitude < distance)
                return false;
            return true;
        }

        internal int PassiveShopPrice(RunPickup pickup)
        {
            if (!UseBuildRecipe || Current?.Kind != RoomKind.Shop || pickup is not CatalogPickup item ||
                instances[Current.Id]?.Reward != pickup ||
                !buildDraws.TryGetValue(BuildKey(Current, ShopPassiveSalt), out string planned) || planned != item.ItemId)
                return 0;
            return Math.Min(12, 6 + catalog.Quality(item.ItemId) + difficulty.TacticalShopSurcharge);
        }

        private bool TryPickBuildChoice(FloorRoom room, out CatalogPickup first, out CatalogPickup second)
        {
            if (!UseBuildRecipe) return catalog.TryPickChoice(Layout.Seed, run.Player, out first, out second);
            first = DrawBuildPassive(room, 0x63D5E109u, BuildPool.Special, false);
            second = DrawBuildPassive(room, 0x3B4D71AFu, BuildPool.Special, null);
            return first != null || second != null;
        }
    }
}
