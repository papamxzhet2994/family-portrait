using FamilyPortrait.Challenges;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private ChallengeDefinition challenge;
        internal bool TacticalBalance { get; private set; }

        internal void SetTacticalBalance(bool enabled)
        {
            TacticalBalance = enabled && challenge == null;
            var value = Stats;
            Health.RestoreCheckpoint(value.MaxHealth, value.Invulnerability, value.MaxHealth);
        }
        private bool ScreamDisabled => challenge?.SuppressScream == true;
        internal bool CanEarnCoins => challenge?.NoCoinEarnings != true;

        internal void SetChallengeRules(ChallengeDefinition definition)
        {
            challenge = definition;
            SetCompanionCount(definition != null ? definition.CompanionCount : 0);
            PlayerStatValues values = Stats;
            Health.RestoreCheckpoint(values.MaxHealth, values.Invulnerability, values.MaxHealth);
            Coins = definition == null || definition.NoCoinEarnings ? 0 : definition.StartingCoins;
        }

        private float ChallengeMaximum(float baseMaximum) =>
            challenge?.MaximumHealth > 0f ? challenge.MaximumHealth : baseMaximum;

        private PlayerStatValues ChallengeBase()
        {
            var basis = TacticalBalance
                ? (stats != null ? stats.TacticalValues : PlayerStats.TacticalDefaults)
                : (stats != null ? stats.Values : PlayerStatValues.Defaults);
            if (challenge == null)
                return basis;
            if (challenge.MaximumHealth > 0f)
                basis.MaxHealth = challenge.MaximumHealth;
            return new StatModifiers
            {
                DamageRatio = challenge.DamageMultiplier - 1f,
                FireRateRatio = challenge.FireRateMultiplier - 1f,
                MoveSpeedRatio = challenge.MoveSpeedMultiplier - 1f
            }.Apply(basis);
        }
    }
}
