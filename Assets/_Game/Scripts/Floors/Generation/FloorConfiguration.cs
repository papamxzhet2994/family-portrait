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
        [SerializeField] private RoomTemplate[] templates = System.Array.Empty<RoomTemplate>();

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
        public IReadOnlyList<RoomTemplate> Templates => templates;
    }
}
