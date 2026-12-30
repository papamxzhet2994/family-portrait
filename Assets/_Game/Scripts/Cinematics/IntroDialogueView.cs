using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent]
    public sealed class IntroDialogueView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private Text caption;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioLowPassFilter voiceFilter;
        private IntroDialogueClip current;
        private AudioSource alternate;
        private AudioLowPassFilter alternateFilter;

        // Leave the previous take playing on its own channel when someone cuts in.
        // Each channel retains its own mixer, volume and door filter.
        internal void Overlap()
        {
            if(!voice || !voice.isPlaying)return;
            if(!alternate)
            {
                var second=new GameObject("Album • answering voice");
                second.transform.SetParent(transform,false);
                alternate=second.AddComponent<AudioSource>();
                alternate.playOnAwake=false;
                alternate.outputAudioMixerGroup=voice.outputAudioMixerGroup;
                alternate.spatialBlend=voice.spatialBlend;
                alternateFilter=second.AddComponent<AudioLowPassFilter>();
                alternateFilter.enabled=false;
            }
            (voice,alternate)=(alternate,voice);
            (voiceFilter,alternateFilter)=(alternateFilter,voiceFilter);
        }

        private bool speaking;
        private float originalVolume;
        private SubtitlePresentation presentation;

        internal AudioSource Source => voice;
        // The film may be destroyed after one of the two voice objects or
        // the subtitle canvas has already been unloaded.
        internal void StopVoices()
        {
            if (voice) voice.Stop();
            if (alternate) alternate.Stop();
            speaking = false;
        }

        private void Awake()
        {
            originalVolume = voice.volume;
        }

        public void GatherPreview(IPropertyCollector properties)
        {
            properties.AddFromName(panel, "m_Alpha");
            properties.AddFromName(caption, "m_Text");
        }

        public void Show(IntroDialogueClip line, float elapsed, bool playback)
        {
            if(!playback && alternate)alternate.Stop();
            bool playVoice = Application.isPlaying && playback && line != null && line.voice != null &&
                elapsed < line.voice.length;
            if (line != current || playVoice != speaking)
            {
                if (Application.isPlaying)
                {
                    voice.Stop();
                    if (playVoice)
                    {
                        if (voiceFilter != null)
                        {
                            voiceFilter.enabled = line.lowPassHz > 0f;
                            if (voiceFilter.enabled)
                                voiceFilter.cutoffFrequency = line.lowPassHz;
                        }
                        voice.volume = originalVolume * line.voiceGain;
                        voice.clip = line.voice;
                        voice.time = elapsed;
                        voice.Play();
                    }
                }

                current = line;
                speaking = playVoice;
            }

            if (Application.isPlaying)
                (presentation ??= new SubtitlePresentation(panel, caption)).Refresh();
            bool visible = line != null && !string.IsNullOrEmpty(line.russian) &&
                (!Application.isPlaying || AccessibilitySettings.SubtitlesEnabled);
            panel.alpha = visible ? 1f : 0f;
            caption.text = visible ? $"{line.speaker}  ·  {line.russian}" : "";
        }
    }
}
