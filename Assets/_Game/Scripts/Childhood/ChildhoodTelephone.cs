using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class ChildhoodTelephone
    {
        internal const string PropName = "RotaryTelephone";
        internal const string AudioResource = "ChildhoodTelephone";
        internal const string MemoryId = "telephone-line";
        internal const string Title = "На проводе";
        internal const string Line = "Соня: Хочешь, потом прогуляемся?";

        private readonly Transform anchor;
        private bool used;

        internal ChildhoodTelephone(Transform anchor) => this.anchor = anchor;

        internal bool CheckpointUsed => used;
        internal void RestoreCheckpointUsed() => used = true;

        internal bool IsNearby(PlayerCombat player) =>
            !used && anchor != null && anchor.gameObject.activeInHierarchy &&
            RunPickup.Within(player.transform, anchor.position, 1.65f);

        internal float DistanceSquared(Vector3 position) =>
            Vector3.ProjectOnPlane(anchor.position - position, Vector3.up).sqrMagnitude;

        internal bool Answer(PlayerCombat player)
        {
            if (!player.CanControl || !IsNearby(player))
                return false;

            used = true;
            Stage02Audio.Active?.PlayTelephone(anchor.position);
            return true;
        }
    }
}
