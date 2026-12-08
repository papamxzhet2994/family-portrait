using UnityEngine;

namespace FamilyPortrait.Combat
{
    // The logical source of an independent emitter is Adam even when it lives under the room.
    [DisallowMultipleComponent]
    internal sealed class RunDamageOwner : MonoBehaviour
    {
        internal PlayerCombat Owner { get; set; }
    }
}
