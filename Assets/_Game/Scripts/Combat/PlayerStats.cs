using System;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    [Serializable]
    public struct PlayerStatValues
    {
        [Min(.1f)] public float MaxHealth;
        [Min(.1f)] public float MoveSpeed;
        [Min(.1f)] public float Damage;
        [Min(.1f)] public float FireRate;
        [Min(.1f)] public float ProjectileSpeed;
        [Min(.2f)] public float Range;
        [Range(1, 8)] public int Impulses;
        [Min(.05f)] public float Radius;
        [Range(0f, 60f)] public float Spread;
        [Min(0f)] public float Knockback;
        [Min(0f)] public float Invulnerability;

        public static PlayerStatValues Defaults => new PlayerStatValues
        {
            MaxHealth = 6f, MoveSpeed = 3.25f, Damage = 3.5f, FireRate = 2.2f, ProjectileSpeed = 10f,
            Range = 8f, Impulses = 1, Radius = .33f, Spread = 1.2f, Knockback = 3.1f, Invulnerability = .8f
        };
    }

    [Serializable]
    public struct StatModifiers
    {
        public float BonusMaximumHealth;
        public float MoveSpeedRatio;
        public float DamageRatio;
        public float FireRateRatio;
        public float RadiusRatio;
        public float AddedRange;
        public int ExtraImpulses;

        public PlayerStatValues Apply(PlayerStatValues value)
        {
            value.MaxHealth = Mathf.Max(.1f, value.MaxHealth + BonusMaximumHealth);
            value.MoveSpeed = Mathf.Max(.1f, value.MoveSpeed * (1f + MoveSpeedRatio));
            value.Damage = Mathf.Max(.1f, value.Damage * (1f + DamageRatio));
            value.FireRate = Mathf.Clamp(value.FireRate * (1f + FireRateRatio), .1f, 20f);
            value.Radius = Mathf.Max(.05f, value.Radius * (1f + RadiusRatio));
            value.Range = Mathf.Max(.2f, value.Range + AddedRange);
            value.Impulses = Mathf.Clamp(value.Impulses + ExtraImpulses, 1, 8);
            return value;
        }
    }

    [CreateAssetMenu(menuName = "Family Portrait/Combat/Player base stats")]
    public sealed class PlayerStats : ScriptableObject
    {
        [SerializeField] private PlayerStatValues values = PlayerStatValues.Defaults;

        public PlayerStatValues Values => values;
    }
}
