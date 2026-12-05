using System;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    /// <summary>Keeps the animation target in place and changes only its headphone geometry.</summary>
    internal static class AdamHeadsetView
    {
        public static void Replace(Transform anchor, GameObject headsetModel)
        {
            if (headsetModel == null || anchor.Find("Adam · fitted headphones") != null)
                return;
            foreach (Renderer item in anchor.GetComponentsInChildren<Renderer>(true))
            {
                string part = item.name;
                if (part == "Foam cushion" || part == "Red ear cup" || part == "Bent headband" ||
                    part.StartsWith("Headphone wire", StringComparison.Ordinal))
                    item.forceRenderingOff = true;
            }
            var fitted = UnityEngine.Object.Instantiate(headsetModel, anchor, false);
            fitted.name = "Adam · fitted headphones";
            // The old pivot was derived from the face socket. Fit against the ear axis of the
            // common scan. Held copies retain this same offset at each Timeline handoff.
            fitted.transform.localPosition += new Vector3(0f, .010f, -.038f);
        }
    }
}
