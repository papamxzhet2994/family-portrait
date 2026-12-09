using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        internal int SpecialRoomTradeRevision => loadout.Revision;

        internal static bool CanRelinquishForSpecialRoom(string id) =>
            RunItemLoadout.CanRelinquishForSpecialRoom(id);

        internal bool CanClaimSpecialPassive(string reward, string relinquished, int coinPrice, int maxHealthPrice)
        {
            if (!CanControl || roomFight || !RunItemLoadout.IsKnownPassive(reward) || loadout.Has(reward) ||
                coinPrice < 0 || coinPrice > Coins || maxHealthPrice < 0 || !CanPaySpecialMaxHealth(maxHealthPrice) ||
                !string.IsNullOrEmpty(relinquished) && (!CanRelinquishForSpecialRoom(relinquished) ||
                    !loadout.Has(relinquished) || coinPrice != 0 || maxHealthPrice != 0))
                return false;
            return true;
        }

        internal bool CanPaySpecialMaxHealth(int price) => CanControl && price >= 0 &&
            (price == 0 || Health.Max - price >= 1f);

        internal bool TryClaimSpecialPassive(string reward, string relinquished, int coinPrice, int maxHealthPrice)
        {
            if (!CanClaimSpecialPassive(reward, relinquished, coinPrice, maxHealthPrice))
                return false;

            bool swap = !string.IsNullOrEmpty(relinquished);
            if (!(swap ? loadout.TryExchangePassive(relinquished, reward) : loadout.TryEquip(reward)))
                return false;

            Coins -= coinPrice;
            exchangeHealthSpent += maxHealthPrice; // Same serialized permanent price as the existing exchange.
            if (swap)
            {
                CancelPendingShot(); // A queued echo, tooth pulse or charged shot cannot outlive the exchanged item.
                if (relinquished == RunItemLoadout.UnsentMessage) silenceTime = 0f;
                if (relinquished == RunItemLoadout.PerfectChild) perfectClearUntil = 0f;
                ClearExpansionRoomEffects();
            }

            // Update HP cap and visual mutations after both sides of the transaction are in place.
            ApplyAcquiredPassive(reward);
            return true;
        }

        internal bool CanRecoverInQuietRoom => CanControl && !roomFight && Health.Current < Health.Max;

        internal float RecoverInQuietRoom(float amount)
        {
            if (!CanRecoverInQuietRoom)
                return 0f;
            float before = Health.Current;
            Health.Heal(Mathf.Min(1f, amount));
            return Mathf.Max(0f, Health.Current - before);
        }
    }
}
