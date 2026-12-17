using UnityEngine;
using UnityEngine.Audio;

namespace FamilyPortrait.UI
{
    internal static class PaperSounds
    {
        private static AudioSource source;
        private static AudioClip turn, scratch;
        private static float last;

        internal static void Bind(Transform root, AudioMixerGroup output)
        {
            var obj = new GameObject("Album sounds");
            obj.transform.SetParent(root, false);
            source = obj.AddComponent<AudioSource>();
            source.ignoreListenerPause = true;
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            turn = Resources.Load<AudioClip>("Ink/Page");
            scratch = Resources.Load<AudioClip>("Ink/Graphite");
            last = -1;
        }

        internal static void Play(bool page)
        {
            if (!source || !source.isActiveAndEnabled || !page && Time.unscaledTime - last < .065f) return;
            last = Time.unscaledTime;
            source.PlayOneShot(page ? turn : scratch, page ? .42f : .31f);
        }
    }
}
