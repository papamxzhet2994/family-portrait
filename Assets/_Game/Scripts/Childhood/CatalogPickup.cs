using FamilyPortrait.Audio;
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

        // Serialized so Instantiate clones both the definition and the marker from runtime prototypes.
        [SerializeField] private bool expansion;

        internal void ConfigureExpansion(string id, string name, string body)
        {
            itemId = id;
            title = name;
            description = body;
            expansion = true;
        }

        protected override void Awake()
        {
            base.Awake();
            if (expansion)
            {
                var art = ExpansionItemArt.Model(itemId, transform);
                if (art != null)
                {
                    art.localPosition = Vector3.up * .24f;
                    BindVisual(art);
                }
            }
            else
                StableVisual = RewardModelArt.TryInstall(itemId, Visual);
        }

        public string ItemId => itemId;
        public override string ItemName => title;
        public override string Effect => description;
        public override Sprite Icon => !expansion || icon != null ? icon : icon = ExpansionItemArt.Icon(itemId);
        protected override bool Equip(PlayerCombat player)
        {
            if (!player.EquipItem(itemId))
                return false;
            if (expansion)
                Stage02Audio.Active?.TryPlayItemAccent(ExpansionItemArt.Cue(itemId), transform.position, .52f);
            return true;
        }
    }
}