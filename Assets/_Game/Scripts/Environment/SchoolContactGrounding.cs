using System;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    // The tiny imported mesh is shared by all instances of the authored room.
    // No runtime mesh/material is allocated even for speculative warmup rooms
    // that may be destroyed without ever becoming active.
    internal static class SchoolContactGrounding
    {
        internal static Mesh Find(Transform room)
        {
            // The authored variant name is the key, not the shared template ID.
            // Thus both old checkpoints and all rectangular/corner-cut variants
            // use their own actual furnishing positions.
            string id = room.name;
            const string clone = "(Clone)";
            if (id.EndsWith(clone, StringComparison.Ordinal))
                id = id.Substring(0, id.Length - clone.Length).TrimEnd();
            return Resources.Load<Mesh>("SchoolI/Contacts/" + id);
        }
    }
}
