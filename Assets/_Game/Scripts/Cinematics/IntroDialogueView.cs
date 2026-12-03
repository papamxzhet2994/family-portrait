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
        private bool speaking;
        private float originalVolume;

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

            bool visible = line != null && !string.IsNullOrEmpty(line.russian);
            panel.alpha = visible ? 1f : 0f;
            caption.text = visible ? $"{line.speaker}  ·  {line.russian}" : "";
        }
    }
}
