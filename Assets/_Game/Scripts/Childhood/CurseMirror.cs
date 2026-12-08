using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class CurseMirror : MonoBehaviour
    {
        [SerializeField, Min(.5f)] private float interactionRadius = 1.65f;
        [SerializeField, Min(1)] private int price = 2;
        [SerializeField] private Light offerLight;

        public bool Paid { get; private set; }

        internal bool CanReach(Transform player) => isActiveAndEnabled && !Paid &&
            RunPickup.Within(player, transform.position, interactionRadius);

        internal string Offer(PlayerCombat player, RunPickup prize, string visiblePrize, string warning)
        {
            if (prize == null || !CanReach(player.transform))
                return null;
            return player.Health.CanSpendHealth(price, 1f)
                ? $"{price} ОЗ → {visiblePrize ?? prize.ItemName}{warning}"
                : $"Цена: {price} ОЗ. Нужно {price + 1} ОЗ";
        }

        internal bool TryPay(PlayerCombat player)
        {
            if (!CanReach(player.transform) || !player.CanControl ||
                !player.Health.TrySpendHealth(price, 1f))
                return false;
            RestoreCheckpointPaid();
            return true;
        }

        internal void RestoreCheckpointPaid()
        {
            if (Paid) return;
            Paid = true;
            if (offerLight != null)
                offerLight.intensity *= .3f;
        }
    }
}
