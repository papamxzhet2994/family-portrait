using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FamilyPortrait.Combat;

namespace FamilyPortrait.Childhood
{
    internal enum BuildPool { Treasure, Combat, Shop, Boss, Secret, Challenge, Curse, Special }

    [Flags]
    internal enum BuildRole { Passive=1, Active=2, Attack=4, Defense=8, Mobility=16, Economy=32, Conditional=64, Tradeoff=128 }

    [Flags]
    internal enum BuildAttackTrait { None=0, Pierce=1, Cascade=2, HurtPulse=4 }

    public sealed partial class ItemRewardCatalog
    {
        [Serializable]
        internal sealed class BuildRule
        {
            public string id;
            [Range(0,4)] public int quality;
            public BuildRole roles;
            public BuildAttackTrait attackTraits;
            public BuildStatBonus stats;
            public string descriptionOverride;
            public float activePower, activeDuration;
            // Each index is a separate source weight. Zero excludes that source.
            public int[] weights;
            internal int Weight(BuildPool source) => weights != null && (int)source < weights.Length ?
                Mathf.Clamp(weights[(int)source], 0, 1000) : 0;
        }

        [Serializable]
        internal struct BuildStatBonus
        {
            public float damage, radius, move, rate, rateAdd, range, rangeRatio, health, knockback, spread, minSpread, velocity, procChance;
            public int impulses;
        }

        [SerializeField] private BuildRule[] buildRules = Array.Empty<BuildRule>();
        internal IReadOnlyList<BuildRule> BuildRules => buildRules;
        private Dictionary<string,BuildRule> buildIndex;
#if UNITY_EDITOR
        private void OnValidate() => buildIndex = null;
#endif
        internal BuildRule Rule(string id)
        {
            if (buildIndex == null)
            {
                buildIndex = new Dictionary<string,BuildRule>(StringComparer.Ordinal);
                foreach (var rule in buildRules) if (rule != null && !string.IsNullOrEmpty(rule.id)) buildIndex[rule.id] = rule;
            }
            return id != null && buildIndex.TryGetValue(id, out var item) ? item : null;
        }
        internal int Quality(string id) => Rule(id)?.quality ?? 0;
        internal bool HasBuildRules => buildRules.Length > 0;

        // A sorted, weighted lottery uses a single independent hash. Quality is never used
        // as a probability, and an eligible rare/common bucket is exhausted before fallback.
        internal string PickBuildId(int seed, int contentSeed, uint salt, BuildPool source, bool? rare,
            int tier, ISet<string> excluded, bool active = false, Func<string,bool> allow = null, bool strictRare = false)
        {
            var candidates = buildRules.Where(r => r != null && r.Weight(source) > 0 &&
                ((r.roles & BuildRole.Active) != 0) == active &&
                !excluded.Contains(r.id) && ExpansionItemCatalog.Available(r.id, tier) &&
                (allow == null || allow(r.id))).OrderBy(r => r.id, StringComparer.Ordinal).ToArray();
            if (rare.HasValue && !active)
            {
                var wanted = candidates.Where(r => IsBuildRare(r.id) == rare.Value).ToArray();
                if (wanted.Length > 0 || strictRare) candidates = wanted;
            }
            int total = candidates.Sum(r => r.Weight(source));
            if (total <= 0) return null;
            int roll = (int)(ExpansionItemCatalog.Roll(seed, contentSeed, salt) % (uint)total);
            foreach (var rule in candidates)
            {
                roll -= rule.Weight(source);
                if (roll < 0) return rule.id;
            }
            return null;
        }

        private bool IsBuildRare(string id) => id is "tinnitus" or "perfect_child" or "independence" or
            "happy_birthday" or "screaming_inside" or "childhood_photograph" or "not_good_enough" or "empty_chair" ||
            ExpansionItemCatalog.IsRarePassive(id);

        internal CatalogPickup FindBuildPassive(string id) => string.IsNullOrEmpty(id) ? null :
            Entries().FirstOrDefault(candidate => candidate != null && candidate.ItemId == id);
    }
}
