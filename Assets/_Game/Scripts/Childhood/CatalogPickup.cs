using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class CatalogPickup : RunPickup
    {
        [SerializeField] private string itemId;
        [SerializeField] private string title;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;

        public string ItemId => itemId;
        public override string ItemName => title;
        public override string Effect => description;
        public override Sprite Icon => icon;
        protected override bool Equip(PlayerCombat player) => player.EquipItem(itemId);
    }
}