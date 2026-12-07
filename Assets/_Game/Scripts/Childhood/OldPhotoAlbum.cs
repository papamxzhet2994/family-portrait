using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class OldPhotoAlbum
    {
        internal const string PropName = "FamilyAlbum";
        internal const string ImageResource = "OldBirthdayPrint";
        internal const string MemoryId = "old-birthday-page";
        internal const string Title = "Не задувай пока";
        internal const string Body = "На обороте снимка карандашом: «Не задувай пока, я не успела».";

        private readonly Transform model;
        internal bool Read { get; private set; }

        internal OldPhotoAlbum(Transform model) => this.model = model;

        internal bool IsNearby(PlayerCombat player) =>
            !Read && model != null && model.gameObject.activeInHierarchy && player.CanControl &&
            RunPickup.Within(player.transform, model.position, 1.55f);

        internal bool Open(PlayerCombat player)
        {
            if (!IsNearby(player))
                return false;
            RestoreRead();
            return true;
        }

        internal void RestoreRead()
        {
            Read = true;
            RoomPropView.ShowAlternate(model, "FamilyAlbumOpen");
        }
    }
}
