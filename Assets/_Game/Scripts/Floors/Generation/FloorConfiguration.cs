using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    [CreateAssetMenu(menuName = "Family Portrait/Floor Configuration")]
    public sealed class FloorConfiguration : ScriptableObject
    {
        [SerializeField, Range(8, 24)] private int minRooms = 8;
        [SerializeField, Range(8, 24)] private int maxRooms = 12;
        [SerializeField, Range(3, 10)] private int minimumBossDistance = 4;
        [SerializeField, Range(0, 64)] private int generationAttempts = 24;
        [SerializeField, Range(0, 100)] private int shopChance = 70;
        [SerializeField, Range(0, 100)] private int secretChance = 60;
        [SerializeField, Range(0, 100)] private int eventChance = 75;
        [SerializeField, Range(0, 100)] private int challengeChance = 55;
        [SerializeField, Range(0, 100)] private int curseChance = 45;
        [SerializeField, Range(0, 100)] private int choiceChance = 42;
        [SerializeField, Range(0, 100)] private int sonyaChance = 32;
        [SerializeField, Range(0, 100)] private int abandonedChance = 42;
        [SerializeField, Range(0, 65)] private int rareRewardChance;
        [Tooltip("Combined rare odds in the standard campaign. Zero keeps the legacy reward recipe.")]
        [SerializeField, Range(0, 65)] private int campaignRareRewardChance;
        [SerializeField] private EncounterTuning encounters = new();
        [SerializeField] private ProceduralEncounterTuning proceduralEncounters = new();
        [SerializeField] private RoomTemplate[] templates = System.Array.Empty<RoomTemplate>();
        [SerializeField] private bool preferDistinctCombatTemplates;
        [Tooltip("Combat templates that can become a memory of Sonya on this floor.")]
        [SerializeField] private RoomTemplate[] sonyaReplacementTemplates = System.Array.Empty<RoomTemplate>();

        public int MinRooms => Mathf.Clamp(minRooms, 8, 24);
        public int MaxRooms => Mathf.Clamp(maxRooms, MinRooms, 24);
        public int MinimumBossDistance => Mathf.Clamp(minimumBossDistance, 3, MinRooms - 3);
        public int GenerationAttempts => Mathf.Clamp(generationAttempts, 0, 64);
        public int ShopChance => Mathf.Clamp(shopChance, 0, 100);
        public int SecretChance => Mathf.Clamp(secretChance, 0, 100);
        public int EventChance => Mathf.Clamp(eventChance, 0, 100);
        public int ChallengeChance => Mathf.Clamp(challengeChance, 0, 100);
        public int CurseChance => Mathf.Clamp(curseChance, 0, 100);
        public int ChoiceChance => Mathf.Clamp(choiceChance, 0, 100);
        public int SonyaChance => Mathf.Clamp(sonyaChance, 0, 100);
        public int AbandonedChance => Mathf.Clamp(abandonedChance, 0, 100);
        public int RareRewardChance => Mathf.Clamp(rareRewardChance, 0, 65);
        public int CampaignRareRewardChance => Mathf.Clamp(campaignRareRewardChance, 0, 65);
        public EncounterTuning Encounters => encounters ??= new EncounterTuning();
        public ProceduralEncounterTuning ProceduralEncounters => proceduralEncounters;
        public IReadOnlyList<RoomTemplate> Templates => templates;
        internal System.ReadOnlySpan<RoomTemplate> TemplateSpan => templates;
        internal bool PreferDistinctCombatTemplates => preferDistinctCombatTemplates;
        internal bool AllowPaidDoors { get; private set; } = true;

        internal bool CanReplaceWithSonya(RoomTemplate template)
        {
            // Preserve the original recipe for shipped catalogs and saved layouts.
            if (sonyaReplacementTemplates is { Length: > 0 })
                return System.Array.IndexOf(sonyaReplacementTemplates, template) >= 0;
            return template.Identifier.StartsWith("sonya-", System.StringComparison.Ordinal) ||
                template.Identifier.StartsWith("living-", System.StringComparison.Ordinal) ||
                template.Identifier == "wardrobes";
        }

        // Separate runtime rules without changing the saved inspector asset or the regular floor.
        public FloorConfiguration WithChallengeRules(System.Predicate<RoomTemplate> allowed, bool noShops, bool noCoins)
        {
            var copy = Instantiate(this);
            var filtered = new List<RoomTemplate>(templates.Length);
            foreach (var template in templates)
                if (template != null && (allowed == null || allowed(template)))
                    filtered.Add(template);
            copy.templates = filtered.ToArray();
            if (noShops)
                copy.shopChance = copy.curseChance = 0;
            copy.AllowPaidDoors = !noCoins;
            return copy;
        }
    }
    [System.Serializable]
    public sealed class EncounterTuning
    {
        [SerializeField, Range(2, 5)] private int earlyBudget = 2;
        [SerializeField, Range(3, 8)] private int lateBudget = 6;
        [SerializeField, Range(2, 5)] private int crampedBudget = 3;
        [SerializeField, Range(0, 100)] private int specialChance = 58;
        [SerializeField, Range(0, 40)] private int eliteChance = 18;
        [SerializeField, Range(0, 3)] private int maxSpecialRooms = 2;
        [SerializeField, Range(2, 5)] private float entryClearance = 2.8f;
        [SerializeField, Range(.75f, 3f)] private float waveDelay = 1.45f;
        [SerializeField, Range(.55f, 2f)] private float ambushDelay = .9f;
        [SerializeField, Range(.15f, .8f)] private float attackGap = .32f;
        [Tooltip("Whisper, Watcher, Toy, Crawler, Mockery, Tantrum")]
        [SerializeField] private int[] costs = { 1, 2, 2, 2, 3, 2 };

        public int EarlyBudget => Mathf.Clamp(earlyBudget, 2, 5);
        public int LateBudget => Mathf.Clamp(lateBudget, EarlyBudget, 8);
        public int CrampedBudget => Mathf.Clamp(crampedBudget, 2, LateBudget);
        public int SpecialChance => Mathf.Clamp(specialChance, 0, 100);
        public int EliteChance => Mathf.Clamp(eliteChance, 0, 40);
        public int MaxSpecialRooms => Mathf.Clamp(maxSpecialRooms, 0, 3);
        public float EntryClearance => Mathf.Clamp(entryClearance, 2f, 5f);
        public float WaveDelay => Mathf.Clamp(waveDelay, .75f, 3f);
        public float AmbushDelay => Mathf.Clamp(ambushDelay, .55f, 2f);
        public float AttackGap => Mathf.Clamp(attackGap, .15f, .8f);

        public int Cost(int archetype) => costs != null && archetype >= 0 && archetype < costs.Length
            ? Mathf.Clamp(costs[archetype], 1, 8) : archetype == 0 ? 1 : archetype == 4 ? 3 : 2;
    }

}
