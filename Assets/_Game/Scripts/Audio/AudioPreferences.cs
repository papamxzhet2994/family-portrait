using UnityEngine;
using UnityEngine.Audio;

namespace FamilyPortrait.Audio
{
    [DisallowMultipleComponent]
    public sealed class AudioPreferences : MonoBehaviour
    {
        [SerializeField] private AudioMixer mixer;

        private const string MasterKey = "FamilyPortrait.MasterVolume";
        private const string MusicKey = "FamilyPortrait.MusicVolume";
        private const string EffectsKey = "FamilyPortrait.SfxVolume";
        private const string FullScreenKey = "FamilyPortrait.FullScreen";
        private const string ReducedFlashesKey = "FamilyPortrait.ReducedFlashes";
        private const string MasterParameter = "MasterVolume";
        private const string MusicParameter = "MusicVolume";
        private const string EffectsParameter = "SfxVolume";
        private const string UiParameter = "UiVolume";

        public float Master => ReadVolume(MasterKey, 0.85f);
        public float Music => ReadVolume(MusicKey, 0.75f);
        public float Effects => ReadVolume(EffectsKey, 0.85f);
        public bool FullScreen => PlayerPrefs.GetInt(FullScreenKey, Screen.fullScreen ? 1 : 0) != 0;
        public static bool ReducedFlashes => PlayerPrefs.GetInt(ReducedFlashesKey, 0) != 0;

        private void Start()
        {
            ApplyVolume(MasterParameter, Master);
            ApplyVolume(MusicParameter, Music);
            ApplyVolume(EffectsParameter, Effects);
            ApplyVolume(UiParameter, Effects);
            if (PlayerPrefs.HasKey(FullScreenKey))
                ApplyFullScreen(FullScreen);
        }

        public void SetMaster(float volume) => SetVolume(MasterKey, MasterParameter, volume);
        public void SetMusic(float volume) => SetVolume(MusicKey, MusicParameter, volume);
        public void SetEffects(float volume)
        {
            SetVolume(EffectsKey, EffectsParameter, volume);
            ApplyVolume(UiParameter, Mathf.Clamp01(volume));
        }

        public void SetFullScreen(bool enabled)
        {
            PlayerPrefs.SetInt(FullScreenKey, enabled ? 1 : 0);
            ApplyFullScreen(enabled);
        }

        public void SetReducedFlashes(bool enabled) => PlayerPrefs.SetInt(ReducedFlashesKey, enabled ? 1 : 0);

        public void Save()
        {
            PlayerPrefs.Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        private static float ReadVolume(string key, float defaultValue)
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(key, defaultValue));
        }

        private void SetVolume(string key, string parameter, float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(key, clamped);
            ApplyVolume(parameter, clamped);
        }

        private void ApplyVolume(string parameter, float value)
        {
            float decibels = value <= 0.001f ? -80f : 20f * Mathf.Log10(value);
            if (!mixer.SetFloat(parameter, decibels))
                Debug.LogError($"AudioMixer parameter is unavailable: {parameter}", this);
        }

        private static void ApplyFullScreen(bool enabled)
        {
            if (Application.isEditor)
                return;

            Screen.fullScreenMode = enabled ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
    }
}
