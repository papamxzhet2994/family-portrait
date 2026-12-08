using System;
using System.Collections.Generic;
using FamilyPortrait.Floors;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Challenges
{
    [CreateAssetMenu(menuName = "Family Portrait/Challenge")]
    public sealed class ChallengeDefinition : ScriptableObject
    {
        [Header("Menu, progress and reward")]
        [SerializeField] private string id, title, rewardTitle, unlockHint;
        [SerializeField, TextArea] private string description;
        [SerializeField, Min(0)] private int order;
        [SerializeField, Min(1), Tooltip("Увеличь при изменении правил или пулов, несовместимом со старым сохранением.")]
        private int revision = 1;
        [SerializeField] private bool requiresFloorClear;
        [SerializeField] private string prerequisiteId;

        [Header("Starting loadout")]
        [SerializeField] private string[] startingItems = Array.Empty<string>();
        [SerializeField] private string startingActiveItem;
        [SerializeField] private string[] randomStartingItems = Array.Empty<string>();
        [SerializeField, Range(0, 6)] private int randomStartingItemCount;
        [SerializeField] private string[] randomStartingActiveItems = Array.Empty<string>();
        [SerializeField, Range(0, 12)] private int startingCoins;
        [SerializeField, Range(0f, 20f)] private float maximumHealth;
        [SerializeField, Range(.15f, 5f)] private float damageMultiplier = 1f;
        [SerializeField, Range(.15f, 3f)] private float fireRateMultiplier = 1f, moveSpeedMultiplier = 1f;
        [SerializeField, Range(0, 3)] private int companionCount;

        [Header("Run rules")]
        [SerializeField] private bool suppressScream, noCoinEarnings, noShops, noHit;
        [SerializeField, Min(0)] private float timeLimitSeconds;
        [SerializeField, Range(.25f, 3f)] private float enemyHealthMultiplier = 1f, enemyTempoMultiplier = 1f;
        [SerializeField] private FloorModifier forcedModifiers;
        [SerializeField] private bool addSeededModifier;

        [Header("Optional allowed IDs · empty allows the normal pool")]
        [SerializeField] private string[] itemPool = Array.Empty<string>();
        [SerializeField] private string[] enemyPool = Array.Empty<string>();
        [SerializeField] private string[] roomPool = Array.Empty<string>();
        [SerializeField] private string[] bossPool = Array.Empty<string>();

        private static readonly FloorModifier[] DailyModifierTable =
        {
            FloorModifier.LostMemories, FloorModifier.Paranoia, FloorModifier.BrokenReality,
            FloorModifier.EmptyPockets, FloorModifier.UnwantedAttention, FloorModifier.Insomnia,
            FloorModifier.FalseHope, FloorModifier.FamilyPressure, FloorModifier.GoodMemories,
            FloorModifier.LuckyChildhood, FloorModifier.QuietDay, FloorModifier.StrangeBirthday
        };

        public static FloorModifier DailyModifiers(DailyRunRecipe recipe) =>
            recipe != null && recipe.IsValid() ? DailyModifierTable[recipe.modifierIndex] : FloorModifier.None;

        internal static ChallengeDefinition CreateDaily(DailyRunRecipe recipe)
        {
            if (recipe == null || !recipe.IsValid())
                return null;
            var definition = CreateInstance<ChallengeDefinition>();
            definition.hideFlags = HideFlags.HideAndDontSave;
            definition.id = DailyRunRules.ChallengeId;
            definition.title = "Забег дня";
            definition.description = FormattableString.Invariant($"Общий забег за {DailyRunRules.Date(recipe.day):dd.MM.yyyy} UTC");
            definition.revision = recipe.revision;
            definition.startingItems = recipe.ItemIds;
            definition.startingActiveItem = recipe.ActiveItemId;
            definition.startingCoins = recipe.StartingCoins;
            definition.maximumHealth = recipe.MaximumHealth;
            definition.damageMultiplier = recipe.DamageMultiplier;
            definition.fireRateMultiplier = recipe.FireRateMultiplier;
            definition.forcedModifiers = DailyModifiers(recipe);
            // Do not consult profile boss unlocks: the same three authored arenas are available to everyone.
            definition.bossPool = new[] { "dinner-arena", "no-signal-arena", "mr-cuddles-arena" };
            return definition;
        }

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public string RewardTitle => rewardTitle;
        public string UnlockHint => unlockHint;
        public int Order => order;
        public int Revision => Mathf.Max(1, revision);
        public string PrerequisiteId => prerequisiteId ?? string.Empty;
        public bool RequiresFloorClear => requiresFloorClear;

        public string StartingActiveItem => startingActiveItem ?? string.Empty;
        public int StartingCoins => Mathf.Clamp(startingCoins, 0, 12);
        // Zero retains the usual maximum health and all existing item effects.
        public float MaximumHealth => maximumHealth > 0f ? Mathf.Clamp(maximumHealth, .5f, 20f) : 0f;
        public float DamageMultiplier => Mathf.Clamp(damageMultiplier, .15f, 5f);
        public float FireRateMultiplier => Mathf.Clamp(fireRateMultiplier, .15f, 3f);
        public float MoveSpeedMultiplier => Mathf.Clamp(moveSpeedMultiplier, .15f, 3f);
        public int CompanionCount => Mathf.Clamp(companionCount, 0, 3);
        public bool SuppressScream => suppressScream;
        public bool NoCoinEarnings => noCoinEarnings;
        public bool NoShops => noShops;
        public bool NoHit => noHit;
        public float TimeLimitSeconds => Mathf.Max(0f, timeLimitSeconds);
        public float EnemyHealthMultiplier => Mathf.Clamp(enemyHealthMultiplier, .25f, 3f);
        public float EnemyTempoMultiplier => Mathf.Clamp(enemyTempoMultiplier, .25f, 3f);
        public FloorModifier ForcedModifiers => FloorModifierRules.IsValid(forcedModifiers) ? forcedModifiers : FloorModifier.None;

        public bool AllowsItem(string itemId) => IsAllowed(itemPool, itemId);
        public bool AllowsEnemy(string archetypeId) => IsAllowed(enemyPool, archetypeId);
        public bool AllowsRoom(string templateId) =>
            (!noShops || templateId != "exchange") && IsAllowed(roomPool, templateId);
        public bool AllowsBoss(string templateId) => IsAllowed(bossPool, templateId);

        public string[] StartingItemsForSeed(int seed)
        {
            var chosen = new List<string>();
            AddDistinct(chosen, startingItems);
            var alternatives = new List<string>();
            AddDistinct(alternatives, randomStartingItems);
            alternatives.RemoveAll(chosen.Contains);
            int count = Mathf.Min(Mathf.Clamp(randomStartingItemCount, 0, 6), alternatives.Count);
            for (int i = 0; i < count; i++)
            {
                int index = PickIndex(seed, i, 0xDEC0991Fu, alternatives.Count);
                chosen.Add(alternatives[index]);
                alternatives.RemoveAt(index);
            }
            return chosen.ToArray();
        }

        public string StartingActiveItemForSeed(int seed)
        {
            var valid = new List<string>();
            AddDistinct(valid, randomStartingActiveItems);
            return valid.Count == 0 ? StartingActiveItem : valid[PickIndex(seed, 0, 0x73507EEFu, valid.Count)];
        }

        public FloorModifier ModifiersForSeed(int seed)
        {
            var active = ForcedModifiers;
            if (!addSeededModifier)
                return active;

            int total = 0;
            foreach (var choice in FloorModifierRules.Definitions)
                if (Eligible(choice.Id))
                    total += choice.Weight;
            if (total == 0)
                return active;
            int roll = PickIndex(seed, 0, 0x37A5C093u, total);
            foreach (var choice in FloorModifierRules.Definitions)
                if (Eligible(choice.Id) && (roll -= choice.Weight) < 0)
                    return active | choice.Id;
            return active;

            bool Eligible(FloorModifier candidate) =>
                (active & candidate) == 0 && FloorModifierRules.IsValid(active | candidate);
        }

        private int PickIndex(int seed, int index, uint salt, int count)
        {
            // Moving a definition in the menu does not change any of its seeded builds.
            uint key = 2166136261u;
            foreach (char symbol in id ?? string.Empty)
                key = unchecked((key ^ symbol) * 16777619u);
            return (int)(FloorRoutePlan.RollForRoom(seed, unchecked((int)key + index * 257), salt) % (uint)count);
        }

        private static bool IsAllowed(string[] allowed, string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            if (allowed == null || allowed.Length == 0)
                return true;
            return Array.IndexOf(allowed, value) >= 0;
        }

        private static void AddDistinct(List<string> result, string[] ids)
        {
            if (ids == null)
                return;
            foreach (string value in ids)
                if (!string.IsNullOrWhiteSpace(value) && !result.Contains(value))
                    result.Add(value);
        }

        internal bool CanRegister
        {
            get
            {
                if (string.IsNullOrWhiteSpace(id) || id == DailyRunRules.ChallengeId || id.Length > 48 || string.IsNullOrWhiteSpace(title) ||
                    string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(rewardTitle) ||
                    !FloorModifierRules.IsValid(forcedModifiers) || suppressScream && CompanionCount == 0)
                    return false;
                foreach (char ch in id)
                    if (!(ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))
                        return false;
                return true;
            }
        }
    }
}
