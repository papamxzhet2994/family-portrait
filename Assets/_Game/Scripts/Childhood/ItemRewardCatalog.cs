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
        [SerializeField] private CatalogPickup distortion;
        [SerializeField] private CatalogPickup overdrive;
        [SerializeField] private CatalogPickup sisterGift;
        [SerializeField] private CatalogPickup lastCookie;

        public Sprite SisterGiftIcon => sisterGift != null ? sisterGift.Icon : null;

        public bool Ready => feedback != null && feedback.ItemId == "feedback" &&
            delay != null && delay.ItemId == "delay";

        // Independent of the layout generator and of the order rooms are visited.
        public CatalogPickup Pick(int seed, bool treasure)
        {
            uint mixed = unchecked((uint)seed * 2654435761u);
            bool primaryInTreasure = (mixed & 0x80000000u) != 0;
            uint kit = (uint)seed % 16u / 4u;
            if (kit == 3u && sisterGift != null && lastCookie != null &&
                sisterGift.ItemId == "sister_gift" && lastCookie.ItemId == "last_cookie")
                return treasure == primaryInTreasure ? sisterGift : lastCookie;
            if (kit == 2u && distortion != null && overdrive != null &&
                distortion.ItemId == "distortion" && overdrive.ItemId == "overdrive")
                return treasure == primaryInTreasure ? distortion : overdrive;
            if (kit == 1u && chorus != null && secondVoice != null &&
                chorus.ItemId == "chorus" && secondVoice.ItemId == "second_voice")
                return treasure == primaryInTreasure ? chorus : secondVoice;
            return treasure == primaryInTreasure ? feedback : delay;
        }
    }
}