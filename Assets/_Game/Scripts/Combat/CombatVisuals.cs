using UnityEngine;

namespace FamilyPortrait.Combat
{
    // Presentation only; gameplay code should not use these values to change an attack.
    internal static class CombatVisuals
    {
        internal static float Flash(float floor = 0f) => Mathf.Lerp(floor, 1f, AccessibilitySettings.FlashIntensity);
        internal static float Density => AccessibilitySettings.EffectsIntensity;
        internal static float Contrast => AccessibilitySettings.ProjectileContrast;
        internal static bool PaletteActive => AccessibilitySettings.ColorMode != AccessibilityColorMode.Standard;
        internal static float DangerEdge => Mathf.Max(Contrast, PaletteActive ? .6f : 0f);

        internal static float FriendlyDetail(int visibleWaves) =>
            Mathf.Lerp(1f, .22f, Mathf.InverseLerp(4f, 16f, visibleWaves));

        internal static int Details(int full, int min = 0) => Mathf.RoundToInt(Mathf.Lerp(min, full, Density));
        internal static bool TryFlash(float now, ref float next)
        {
            float strength = AccessibilitySettings.FlashIntensity;
            if (strength <= 0f || now < next && strength < .999f)
                return false;
            next = now + .55f * (1f - strength);
            return true;
        }

        internal static Color Hazard(Color ink) => Remap(ink, 0);
        internal static Color Safe(Color ink) => Remap(ink, 1);
        internal static Color Informative(Color ink) => Remap(ink, 2);

        private static Color Remap(Color ink, int role)
        {
            Color hue = AccessibilitySettings.ColorMode switch
            {
                AccessibilityColorMode.Protanopia => role == 0 ? new(.95f, .66f, .22f)
                    : role == 1 ? new(.28f, .72f, 1f) : new(.90f, .85f, .72f),
                AccessibilityColorMode.Deuteranopia => role == 0 ? new(1f, .73f, .28f)
                    : role == 1 ? new(.27f, .64f, 1f) : new(.83f, .87f, .92f),
                AccessibilityColorMode.Tritanopia => role == 0 ? new(1f, .42f, .49f)
                    : role == 1 ? new(.35f, .93f, .77f) : new(.92f, .85f, .80f),
                _ => default
            };
            if (hue.a == 0f)
                return ink;
            float tone = .2126f * ink.r + .7152f * ink.g + .0722f * ink.b;
            Color recolor = Color.Lerp(hue * .20f, Color.Lerp(hue, Color.white, .34f), Mathf.Clamp01(tone));
            recolor.a = ink.a;
            return recolor;
        }
    }
}
