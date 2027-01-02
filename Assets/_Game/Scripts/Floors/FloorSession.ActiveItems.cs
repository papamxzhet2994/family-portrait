using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Childhood;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private readonly struct ActiveOfferTerms
        {
            public readonly ActiveItemDefinition Item;
            public readonly int Charges, Price;

            public ActiveOfferTerms(ActiveItemDefinition item, int charges, int price)
            {
                Item = item;
                Charges = charges;
                Price = price;
            }
        }

        private readonly Dictionary<int, ActiveItemDefinition> activeOffers = new();
        private readonly Dictionary<int, ActiveOfferTerms> rememberedActiveOffers = new();
        private readonly HashSet<string> restoredActiveLocations = new(System.StringComparer.Ordinal);

        private void PlanActiveOffers()
        {
            activeOffers.Clear();
            if (catalog == null)
                return;
            var excluded = new HashSet<string>(restoredActiveLocations, System.StringComparer.Ordinal);
            if (run.Player.ActiveItem is ActiveItemDefinition equipped)
                excluded.Add(equipped.Id);
            if (run.DailyRecipe != null)
                excluded.Add(run.DailyRecipe.ActiveItemId);
            if (challenge != null)
                foreach (var entry in catalog.ActiveItems)
                    if (entry != null && !AllowsChallengeItem(entry.Id))
                        excluded.Add(entry.Id);

            ActiveItemSource rememberedSources = 0;
            foreach (var pair in rememberedActiveOffers)
            {
                activeOffers.Add(pair.Key, pair.Value.Item);
                excluded.Add(pair.Value.Item.Id);
                rememberedSources |= ActiveOfferSource(Layout.Rooms[pair.Key].Kind);
            }

            Assign(Layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Treasure &&
                (!UseBuildRecipe || IsBuildTreasureActive(r))), ActiveItemSource.Treasure);
            Assign(Layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Shop && SpecialKind(r) == ChildhoodIISpecialRoomKind.None), ActiveItemSource.Shop);
            if (!UseBuildRecipe)
                Assign(Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && r.Id != bonusCombatId)
                    .OrderByDescending(r => r.Depth).ThenBy(r => r.Id).FirstOrDefault(), ActiveItemSource.Combat);

            void Assign(FloorRoom room, ActiveItemSource source)
            {
                if (room == null || (rememberedSources & source) != 0)
                    return;
                var item = UseBuildRecipe ? DrawBuildActive(room, source, excluded) :
                    catalog.PickActiveExpansion(Layout.Seed, room.ContentSeed, source, excluded, ExpansionRewardTier);
                if (item != null && excluded.Add(item.Id))
                    activeOffers.Add(room.Id, item);
            }
        }

        private static ActiveItemSource ActiveOfferSource(RoomKind kind) => kind switch
        {
            RoomKind.Treasure => ActiveItemSource.Treasure,
            RoomKind.Shop => ActiveItemSource.Shop,
            RoomKind.Combat => ActiveItemSource.Combat,
            _ => 0
        };

        // Additive fields: older saves that have no terms still use the legacy deterministic plan.
        // On current saves, restore terms before constructing rooms so the current catalog doesn't
        // change a seen offer, lose a swapped pickup, or allocate an extra offer for the same source.
        private bool PrepareCheckpointActiveOffers(Dictionary<string, RoomSnapshot> savedById, PlayerSnapshot player)
        {
            rememberedActiveOffers.Clear();
            restoredActiveLocations.Clear();
            if (!savedById.Values.Any(state => !string.IsNullOrEmpty(state.offeredActiveItemId)))
                return true; // Keep exact historical generation for a pre-terms checkpoint.
            if (!string.IsNullOrEmpty(player.activeItemId))
                restoredActiveLocations.Add(player.activeItemId);
            var booked = new HashSet<string>(System.StringComparer.Ordinal);
            ActiveItemSource sources = 0;
            foreach (FloorRoom room in Layout.Rooms)
            {
                RoomSnapshot state = savedById[CheckpointId(room)];
                if (state.activeOfferState == 2 && !string.IsNullOrEmpty(state.droppedActiveItemId))
                    restoredActiveLocations.Add(state.droppedActiveItemId);
                if (string.IsNullOrEmpty(state.offeredActiveItemId))
                    continue;

                ActiveItemSource source = ActiveOfferSource(room.Kind);
                var offered = catalog?.FindActive(state.offeredActiveItemId);
                bool validPrice = source == ActiveItemSource.Shop ? state.offeredActivePrice is >= 1 and <= 14 :
                    state.offeredActivePrice == 0;
                if (source == 0 || (sources & source) != 0 || offered == null || !validPrice ||
                    state.offeredActiveCharges is < 1 or > 16 || !booked.Add(offered.Id) ||
                    state.status == SavedRoomStatus.Unvisited ||
                    source == ActiveItemSource.Combat && state.status != SavedRoomStatus.Cleared ||
                    !AllowsChallengeItem(offered.Id))
                    return false;
                sources |= source;
                rememberedActiveOffers.Add(room.Id, new ActiveOfferTerms(offered, state.offeredActiveCharges,
                    state.offeredActivePrice));
            }
            PlanActiveOffers();
            return true;
        }

        private void CaptureActiveOffer(FloorRoom room, RoomInstance entry, RoomSnapshot snapshot)
        {
            snapshot.activeOfferState = entry.ActivePickupState;
            if (entry.ActivePickup != null && rememberedActiveOffers.TryGetValue(room.Id, out var terms))
            {
                snapshot.offeredActiveItemId = terms.Item.Id;
                snapshot.offeredActiveCharges = snapshot.activeOfferState == 0 ? entry.ActivePickup.Charges : terms.Charges;
                snapshot.offeredActivePrice = snapshot.activeOfferState == 0 ? entry.ActivePickup.Price : terms.Price;
            }
            if (entry.ActivePickupState == 2)
            {
                snapshot.droppedActiveItemId = entry.ActivePickup.Definition.Id;
                snapshot.droppedActiveCharges = entry.ActivePickup.Charges;
            }
        }

        private void AddActiveOffer(FloorRoom room, RoomInstance entry, int entryIndex)
        {
            if (!activeOffers.TryGetValue(room.Id, out var item))
                return;
            Vector3 reward = RoomPoint(room, room.Template.RewardPoint);
            Vector3 unused = UseBuildRecipe && room.Kind == RoomKind.Treasure ? new Vector3(1000f,0f,1000f) : reward;
            Vector3 first = entry.Reward != null ? entry.Reward.transform.localPosition : unused;
            Vector3 second = entry.Bonus != null ? entry.Bonus.transform.localPosition : unused;
            var space = entry.SpawnSpace ?? new EncounterSpace(entry.Root.transform, room);
            space.ExcludeCutouts(RoomCutouts(room));
            var position = space.ItemLocation(entryIndex, UseBuildRecipe && room.Kind == RoomKind.Treasure ? reward :
                reward + new Vector3(-1.6f, 0, -.55f), first, second);
            // Do not block a path or put an offer inside a solid prop.
            if (!position.HasValue)
                return;
            if (!rememberedActiveOffers.TryGetValue(room.Id, out var terms))
            {
                int price = room.Kind != RoomKind.Shop ? 0 :
                    UseBuildRecipe ? Mathf.Min(12, item.Price + 3 + difficulty.TacticalShopSurcharge) :
                    UseCampaignRewardPolicy
                        ? CampaignRewardPolicy.ActiveShopPrice(item.Price, TacticalEncounter ? difficulty.TacticalShopSurcharge : difficulty.ShopSurcharge)
                        : item.Price + (TacticalEncounter ? difficulty.TacticalShopSurcharge : difficulty.ShopSurcharge);
                terms = new ActiveOfferTerms(item, item.StartingCharges, price);
                rememberedActiveOffers.Add(room.Id, terms);
            }
            var node = new GameObject("Active item offer");
            node.transform.SetParent(entry.Combat.transform, false);
            node.transform.position = entry.Root.transform.TransformPoint(position.Value);
            entry.ActivePickup = node.AddComponent<ActiveItemPickup>();
            entry.ActivePickup.Place(terms.Item, terms.Charges, terms.Price, room.Kind != RoomKind.Combat);
        }

        private ActiveItemPickup NearbyActivePickup
        {
            get
            {
                if (Current == null || instances[Current.Id] is not RoomInstance entry ||
                    entry.State == Visit.Active || entry.ActivePickup == null ||
                    !entry.ActivePickup.InRange(motor.transform))
                    return null;
                if (Current.Kind == RoomKind.Shop && entry.QuietProp?.NearbyAction(run.Player) != null)
                {
                    Vector3 offset = entry.ActivePickup.transform.position - motor.transform.position;
                    offset.y = 0f;
                    if (entry.QuietProp.DistanceSquared(motor.transform.position) < offset.sqrMagnitude)
                        return null;
                }
                return entry.ActivePickup;
            }
        }

        internal string NearbyActiveAction
        {
            get
            {
                var pickup = NearbyActivePickup;
                if (pickup == null)
                    return null;
                string title = FloorModifierIcons.Conceal(this, pickup.Definition.Id)
                    ? "Неизвестный предмет" : pickup.Definition.Title;
                if (pickup.Price > 0)
                    return run.Player.Coins < pickup.Price
                        ? $"{title} · нужно {pickup.Price} мон." : $"{title} · {pickup.Price} мон.";
                return (run.Player.ActiveItem == null ? "" : "Обмен: ") + title;
            }
        }

        internal bool ActiveVisualTransferred { get; private set; }

        internal bool TryTakeActive(out ActiveItemDefinition taken)
        {
            taken = null;
            ActiveVisualTransferred = false;
            var pickup = NearbyActivePickup;
            var hero = run.Player;
            if (pickup?.Definition == null || !hero.CanControl || hero.Coins < pickup.Price ||
                pickup.Definition == hero.ActiveItem)
                return false;

            var old = hero.ActiveItem;
            int oldCharges = hero.ActiveCharges;
            taken = pickup.Definition;
            hero.AddCoins(-pickup.Price);
            hero.EquipActiveItem(taken, pickup.Charges);
            var entry = instances[Current.Id];
            if (entry.ActivePickupState == 0)
                ProfileProgress.PickedUp(taken.Id);
            entry.ActivePickupState = old == null ? 1 : 2;
            ActiveVisualTransferred = pickup.TransferVisual(hero.transform);
            pickup.Place(old, oldCharges, 0, true);
            Changed?.Invoke();
            return true;
        }

        private bool ValidateActiveOffer(FloorRoom room, RoomInstance entry, RoomSnapshot state)
        {
            if (state.activeOfferState == 0)
                return string.IsNullOrEmpty(state.offeredActiveItemId) || entry.ActivePickup != null &&
                    entry.ActivePickup.Definition?.Id == state.offeredActiveItemId &&
                    entry.ActivePickup.Charges == state.offeredActiveCharges &&
                    entry.ActivePickup.Price == state.offeredActivePrice;
            if (entry.ActivePickup == null || room.Kind == RoomKind.Combat &&
                state.status != SavedRoomStatus.Cleared)
                return false;
            if (state.activeOfferState == 1)
                return true;
            var item = catalog?.FindActive(state.droppedActiveItemId);
            return item != null && state.droppedActiveCharges <= item.Capacity;
        }

        private void RestoreActiveOffer(FloorRoom room, RoomInstance entry, RoomSnapshot state)
        {
            entry.ActivePickupState = state.activeOfferState;
            var pickup = entry.ActivePickup;
            if (pickup == null)
                return;
            if (state.activeOfferState == 1)
                pickup.Place(null, 0, 0, false);
            else if (state.activeOfferState == 2)
                pickup.Place(catalog.FindActive(state.droppedActiveItemId), state.droppedActiveCharges, 0, true);
            else
                pickup.gameObject.SetActive(room.Kind != RoomKind.Combat || state.status == SavedRoomStatus.Cleared);
        }
    }
}
