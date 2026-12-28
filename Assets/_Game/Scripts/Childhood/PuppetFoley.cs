using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // One bank for attack events only. Intro, hurt, phase break and defeat keep
    // their existing audio paths.
    internal static class PuppetFoley
    {
        internal enum Cue
        {
            Wind, Rake, Tension, Slash, Blades, Shear, Unfold, Swing,
            Brace, Rush, Catch, Chain, Weight, Lift, Crash, Pull
        }

        private static readonly Cue[] Windups = {
            Cue.Wind, Cue.Tension, Cue.Blades, Cue.Unfold, Cue.Brace, Cue.Chain, Cue.Lift
        };
        private static readonly AudioClip[] Clips = new AudioClip[(int)Cue.Pull+1];

        internal static void Prepare()
        {
            for (int i=0; i<Clips.Length; i++)
                if (!Clips[i]) Clips[i] = Resources.Load<AudioClip>("PuppetFoley/"+(Cue)i);
        }

        internal static void Begin(int move, Vector3 at) => Play(Windups[move],at,.69f);

        internal static void Play(Cue cue, Vector3 at, float volume=.84f)
        {
            AudioClip clip = Clips[(int)cue];
            if (clip) Stage02Audio.Active?.PlayEnemyCue(clip,at+Vector3.up*.39f,volume,.952f,1.044f);
            else Stage04BossAudio.Play(0,2,(int)cue%7,at);
        }
    }
}
