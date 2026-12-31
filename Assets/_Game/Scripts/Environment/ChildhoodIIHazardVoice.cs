using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    // Previously approved local CC0 recorded Foley, independently edited for each
    // mechanism. No runtime oscillator or synthetic warning beep.
    internal static class ChildhoodIIHazardVoice
    {
        private const string ResourceRoot = "ChildhoodIIHazardFoley/";
        private static readonly AudioClip[,] Cues = new AudioClip[8, 2];
        private static readonly bool[,] Missing = new bool[8, 2];

        internal static void Warm(ChildhoodIIHazardKind kind)
        {
            Clip(kind, false);
            Clip(kind, true);
        }

        internal static void Play(ChildhoodIIHazardKind kind, bool impact, Vector3 position)
        {
            Stage02Audio audio = Stage02Audio.Active;
            if (audio == null) return;
            var clip = Clip(kind, impact);
            if (!clip) return;
            // Keep the existing spatial bus and authored gains/triggers.
            float gain = impact ? kind == ChildhoodIIHazardKind.Explosive ? .69f : .60f : .60f;
            audio.PlayEnemyCue(clip, position, gain, 1f, 1f);
        }

        internal static AudioClip Clip(ChildhoodIIHazardKind kind, bool impact)
        {
            int row = (int)kind, column = impact ? 1 : 0;
            if (Cues[row, column]) return Cues[row, column];
            if (Missing[row, column]) return null;
            string key = ResourceRoot + kind + (impact ? "-Release" : "-Warning");
            var clip = Resources.Load<AudioClip>(key);
            if (clip) return Cues[row, column] = clip;
            Missing[row, column] = true;
            Debug.LogWarning("Missing CHILDHOOD II recorded hazard cue: " + key);
            return null;
        }
    }
}
