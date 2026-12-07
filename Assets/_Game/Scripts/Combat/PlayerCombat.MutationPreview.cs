#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private HashSet<string> editorMutationIds;

        // Only the visual resolver reads this override. Null restores the actual loadout;
        // an empty selection is the original appearance, not an empty run inventory.
        public void PreviewMutationLook(IEnumerable<string> itemIds)
        {
            editorMutationIds = itemIds != null ? new HashSet<string>(itemIds, System.StringComparer.Ordinal) : null;
            RefreshRunLook();
        }

        public Vector3 PreviewMouthOrigin => MouthOrigin();
    }
}
#endif
