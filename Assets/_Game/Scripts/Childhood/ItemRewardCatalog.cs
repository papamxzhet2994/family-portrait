using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [CreateAssetMenu(menuName = "Family Portrait/Items/Childhood reward catalog")]
    public sealed class ItemRewardCatalog : ScriptableObject
    {
        public const string ResourcePath = "ChildhoodRewards/ItemRewardCatalog";

        [SerializeField] private CatalogPickup feedback;
        [SerializeField] private CatalogPickup delay;

        public bool Ready => feedback != null && feedback.ItemId == "feedback" &&
            delay != null && delay.ItemId == "delay";

        // Independent of the layout generator and of the order rooms are visited.
        public CatalogPickup Pick(int seed, bool treasure)
        {
            uint mixed = unchecked((uint)seed * 2654435761u);
            bool feedbackFirst = (mixed & 0x80000000u) != 0;
            return treasure == feedbackFirst ? feedback : delay;
        }
    }
}