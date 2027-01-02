using System;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const string HealthExchangeTag = "health-exchange";

        internal PlayerSnapshot CaptureCheckpoint() => new PlayerSnapshot
        {
            health = Health.Current,
            coins = Coins,
            activeItemId = ActiveItem?.Id,
            activeCharges = ActiveCharges,
            maxHealth = Health.Max,
            balanceRevision = TacticalBalance ? 1 : 0,
            itemIds = loadout.ItemIds(),
            spentGiftIds = SisterGiftSpent ? new[] { RunItemLoadout.SisterGift } : Array.Empty<string>(),
            statExchanges = exchangeHealthSpent > 0f ? new[]
            {
                new SavedStatExchange
                {
                    exchangeId = HealthExchangeTag,
                    deltas = new[] { new SavedStatDelta { statId = "max-health", flatDelta = -exchangeHealthSpent } }
                }
            } : Array.Empty<SavedStatExchange>()
        };

        // Restore without acquisition side effects (cookie healing) or lethal-reserve events.
        // Validate the entire loadout and computed HP cap before changing gameplay state.
        internal bool CanRestoreCheckpoint(PlayerSnapshot saved)
        {
            if (saved == null || saved.balanceRevision != (TacticalBalance ? 1 : 0) || (!CanEarnCoins && saved.coins != 0) || !TryReadSavedLoadout(saved, out RunItemLoadout trial, out float paid))
                return false;
            var active = SavedActiveDefinition(saved);
            if (!string.IsNullOrEmpty(saved.activeItemId) &&
                (active == null || saved.activeCharges < 0 || saved.activeCharges > active.Capacity))
                return false;
            trial.Configure(buildCatalog);
            var basis = ChallengeBase();
            var resolved = trial.Resolve(basis, default, ItemContext);
            float cap = Mathf.Max(1f, ChallengeMaximum(resolved.MaxHealth) - paid);
            return Mathf.Abs(saved.maxHealth - cap) < .001f && saved.health > 0 && saved.health <= cap;
        }

        internal void RestoreCheckpoint(PlayerSnapshot saved)
        {
            // Call only after validation on the same initial gameplay setup.
            loadout.ClearForCheckpoint();
            foreach (string id in saved.itemIds)
                loadout.TryEquip(id);
            if (saved.spentGiftIds.Length != 0)
                loadout.TrySpendGift();
            Coins = saved.coins;
            EquipActiveItem(SavedActiveDefinition(saved), saved.activeCharges);
            exchangeHealthSpent = saved.statExchanges.Length == 0 ? 0f : -saved.statExchanges[0].deltas[0].flatDelta;
            temporary = default;
            RoomAmplifierOn = false;
            silenceTime = 0f;
            SetRoomBattle(false);
            perfectClearUntil = 0f;
            Health.RestoreCheckpoint(saved.maxHealth, Stats.Invulnerability, saved.health);
            RefreshRunLook();
        }

        private static bool TryReadSavedLoadout(PlayerSnapshot saved, out RunItemLoadout trial,
            out float paid)
        {
            trial = new RunItemLoadout();
            paid = 0;
            foreach (string id in saved.itemIds)
                if (!trial.TryEquip(id))
                    return false;
            if (saved.spentGiftIds.Length > 1 || saved.spentGiftIds.Length == 1 &&
                (saved.spentGiftIds[0] != RunItemLoadout.SisterGift || !trial.TrySpendGift()))
                return false;
            if (saved.statExchanges.Length == 0)
                return true;
            if (saved.statExchanges.Length != 1)
                return false;
            var entry = saved.statExchanges[0];
            if (entry.exchangeId != HealthExchangeTag || entry.deltas.Length != 1)
                return false;
            var delta = entry.deltas[0];
            paid = -delta.flatDelta;
            return delta.statId == "max-health" && delta.ratioDelta == 0f &&
                paid >= 1f && Mathf.Approximately(paid, Mathf.Round(paid));
        }
    }
}
