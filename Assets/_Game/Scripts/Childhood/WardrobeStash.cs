using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class WardrobeStash
    {
        internal const string PropName = "TallWardrobe";
        internal const string Prompt = "Взять бинт из шкафа";
        private const float HealAmount = 1.5f;

        private readonly Transform closed;
        private bool used;

        internal WardrobeStash(Transform closed) => this.closed = closed;

        internal bool CheckpointUsed => used;

        internal bool IsNearby(PlayerCombat player) =>
            !used && closed != null && closed.gameObject.activeInHierarchy && player.CanControl &&
            player.Health.Current < player.Health.Max &&
            RunPickup.Within(player.transform, closed.position, 1.85f);

        internal float Take(PlayerCombat player)
        {
            if (!IsNearby(player))
                return 0f;

            Health health = player.Health;
            float before = health.Current;
            health.Heal(player.TacticalBalance ? 1f : HealAmount);
            float recovered = health.Current - before;
            if (recovered <= 0f)
                return 0f;

            RestoreCheckpointUsed();
            Stage02Audio.Active?.PlayWardrobeLatch(closed.position);
            return recovered;
        }

        internal void RestoreCheckpointUsed()
        {
            if (used)
                return;
            used = true;

            if (ChildhoodIFurnitureArt.TryShowAlternate(closed, "TallWardrobeOpen"))
                return;
            var model = Resources.Load<GameObject>("TallWardrobeOpen");
            if (model == null || closed == null)
                return;

            var view = Object.Instantiate(model, closed.parent, false);
            view.transform.SetLocalPositionAndRotation(closed.localPosition, closed.localRotation);
            view.transform.localScale = closed.localScale;
            foreach (Transform node in view.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = closed.gameObject.layer;
            // Keep the original colliders and footprint; the opened leaf is presentation only.
            foreach (var renderer in closed.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        }
    }
}
