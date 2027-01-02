using FamilyPortrait.Audio;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const float TinnitusPeriod = 3.8f;
        private int birthday, independentClears, companionCount;
        private float tinnitusClock, perfectClearUntil;
        internal int Coins { get; private set; }

        internal bool TryPayRouteToll(int cost)
        {
            if (!CanControl || cost <= 0 || Coins < cost)
                return false;
            Coins -= cost;
            return true;
        }
        internal bool CanBuyBandage => CanControl && Coins >= BandagePrice && Health.Current < Health.Max;

        internal int AddCoins(int amount) => ChangeCoins(amount, true);

        // The bank credits the very same transaction immediately; its existing
        // coin recording is heard at the actual cosmetic contact instead.
        internal int AddCoinsForPhysicalDrop(int amount) => ChangeCoins(amount, false);

        private int ChangeCoins(int amount, bool pickupCue)
        {
            if (amount > 0 && !CanEarnCoins)
                return 0;
            int before = Coins;
            Coins = Mathf.Clamp(Coins + amount, 0, PlayerSnapshot.CoinLimit);
            int change = Coins - before;
            if (change > 0 && pickupCue)
                Stage02Audio.Active?.PlayCoin(transform.position);
            return change;
        }

        internal float BuyBandage()
        {
            if (!CanBuyBandage)
                return 0f;
            float before = Health.Current;
            Health.Heal(BandageHealing);
            float gain = Health.Current - before;
            if (gain > 0f)
                Coins -= BandagePrice;
            return gain;
        }

        private RunItemContext ItemContext => new(HasLowHealthBoost, companionCount == 0,
            perfectClearUntil > Time.time && loadout.Has(RunItemLoadout.PerfectChild), birthday, independentClears);

        internal void SetRunSeed(int seed) => birthday = (int)(MixKeepsakeSeed(unchecked((uint)seed) ^ 0xD39B4A51u) % 3u);
        internal void SetIndependentClears(int count) => independentClears = Mathf.Clamp(count, 0, 4);

        // Default CHILDHOOD I has no companions; future companion controllers update this count.
        public void SetCompanionCount(int count) => companionCount = Mathf.Max(0, count);

        internal bool GrantPerfectClear()
        {
            if (health == null || health.IsDead || !loadout.Has(RunItemLoadout.PerfectChild))
                return false;
            perfectClearUntil = Time.time + 12f;
            return true;
        }

        internal string PickupEffect(string id, string fallback) =>
            TacticalBalance && id == RunItemLoadout.LastCookie ? "+1 к максимальному здоровью, лечение на 1 ОЗ" :
            TacticalBalance && id == RunItemLoadout.SisterGift ? "Один раз спасает от смерти и оставляет 1,5 ОЗ" :
            TacticalBalance && id == RunItemLoadout.OldBackpack ? $"Лечит на 0,5 ОЗ каждые {difficulty?.TacticalBackpackEvery ?? 2} зачищенные боевые комнаты" :
            id == RunItemLoadout.DeepBreath && AccessibilitySettings.ToggleAttack
                ? "Нажми атаку для вдоха. Нажми снова, чтобы выпустить поток сквозь врагов до первой стены."
            : id == RunItemLoadout.HappyBirthday
            ? (birthday switch { 0 => "+1 к максимальному здоровью и лечение на 1 ОЗ",
                1 => "+20% к базовому урону крика", _ => "+18% к частоте атаки" })
            : fallback;

        private void TickTinnitus(float delta)
        {
            if (!roomFight || projectilePool == null || !loadout.Has(RunItemLoadout.Tinnitus))
                return;
            tinnitusClock += delta;
            if (tinnitusClock < TinnitusPeriod)
                return;
            tinnitusClock = 0f;
            bool fuzzy = loadout.Has(RunItemLoadout.Fuzz);
            projectilePool.SpawnTinnitus(gameObject, Stats.Damage * .42f, blockingMask, fuzzy);
        }

        private static uint MixKeepsakeSeed(uint x)
        {
            unchecked
            {
                x = (x ^ (x >> 16)) * 0x7FEB352Du;
                x = (x ^ (x >> 15)) * 0x846CA68Bu;
                return x ^ (x >> 16);
            }
        }
    }
}
