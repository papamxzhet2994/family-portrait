using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [CreateAssetMenu(menuName = "Family Portrait/Items/Childhood reward catalog")]
    public sealed class ItemRewardCatalog : ScriptableObject
    {
        public const string ResourcePath = "ChildhoodRewards/ItemRewardCatalog";

        [SerializeField] private CatalogPickup feedback;
        [SerializeField] private CatalogPickup delay;
        [SerializeField] private CatalogPickup chorus;
        [SerializeField] private CatalogPickup secondVoice;

        public bool Ready => feedback != null && feedback.ItemId == "feedback" &&
            delay != null && delay.ItemId == "delay";

        // Independent of the layout generator and of the order rooms are visited.
        public CatalogPickup Pick(int seed, bool treasure)
        {
            uint mixed = unchecked((uint)seed * 2654435761u);
            bool primaryInTreasure = (mixed & 0x80000000u) != 0;
            bool alternateKit = ((uint)seed & 4u) != 0 && chorus != null && secondVoice != null &&
                chorus.ItemId == "chorus" && secondVoice.ItemId == "second_voice";
            if (alternateKit)
                return treasure == primaryInTreasure ? chorus : secondVoice;
            return treasure == primaryInTreasure ? feedback : delay;
        }
    }
}