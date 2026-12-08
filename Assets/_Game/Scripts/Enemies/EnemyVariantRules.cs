using System;
using FamilyPortrait.Floors;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Enemies
{
    internal enum EnemyVariant { None, Aggressive, Unstable, Resonant, Armored, Infected, Elite }

    internal static class EnemyVariantRules
    {
        internal static bool ShouldRoll(uint floorSeed) => Mix(floorSeed ^ 0xccbf1u) % 100u < 69u;

        internal static EnemyVariant ForEncounter(uint seed, int depth, float area, int budget,
            Kind first, Kind? second, int slot) =>
            ForModifiedEncounter(seed, depth, area, budget, first, second, slot, false);

        internal static EnemyVariant ForModifiedEncounter(uint seed, int depth, float area, int budget,
            Kind first, Kind? second, int slot, bool preferRare)
        {
            if (depth < 2 || area < 124f || slot < 0 || slot > 1 || slot == 1 && !second.HasValue)
                return EnemyVariant.None;
            int spare = budget - BaseCost(first) - (second.HasValue ? BaseCost(second.Value) : 0);
            if (spare < 1)
                return EnemyVariant.None;
            int startSlot = second.HasValue ? (int)(Mix(seed ^ 0xbe97d1u) & 1u) : 0;
            for (int attempt = 0; attempt < (second.HasValue ? 2 : 1); ++attempt)
            {
                int candidateSlot = startSlot ^ attempt;
                Kind kind = candidateSlot == 0 ? first : second.Value;
                uint typeRoll = Mix(seed ^ (0x4ab0261u * (uint)(candidateSlot + 1)));
                if (preferRare)
                {
                    EnemyVariant firstRare = (typeRoll & 1u) == 0u ? EnemyVariant.Resonant : EnemyVariant.Infected;
                    var secondRare = firstRare == EnemyVariant.Resonant ? EnemyVariant.Infected : EnemyVariant.Resonant;
                    if (Allowed(firstRare, kind, depth, area, spare, second.HasValue))
                        return slot == candidateSlot ? firstRare : EnemyVariant.None;
                    if (Allowed(secondRare, kind, depth, area, spare, second.HasValue))
                        return slot == candidateSlot ? secondRare : EnemyVariant.None;
                }
                for (int offset = 0; offset < 6; offset++)
                {
                    var variant = (EnemyVariant)(1 + (int)((typeRoll + (uint)offset) % 6u));
                    if (!Allowed(variant, kind, depth, area, spare, second.HasValue))
                        continue;
                    return slot == candidateSlot ? variant : EnemyVariant.None;
                }
            }
            return EnemyVariant.None;
        }

        private static bool Allowed(EnemyVariant variant, Kind kind, int depth, float area, int spare, bool pair) => variant switch
        {
            EnemyVariant.Aggressive => kind is Kind.Whisper or Kind.Crawler or Kind.Toy,
            EnemyVariant.Unstable => true,
            EnemyVariant.Resonant => !pair && (kind is Kind.Watcher or Kind.Whisper),
            EnemyVariant.Armored => kind is Kind.Whisper or Kind.Toy or Kind.Tantrum,
            EnemyVariant.Infected => area >= 146f && kind is (Kind.Crawler or Kind.Toy or Kind.Tantrum),
            EnemyVariant.Elite => !pair && spare >= 2 && depth >= 4 && area >= 156f &&
                kind is (Kind.Whisper or Kind.Watcher),
            _ => false
        };

        // Same base prices as EnemyEncounter; a variant spends one remaining point, elite two.
        internal static int BaseCost(Kind kind) => kind switch { Kind.Whisper => 1, Kind.Mockery => 3, _ => 2 };

        internal static float ArmorScale(Vector3 forward, Vector3 incoming)
        {
            forward.y = incoming.y = 0f;
            return incoming.sqrMagnitude > .0001f &&
                Vector3.Dot(forward.normalized, -incoming.normalized) >= .53f ? .45f : 1f;
        }

        private static uint Mix(uint value)
        {
            value ^= value >> 16;
            value = unchecked(value * 0x7feb352du);
            value ^= value >> 15;
            value = unchecked(value * 0x846ca68bu);
            return value ^ (value >> 16);
        }
    }
}
