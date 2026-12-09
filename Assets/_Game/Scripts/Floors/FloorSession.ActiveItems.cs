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
        private readonly Dictionary<int, ActiveItemDefinition> activeOffers = new();

        private void PlanActiveOffers()
        {
            activeOffers.Clear();
            if (catalog == null)
                return;
            var excluded = new HashSet<string>(System.StringComparer.Ordinal);
            if (run.DailyRecipe != null)
                excluded.Add(run.DailyRecipe.ActiveItemId);
            if (challenge != null)
                foreach (var entry in catalog.ActiveItems)
                    if (entry != null && !AllowsChallengeItem(entry.Id))
                        excluded.Add(entry.Id);
            Assign(Layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Treasure), ActiveItemSource.Treasure);
            Assign(Layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Shop), ActiveItemSource.Shop);
            Assign(Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && r.Id != bonusCombatId)
                .OrderByDescending(r => r.Depth).ThenBy(r => r.Id).FirstOrDefault(), ActiveItemSource.Combat);

            void Assign(FloorRoom room, ActiveItemSource source)
            {
                if (room == null)
                    return;
                var item = catalog.PickActiveExpansion(Layout.Seed, room.ContentSeed, source, excluded, ExpansionRewardTier);
                if (item != null && excluded.Add(item.Id))
                    activeOffers.Add(room.Id, item);
            }
        }

        private void AddActiveOffer(FloorRoom room, RoomInstance entry, int entryIndex)
        {
            if (!activeOffers.TryGetValue(room.Id, out var item))
                return;
            Vector3 reward = RoomPoint(room, room.Template.RewardPoint);
            Vector3 first = entry.Reward != null ? entry.Reward.transform.localPosition : reward;
            Vector3 second = entry.Bonus != null ? entry.Bonus.transform.localPosition : reward;
            var space = entry.SpawnSpace ?? new EncounterSpace(entry.Root.transform, room);
            var position = space.ItemLocation(entryIndex, reward + new Vector3(-1.6f, 0, -.55f), first, second);
            // Do not block a path or put an offer inside a solid prop.
            if (!position.HasValue)
                return;
            var node = new GameObject("Active item offer");
            node.transform.SetParent(entry.Combat.transform, false);
            node.transform.position = entry.Root.transform.TransformPoint(position.Value);
            entry.ActivePickup = node.AddComponent<ActiveItemPickup>();
            entry.ActivePickup.Place(item, item.StartingCharges,
                room.Kind == RoomKind.Shop ? item.Price + difficulty.ShopSurcharge : 0, room.Kind != RoomKind.Combat);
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

        internal bool TryTakeActive(out ActiveItemDefinition taken)
        {
            taken = null;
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
            pickup.Place(old, oldCharges, 0, true);
            Changed?.Invoke();
            return true;
        }

        private bool ValidateActiveOffer(FloorRoom room, RoomInstance entry, RoomSnapshot state)
        {
            if (state.activeOfferState == 0)
                return true; // Older save or untouched deterministic offer.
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
