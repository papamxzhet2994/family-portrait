using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const string MemoryLossPrimaryAction = "memory-loss.primary";
        private const string MemoryLossBonusAction = "memory-loss.bonus";

        internal bool MemoryLossUsedHere => Current != null && instances != null &&
            instances[Current.Id]?.MemoryLossSlot != null;

        internal bool TryRerollRoomReward(Stage02Room currentRoom, PlayerCombat hero, out Vector3 position)
        {
            position = default;
            if (hero == null || catalog == null || !CanCaptureCheckpoint ||
                instances[Current.Id] is not RoomInstance room || currentRoom != room.Combat ||
                room.MemoryLossSlot != null || CurrentSpecialRoom != ChildhoodIISpecialRoomKind.None ||
                !MemoryLossRoom(Current.Kind, room.State == Visit.Cleared))
                return false;

            // Deliberately leave progression microphones, choice pairs, shops, active offers,
            // boss loot and previously claimed slots alone. A visit never creates a new offer.
            var primary = Candidate(room.Reward, RewardPrimary);
            var bonus = Candidate(room.Bonus, RewardBonus);
            bool swapBonus = bonus != null && (primary == null || Distance(bonus) < Distance(primary));
            CatalogPickup current = swapBonus ? bonus : primary;
            if (current == null)
                return false;

            string otherId = PickupId(swapBonus ? room.Reward : room.Bonus);
            CatalogPickup result = UseBuildRecipe
                ? DrawBuildPassive(Current, 0xDCE2E4B7u, Current.Kind == RoomKind.Treasure ? BuildPool.Treasure : BuildPool.Combat,
                    null, id => id != current.ItemId && id != otherId)
                : SelectMemoryLossReward(catalog.Entries(), Current, current.ItemId, otherId, hero, ExpansionRewardTier);
            if (result == null)
                return false;

            var replacement = Instantiate(result, current.transform.parent, false);
            replacement.transform.SetLocalPositionAndRotation(current.transform.localPosition, current.transform.localRotation);
            position = current.transform.position;
            current.gameObject.SetActive(false);
            if (swapBonus) room.Bonus = replacement;
            else room.Reward = replacement;
            room.MemoryLossSlot = swapBonus ? RewardBonus : RewardPrimary;
            replacement.gameObject.SetActive(true);
            Destroy(current.gameObject);
            run.MarkCheckpointDirty();
            Changed?.Invoke();
            return true;

            CatalogPickup Candidate(RunPickup pickup, string slot) =>
                pickup is CatalogPickup passive && passive.isActiveAndEnabled && !room.TakenCheckpointSlots.Contains(slot)
                ? passive : null;

            float Distance(CatalogPickup pickup)
            {
                Vector3 delta = hero.transform.position - pickup.transform.position;
                delta.y = 0f;
                return delta.sqrMagnitude;
            }
        }

        private CatalogPickup SelectMemoryLossReward(System.Collections.Generic.IEnumerable<CatalogPickup> options,
            FloorRoom room, string original, string sibling, PlayerCombat hero, int tier)
        {
            CatalogPickup choice = null;
            uint best = 0u;
            foreach (CatalogPickup item in options)
            {
                if (item == null || string.IsNullOrEmpty(item.ItemId) || item.ItemId == original ||
                    item.ItemId == sibling || !AllowsChallengeItem(item.ItemId) || hero.OwnsItem(item.ItemId) ||
                    !ExpansionItemCatalog.Available(item.ItemId, tier))
                    continue;

                // Stable ordinal item identity, not GetHashCode or Unity random state. Reloading
                // the same pre-purchase checkpoint cannot fish for a different replacement.
                uint hash = 2166136261u;
                foreach (char c in item.ItemId)
                    hash = unchecked((hash ^ c) * 16777619u);
                uint score = RouteRoll(room, hash ^ 0xDCE2E4B7u);
                if (choice == null || score > best ||
                    score == best && string.CompareOrdinal(item.ItemId, choice.ItemId) < 0)
                {
                    best = score;
                    choice = item;
                }
            }
            return choice;
        }

        private static bool MemoryLossRoom(RoomKind kind, bool cleared) =>
            kind == RoomKind.Treasure || kind == RoomKind.Combat && cleared;

        private static string MemoryLossAction(string slot) => slot == RewardPrimary ? MemoryLossPrimaryAction :
            slot == RewardBonus ? MemoryLossBonusAction : null;

        private static string MemoryLossRecordedSlot(RoomActionSnapshot action) =>
            action?.actionId == MemoryLossPrimaryAction ? RewardPrimary :
            action?.actionId == MemoryLossBonusAction ? RewardBonus : null;

        private bool ValidMemoryLossAction(FloorRoom room, RoomSnapshot state, RoomActionSnapshot action)
        {
            string slot = MemoryLossRecordedSlot(action);
            if (slot == null || SpecialKind(room) != ChildhoodIISpecialRoomKind.None || action.flags != RoomActionFlags.Consumed ||
                !MemoryLossRoom(room.Kind, state.status == SavedRoomStatus.Cleared) ||
                System.Array.Exists(state.actions, other => other != action && MemoryLossRecordedSlot(other) != null))
                return false;
            return System.Array.Exists(state.rewards, reward => reward.slotId == slot &&
                FindCheckpointPickup(reward.itemId) is CatalogPickup);
        }
    }
}
