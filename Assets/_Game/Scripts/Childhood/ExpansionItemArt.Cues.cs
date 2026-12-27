using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static partial class ExpansionItemArt
    {
        private const int AudioRate = 22050;
        private const float Tau = Mathf.PI * 2f;
        private static readonly AudioClip[] Voices = new AudioClip[ItemCount];
        private static readonly double[] LastAudio = new double[ItemCount];
        private static double nextMinor, nextImpact, lastDsp;
        private static readonly float[] Seconds = { .46f, .32f, .29f, .27f, .43f, .38f, .24f, .28f, .38f, .32f, .45f, .48f, .52f };

        internal static AudioClip Cue(string id)
        {
            int index = Index(id);
            if (index < 0)
                return null;
            if (Voices[index] != null)
                return Voices[index];
            var frames = Synthesize(index);
            var clip = AudioClip.Create("Childhood II · " + id, frames.Length, 1, AudioRate, false);
            clip.hideFlags = HideFlags.DontSave;
            clip.SetData(frames, 0);
            return Voices[index] = clip;
        }

        private static void PlaySound(int index, Vector3 position)
        {
            Stage02Audio audio = Stage02Audio.Active;
            if (audio == null)
                return;
            double now = AudioSettings.dspTime;
            if (now < lastDsp)
            {
                // A new audio session can reset DSP time with domain reload disabled.
                System.Array.Clear(LastAudio, 0, LastAudio.Length);
                nextMinor = nextImpact = 0d;
            }
            lastDsp = now;
            bool impact = index is 0 or ExpansionItemFx.Aftershock or 10 or 11;
            if (now < (impact ? nextImpact : nextMinor) || now < LastAudio[index])
                return;
            if (!audio.TryPlayItemAccent(Cue(Ids[index]), position, impact ? .48f : .33f))
                return;
            if (impact)
                nextImpact = now + .14d;
            nextMinor = now + (impact ? .26d : .21d);
            LastAudio[index] = now + (impact ? .28d : .40d);
        }

        internal static float[] Synthesize(int index)
        {
            int n = Mathf.CeilToInt(AudioRate * Seconds[index]);
            var samples = new float[n];
            float past = 0f, floor = 0f, dc = 0f, peak = 0f;
            uint random = (uint)(91171 + index * 13841);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)AudioRate;
                random ^= random << 13;
                random ^= random >> 17;
                random ^= random << 5;
                float white = (random & 65535u) / 32767.5f - 1f;
                past += .23f * (white - past);
                floor += .05f * (white - floor);
                float chest = past - floor, hiss = white - past;
                float x = index switch
                {
                    0 => .51f * Ring(255f - 225f * t, t) * Fall(t, 6f) + .58f * floor * Fall(t, 6f) +
                        .27f * Ring(723f + 1060f * t, t) * Bump(t, .109f, 16f),
                    1 => .22f * hiss * Bump(t, .008f, 11f) + .41f * Chime(1487f, t, .003f, 24f) +
                        .32f * Chime(1997f, t, .109f, 20f) + .18f * Chime(2341f, t, .155f, 19f),
                    2 => .55f * hiss * (Bump(t, .013f, 36f) + Bump(t, .106f, 30f)) +
                        .20f * Ring(967f - 1700f * t, t) * (.58f + .42f * Ring(43f, t)) * Fall(t, 10f),
                    3 => .22f * Ring(436f + 611f * t, t) * (.42f + .58f * Ring(35f, t)) * Fall(t, 8f) +
                        .31f * floor * (Bump(t, .01f, 15f) + Bump(t, .087f, 26f)),
                    4 => .48f * Ring(114f - 119f * t, t) * Fall(t, 5f) + .29f * hiss * Bump(t, .004f, 19f) +
                        .29f * Ring(701f - 950f * t, t) * Bump(t, .142f, 20f),
                    5 => .42f * Ring(146f + 91f * t, t) * Fall(t, 8f) + .29f * Ring(367f, t) *
                        (.66f + .34f * Ring(18f, t)) * Fall(t, 7f) + .20f * chest * Bump(t, .047f, 12f),
                    6 => .46f * Ring(138f - 202f * t, t) * Fall(t, 26f) +
                        .28f * Chime(1111f, t, .015f, 42f) + .41f * chest * Fall(t, 20f),
                    7 => .45f * Chime(839f, t, .003f, 23f) + .22f * Ring(162f, t) * Fall(t, 13f) +
                        .37f * hiss * (Bump(t, .017f, 33f) + Bump(t, .131f, 41f)),
                    8 => .39f * Chime(97f, t, .003f, 16f) + .31f * Chime(83f, t, .116f, 15f) +
                        .43f * floor * Fall(t, 5f) + .51f * chest * Bump(t, .133f, 12f),
                    9 => .55f * Ring(113f - 175f * t, t) * Fall(t, 8f) + .50f * chest * Bump(t, .007f, 15f) +
                        .23f * Ring(688f - 1151f * t, t) * (.51f + .49f * Ring(57f, t)) * Fall(t, 13f),
                    10 => .31f * Chime(1109f, t, .005f, 20f) + .25f * Chime(736f, t, .084f, 22f) +
                        .20f * Chime(442f, t, .177f, 19f) + .47f * hiss * Bump(t, .018f, 12f),
                    12 => (.94f * chest + .14f * hiss) * Bump(t, .21f, 10f) +
                        .34f * Chime(383f, t, .28f, 19f) + .18f * Chime(576f, t, .31f, 17f),
                    _ => .21f * Chime(554f, t, .035f, 10f) + .19f * Chime(821f, t, .107f, 12f) +
                        .32f * chest * Bump(t, .013f, 11f) + .30f * hiss * (Bump(t, .197f, 20f) + Bump(t, .258f, 16f))
                };
                dc += (x - dc) * .006f;
                float gain = Mathf.Clamp01(t / .007f) * Mathf.Clamp01((n - i - 1) / (AudioRate * .046f));
                samples[i] = (x - dc) * gain;
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            float power = (index is 0 or 4 or 10 or 11 ? .72f : .58f) / Mathf.Max(.0001f, peak);
            for (int i = 0; i < n; i++)
                samples[i] *= power;
            return samples;
        }

        private static float Ring(float f, float t) => Mathf.Sin(f * t * Tau);
        private static float Fall(float t, float df) => Mathf.Exp(-t * df);
        private static float Chime(float f, float t, float start, float df) =>
            t < start ? 0f : Ring(f, t - start) * Fall(t - start, df);
        private static float Bump(float t, float start, float df) =>
            t < start ? 0f : Mathf.Clamp01((t - start) * 270f) * Fall(t - start, df);
    }
}
