using FamilyPortrait.Childhood;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        internal ActiveItemDefinition ActiveItem { get; private set; }
        internal int ActiveCharges { get; private set; }

        internal void EquipActiveItem(ActiveItemDefinition definition, int charges)
        {
            ResetActiveItemEffects();
            ActiveItem = definition;
            ActiveCharges = definition != null ? Mathf.Clamp(charges, 0, definition.Capacity) : 0;
        }

        internal bool TrySpendActiveCharge(Stage02Room room)
        {
            var item = ActiveItem;
            if (item == null || ActiveCharges < item.UseCost)
                return false;
            // A synchronous kill can clear a room and award a charge during the effect.
            ActiveCharges -= item.UseCost;
            if (TryActivateItemEffect(item, room))
                return true;
            ActiveCharges += item.UseCost;
            return false;
        }

        internal void RechargeActive(bool regular, bool tookDamage)
        {
            if (ActiveItem == null || Health.IsDead || !regular && ActiveItem.Recharge == ActiveItemRecharge.RegularBattle)
                return;
            int amount = ActiveItem.Recharge == ActiveItemRecharge.FlawlessBonus && !tookDamage ? 2 : 1;
            ActiveCharges = Mathf.Min(ActiveItem.Capacity, ActiveCharges + amount);
        }

        internal bool RecoverSpecialCacheCharge()
        {
            if (!CanControl || ActiveItem == null || ActiveCharges >= ActiveItem.Capacity)
                return false;
            ActiveCharges++;
            return true;
        }

        private static ActiveItemDefinition SavedActiveDefinition(PlayerSnapshot snapshot) =>
            string.IsNullOrEmpty(snapshot.activeItemId) ? null :
                Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath)?.FindActive(snapshot.activeItemId);
    }
}
