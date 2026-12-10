using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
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
        private Transform generatedVisual;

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
                generatedVisual = ExpansionItemArt.Model(itemId, transform);
        }

        protected override void Update()
        {
            base.Update();
            if (generatedVisual != null)
            {
                generatedVisual.localPosition = Vector3.up * (.24f + .055f * Mathf.Sin(Time.time * 2.5f) +
                    RoomInteractionAccent.ArrivalOffset(PresentationAge, .11f));
                generatedVisual.localRotation = Quaternion.Euler(0f, Time.time * 24f, 0f);
            }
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