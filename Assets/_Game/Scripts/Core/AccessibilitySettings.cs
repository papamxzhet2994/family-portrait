using FamilyPortrait.Controls;
using UnityEngine;

namespace FamilyPortrait
{
    public enum AccessibilityColorMode { Standard, Protanopia, Deuteranopia, Tritanopia }

    // Local presentation/input preferences, deliberately independent of the run and player profile.
    public static class AccessibilitySettings
    {
        private const string Prefix = "FamilyPortrait.Accessibility.";
        private const string ShakeKey = Prefix + "CameraShake", FlashKey = Prefix + "FlashIntensity",
            EffectsKey = Prefix + "EffectsIntensity", ContrastKey = Prefix + "ProjectileContrast",
            HudKey = Prefix + "HudScale", SubtitleScaleKey = Prefix + "SubtitleScale",
            SubtitleKey = Prefix + "SubtitlesEnabled", AttackKey = Prefix + "ToggleAttack", ColorKey = Prefix + "ColorMode";
        private const string LegacyFlashKey = "FamilyPortrait.ReducedFlashes";

        private static bool loaded;
        private static float shake, flash, effects, contrast, hud, subtitleScale;
        private static bool subtitles, toggleAttack, showStats, showItems;
        private static AccessibilityColorMode colorMode;

        public static float CameraShake { get { Load(); return shake; } set => Set(ref shake, ShakeKey, value, 0f, 1f, 1f); }
        public static float FlashIntensity { get { Load(); return flash; } set => Set(ref flash, FlashKey, value, 0f, 1f, 1f); }
        public static float EffectsIntensity { get { Load(); return effects; } set => Set(ref effects, EffectsKey, value, 0f, 1f, 1f); }
        public static float ProjectileContrast { get { Load(); return contrast; } set => Set(ref contrast, ContrastKey, value, 0f, 1f, 0f); }
        public static float HudScale { get { Load(); return hud; } set => Set(ref hud, HudKey, value, .8f, 1.3f, 1f); }
        public static float SubtitleScale { get { Load(); return subtitleScale; } set => Set(ref subtitleScale, SubtitleScaleKey, value, .8f, 1.5f, 1f); }
        public static bool ShowStats { get { Load(); return showStats; } set => Set(ref showStats, Prefix + "Stats", value); }
        public static bool ShowItems { get { Load(); return showItems; } set => Set(ref showItems, Prefix + "Items", value); }
        public static bool SubtitlesEnabled { get { Load(); return subtitles; } set => Set(ref subtitles, SubtitleKey, value); }
        public static bool ToggleAttack { get { Load(); return toggleAttack; } set => Set(ref toggleAttack, AttackKey, value); }

        // There is only one rumble setting, including for previously saved control profiles.
        public static float VibrationIntensity { get => GameControls.Vibration; set => GameControls.SetVibration(value); }

        public static AccessibilityColorMode ColorMode
        {
            get { Load(); return colorMode; }
            set
            {
                Load();
                value = ValidColor((int)value);
                if (colorMode == value) return;
                colorMode = value;
                PlayerPrefs.SetInt(ColorKey, (int)colorMode);
                PlayerPrefs.Save();
            }
        }

        public static void ResetDefaults()
        {
            // Clear legacy fallback as well, so defaults remain defaults after reloading.
            foreach (string key in new[] { ShakeKey, FlashKey, EffectsKey, ContrastKey, HudKey, SubtitleScaleKey,
                         SubtitleKey, AttackKey, ColorKey, Prefix + "Stats", Prefix + "Items", LegacyFlashKey })
                PlayerPrefs.DeleteKey(key);
            Invalidate();
            VibrationIntensity = .65f;
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Invalidate() => loaded = false;

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            bool reduced = PlayerPrefs.GetInt(LegacyFlashKey, 0) != 0;
            shake = Read(ShakeKey, 0f, 1f, reduced ? .22f : 1f);
            flash = Read(FlashKey, 0f, 1f, reduced ? .2f : 1f);
            effects = Read(EffectsKey, 0f, 1f, reduced ? .55f : 1f);
            contrast = Read(ContrastKey, 0f, 1f, 0f);
            hud = Read(HudKey, .8f, 1.3f, 1f);
            subtitleScale = Read(SubtitleScaleKey, .8f, 1.5f, 1f);
            showStats = PlayerPrefs.GetInt(Prefix + "Stats", 1) != 0;
            showItems = PlayerPrefs.GetInt(Prefix + "Items", 1) != 0;
            subtitles = PlayerPrefs.GetInt(SubtitleKey, 1) != 0;
            toggleAttack = PlayerPrefs.GetInt(AttackKey, 0) != 0;
            colorMode = ValidColor(PlayerPrefs.GetInt(ColorKey, 0));
        }

        private static AccessibilityColorMode ValidColor(int value) => (uint)value <= (uint)AccessibilityColorMode.Tritanopia
            ? (AccessibilityColorMode)value : AccessibilityColorMode.Standard;

        private static float Clamp(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);

        private static float Read(string key, float min, float max, float fallback) =>
            Clamp(PlayerPrefs.GetFloat(key, fallback), min, max, fallback);

        private static void Set(ref float field, string key, float value, float min, float max, float fallback)
        {
            Load();
            value = Clamp(value, min, max, fallback);
            if (field == value && PlayerPrefs.HasKey(key)) return;
            field = value;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }

        private static void Set(ref bool field, string key, bool value)
        {
            Load();
            if (field == value) return;
            field = value;
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
