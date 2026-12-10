using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Difficulty
{
    [CreateAssetMenu(menuName = "Family Portrait/Run Difficulty")]
    public sealed class DifficultyDefinition : ScriptableObject
    {
        public const int HardRevision = 1;

        [SerializeField] private RunDifficulty mode;
        [SerializeField, Min(0)] private int revision;
        [SerializeField, Range(0, 100)] private int curseChance = 48;
        [SerializeField, Range(0, 2)] private int encounterBudgetBonus;
        [SerializeField, Range(0, 40)] private int eliteChanceBonus;
        [SerializeField, Range(0, 40)] private int specialChanceBonus;
        [SerializeField, Range(1, 2)] private int eliteRoomLimit = 1;
        [SerializeField] private bool earlierMixedGroups;
        [SerializeField] private bool extraBossPatterns, extraChallengeEnemy;
        [SerializeField, Range(0, 100)] private int wardrobeChance = 100;
        [SerializeField, Range(1, 4)] private int backpackEvery = 1;
        [SerializeField, Range(0, 2)] private int coinDropReduction;
        [SerializeField, Range(0, 2)] private int shopSurcharge;
        [SerializeField, Range(0, 100)] private int demandingRewardChance;
        [SerializeField, Range(-1, 100)] private int chestTrapChance = -1;
        [SerializeField, Range(0f, 1.5f)] private float earlyHazardGrace = .65f;
        [SerializeField, Range(.22f, .5f)] private float hazardReactionSeconds = .34f;

        public RunDifficulty Mode => mode;
        public int Revision => revision;
        public int CurseChance => Mathf.Clamp(curseChance, 0, 100);
        public int EncounterBudgetBonus => Mathf.Clamp(encounterBudgetBonus, 0, 2);
        public int EliteChanceBonus => Mathf.Clamp(eliteChanceBonus, 0, 40);
        public int SpecialChanceBonus => Mathf.Clamp(specialChanceBonus, 0, 40);
        public int EliteRoomLimit => Mathf.Clamp(eliteRoomLimit, 1, 2);
        public bool EarlierMixedGroups => earlierMixedGroups;
        public bool ExtraBossPatterns => extraBossPatterns;
        public bool ExtraChallengeEnemy => extraChallengeEnemy;
        public int WardrobeChance => Mathf.Clamp(wardrobeChance, 0, 100);
        public int BackpackEvery => Mathf.Clamp(backpackEvery, 1, 4);
        public int CoinDropReduction => Mathf.Clamp(coinDropReduction, 0, 2);
        public int ShopSurcharge => Mathf.Clamp(shopSurcharge, 0, 2);
        public int DemandingRewardChance => Mathf.Clamp(demandingRewardChance, 0, 100);
        public int ChestTrapChance => Mathf.Clamp(chestTrapChance, -1, 100);
        public float EarlyHazardGrace => Mathf.Clamp(earlyHazardGrace, 0f, 1.5f);
        public float HazardReactionSeconds => Mathf.Clamp(hazardReactionSeconds, .22f, .5f);

        private static DifficultyDefinition normal, hard;

        public static DifficultyDefinition For(RunDifficulty selected)
        {
            if (selected == RunDifficulty.Hard)
                return hard != null ? hard : hard = Load(selected);
            return normal != null ? normal : normal = Load(RunDifficulty.Normal);
        }

        private static DifficultyDefinition Load(RunDifficulty selected)
        {
            var asset = Resources.Load<DifficultyDefinition>($"Difficulties/{selected}");
            if (asset != null && asset.mode == selected &&
                asset.revision == (selected == RunDifficulty.Hard ? HardRevision : 0))
                return asset;

            // Keep a playable runtime profile if a development build lacks a tuning asset.
            var fallback = CreateInstance<DifficultyDefinition>();
            fallback.hideFlags = HideFlags.HideAndDontSave;
            fallback.mode = selected;
            if (selected == RunDifficulty.Hard)
            {
                fallback.revision = HardRevision;
                fallback.curseChance = 74;
                fallback.encounterBudgetBonus = 1;
                fallback.eliteChanceBonus = 23;
                fallback.specialChanceBonus = 24;
                fallback.eliteRoomLimit = 2;
                fallback.earlierMixedGroups = fallback.extraBossPatterns = fallback.extraChallengeEnemy = true;
                fallback.wardrobeChance = 58;
                fallback.backpackEvery = 2;
                fallback.coinDropReduction = 1;
                fallback.shopSurcharge = 1;
                fallback.demandingRewardChance = 44;
                fallback.chestTrapChance = 54;
                fallback.earlyHazardGrace = .37f;
                fallback.hazardReactionSeconds = .30f;
            }
            return fallback;
        }
    }
}
