using System;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    // Body, skin, rig and Animator are already serialized together by the importer/prefab.
    // Only the rigid headphone props need substitution under the original Timeline anchors.
    [DisallowMultipleComponent]
    public sealed class AdamAppearance : MonoBehaviour
    {
        [SerializeField] private GameObject wornHeadphones;

        // The album can fit its articulated set before Timeline wakes this actor.
        internal void RetireHeadphones() => wornHeadphones = null;

        private void Awake()
        {
            if (wornHeadphones == null)
                return;

            foreach (Transform item in GetComponentsInChildren<Transform>(true))
            {
                if (item.name != "Red wired headphones · worn" &&
                    !item.name.StartsWith("Адам · снимает наушники", StringComparison.Ordinal) &&
                    !item.name.StartsWith("Адам · поднимает наушники", StringComparison.Ordinal))
                    continue;

                AdamHeadsetView.Replace(item, wornHeadphones);
            }
        }
    }
}
