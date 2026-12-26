using System;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public enum BigMouthAttack
    {
        [InspectorName("Вопль")] Shout,
        [InspectorName("Плевок")] Spit,
        [InspectorName("Укус")] Bite,
        [InspectorName("Насмешка")] Laughter,
        [InspectorName("Истерика")] Outburst,
        [InspectorName("Молочные зубы")] MilkTeeth,
        [InspectorName("Последний звон")] Knell,
        [InspectorName("Вдох")] Inhale
    }

    [Serializable]
    internal struct BigMouthPattern
    {
        [SerializeField, Min(.2f)] private float warning;
        [SerializeField, Min(.2f)] private float duration;
        [SerializeField, Min(.2f)] private float recovery;
        [SerializeField, Min(.1f)] private float damage;

        internal float Warning => warning;
        internal float Duration => duration;
        internal float Recovery => recovery;
        internal float Damage => damage;

        internal BigMouthPattern(float warning, float duration, float recovery, float damage)
        {
            this.warning = warning;
            this.duration = duration;
            this.recovery = recovery;
            this.damage = damage;
        }
    }

    internal sealed class BigMouthAttackChoice
    {
        private readonly float[] weights = new float[8];
        private BigMouthAttack? last, penultimate;

        internal BigMouthAttack Select(System.Random random, int phase, float distance, float biteSpace)
        {
            weights[0] = distance <= 8.2f ? 3f : .45f;
            weights[1] = distance > 4f ? 3.8f : 1.65f;
            weights[2] = distance < 6.7f && biteSpace >= 1.85f ? 3.65f : 0f;
            weights[3] = phase >= 2 && distance > 2.4f ? 3.65f : 0f;
            weights[4] = phase >= 3 && distance < 9f ? 5.2f : 0f;

            weights[5] = phase >= 2 && distance > 2.4f ? 3.75f : 0f;
            weights[6] = phase >= 2 && distance is > 2.9f and < 7.8f ? (phase == 3 ? 5.1f : 3.15f) : 0f;
            weights[7] = phase >= 2 && distance is > 2.2f and < 7.2f ? (phase == 3 ? 4.35f : 3.45f) : 0f;

            float total = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                var attack = (BigMouthAttack)i;
                if (attack == last)
                    weights[i] *= attack == penultimate ? 0f : .11f;
                total += weights[i];
            }

            float draw = (float)random.NextDouble() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                draw -= weights[i];
                if (draw < 0f)
                    return Remember((BigMouthAttack)i);
            }
            return Remember(BigMouthAttack.Shout);
        }

        internal static bool TryFollowUp(System.Random random, BigMouthAttack previous, int phase,
            float distance, float biteSpace, out BigMouthAttack attack)
        {
            attack = previous switch
            {
                BigMouthAttack.Spit => BigMouthAttack.Shout,
                BigMouthAttack.Shout => BigMouthAttack.Bite,
                BigMouthAttack.Bite => BigMouthAttack.Laughter,
                BigMouthAttack.Laughter when phase == 3 => BigMouthAttack.Spit,
                _ => previous
            };
            return phase >= 2 && attack != previous &&
                FitsFollowUp(attack, distance, biteSpace) &&
                random.NextDouble() < (phase == 2 ? .46d : .70d);
        }

        internal static bool FitsFollowUp(BigMouthAttack attack, float distance, float biteSpace) => attack switch
        {
            BigMouthAttack.Shout => distance is > 2.2f and < 6.9f,
            BigMouthAttack.Bite => distance is > 2.15f and < 5.85f && biteSpace >= 2.2f,
            BigMouthAttack.Laughter => distance is > 3.2f and < 8.5f,
            BigMouthAttack.Spit => distance is > 3.1f and < 8.4f,
            _ => false
        };

        internal BigMouthAttack Remember(BigMouthAttack attack)
        {
            penultimate = last;
            last = attack;
            return attack;
        }
    }
}
