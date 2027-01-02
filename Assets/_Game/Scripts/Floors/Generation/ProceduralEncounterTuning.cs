using System;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    [Serializable]
    public sealed class ProceduralEncounterTuning
    {
        [Serializable]
        public sealed class Actor
        {
            // FloorGeneration has no dependency on the gameplay assembly. IDs are stable
            // Archetype enum names (e.g. Whisper), not localized names or enum ordinals.
            public string id;
            [Min(0)] public int sinceVersion;
            [Range(1, 16)] public int threat = 1;
            [Range(0, 100)] public int weight = 10;
            [Tooltip("First-floor recipe 5 ordinary weight; -1 uses the original weight.")]
            [Range(-1, 100)] public int refreshedWeight = -1;
            [Tooltip("Recipe 6 ordinary threat/weight overrides; old saved runs use the original fields.")]
            [Range(0, 16)] public int balancedThreat;
            [Tooltip("Tactical recipe: 1 small, 2 ordinary, 3 ranged/charge, 4 summon/support.")]
            [Range(0, 6)] public int tacticalThreat;
            [Min(0)] public float tacticalHealth;
            [Range(.75f, 1.35f)] public float tacticalMoveMultiplier = 1f;
            public bool tacticalHeavy;
            [Range(-1, 100)] public int balancedWeight = -1;
            [Range(0, 100)] public int invasionWeight;
            [Range(1, 10)] public int firstDepth = 1;
            [Min(0)] public float minArea;
            [Range(1, 5)] public int maxCopies = 3;
        }

        public Actor[] actors = Array.Empty<Actor>();
        [Tooltip("Relative weights of ordinary groups of 1, 2, 3, 4 and 5.")]
        public int[] sizeWeights = { 26, 27, 24, 14, 9 };
        public int[] balancedEarlySizes = { 34, 45, 21, 0, 0 };
        public int[] balancedNormalSizes = { 15, 36, 34, 12, 3 };
        public int[] balancedHardSizes = { 10, 29, 38, 17, 6 };
        [Range(3, 8)] public int balancedOpeningBudget = 4;
        [Range(1, 23)] public int tacticalMinBudget = 3;
        [Range(1, 23)] public int tacticalMaxBudget = 7;
        [Range(1, 23)] public int tacticalCrampedBudget = 4;
        [Range(0, 100)] public int tacticalRareRewardChance = 12;
        [Range(1, 5)] public int earlyCount = 3;
        [Range(1, 5)] public int confinedCount = 3;
        [Range(0, 3)] public int rangedLimit = 1;
        [Min(0)] public float confinedArea = 145f;
        [Min(0)] public float confinedWidth = 9.5f;
        [Range(0, 3)] public int lateBudgetBonus = 1;
        [Range(0, 100)] public int sameSpeciesPairChance;
        [Range(0, 100)] public int balancedDuoChance = 21;
        [Range(0, 100)] public int packChance;
        [Range(0, 2)] public int packsPerFloor = 1;
        [Range(0, 100)] public int invasionChance;
        [Range(0, 2)] public int invasionsPerFloor = 1;
        [Range(2, 10)] public int invasionDepth = 4;
        [Min(0)] public float invasionArea = 175f;
        [Min(0)] public float invasionWidth = 10f;
        [Range(10, 12)] public int invasionMin = 10;
        [Range(10, 12)] public int invasionMax = 12;
        [Range(10, 24)] public int invasionBudget = 14;
        [Range(.25f, .8f)] public float invasionHealth = .42f;
    }
}
