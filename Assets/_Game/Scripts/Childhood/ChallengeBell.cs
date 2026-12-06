using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class ChallengeBell : MonoBehaviour
    {
        [SerializeField, Min(.5f)] private float interactionRadius = 1.65f;
        [SerializeField] private Light lamp;

        internal bool CanReach(Transform player) => isActiveAndEnabled &&
            RunPickup.Within(player, transform.position, interactionRadius);

        internal void Ring()
        {
            if (lamp != null)
                lamp.enabled = false;
        }
    }
}