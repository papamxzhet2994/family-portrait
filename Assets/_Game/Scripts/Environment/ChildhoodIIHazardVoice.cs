using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    // Short, deterministic mono Foley, mixed through the existing spatial SFX bus.
    internal static class ChildhoodIIHazardVoice
    {
        private const int Rate = 22050;
        private const float Tau = 2f * Mathf.PI;
        private static readonly AudioClip[,] Cues = new AudioClip[8, 2];

        internal static void Warm(ChildhoodIIHazardKind kind)
        {
            Clip(kind, false);
            Clip(kind, true);
        }

        internal static void Play(ChildhoodIIHazardKind kind, bool impact, Vector3 position)
        {
            Stage02Audio audio = Stage02Audio.Active;
            if (audio == null)
                return;
            float gain = impact ? kind == ChildhoodIIHazardKind.Explosive ? .69f : .60f : .60f;
            audio.PlayEnemyCue(Clip(kind, impact), position, gain, 1f, 1f);
        }

        private static AudioClip Clip(ChildhoodIIHazardKind kind, bool impact)
        {
            int row = (int)kind, column = impact ? 1 : 0;
            if (Cues[row, column] != null)
                return Cues[row, column];

            float seconds = impact ? kind switch
            {
                ChildhoodIIHazardKind.Furniture => .49f, ChildhoodIIHazardKind.Mirror => .46f,
                ChildhoodIIHazardKind.MovingObstacle => .51f, ChildhoodIIHazardKind.Explosive => .53f, _ => .36f
            } : .42f;
            float[] samples = Render(kind, impact, seconds);
            AudioClip clip = AudioClip.Create($"Childhood II {kind} {(impact ? "release" : "warning")}",
                samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            Cues[row, column] = clip;
            return clip;
        }

        internal static float[] Render(ChildhoodIIHazardKind kind, bool impact, float seconds)
        {
            float[] frames = new float[Mathf.CeilToInt(seconds * Rate)];
            float filtered = 0f, floor = 0f, dc = 0f, peak = 0f;
            uint random = 0x7d93bc49u + (uint)kind * 6799u + (impact ? 17239u : 0u);
            for (int i = 0; i < frames.Length; i++)
            {
                float t = i / (float)Rate;
                random ^= random << 13;
                random ^= random >> 17;
                random ^= random << 5;
                float white = (random & 65535u) / 32767.5f - 1f;
                filtered += .21f * (white - filtered);
                floor += .043f * (white - floor);
                float grit = filtered - floor;
                float click = white - filtered;
                float end = Mathf.Clamp01((frames.Length - 1 - i) / (Rate * .046f));
                float start = Mathf.Clamp01(t / (impact ? .0025f : .012f));
                float sample = impact ? Release(kind, t, grit, floor, click) : Warning(kind, t, grit, floor, click);
                dc += .006f * (sample - dc);
                frames[i] = (sample - dc) * start * end;
                peak = Mathf.Max(peak, Mathf.Abs(frames[i]));
            }
            float normalize = (impact ? .72f : .60f) / Mathf.Max(.0001f, peak);
            for (int i = 0; i < frames.Length; i++)
                frames[i] *= normalize;
            return frames;
        }

        private static float Warning(ChildhoodIIHazardKind kind, float t, float grit, float floor, float click)
        {
            switch (kind)
            {
                case ChildhoodIIHazardKind.Wire:
                    return .46f * (Burst(t, .008f, 22f) + Burst(t, .14f, 25f) + Burst(t, .267f, 17f)) *
                        (grit + .7f * click + .21f * Ring(1070f, t)) +
                        .08f * Ring(119f, t) * (1f + .3f * Ring(14f, t));
                case ChildhoodIIHazardKind.Television:
                    return .14f * Ring(114f, t) + .24f * Ring(335f + 1060f * t, t) *
                        (.60f + .40f * Ring(19f, t)) * (1f - .8f * Decay(t, 12f)) + .23f * grit;
                case ChildhoodIIHazardKind.Furniture:
                    return .38f * grit * (.62f + .38f * Ring(19f, t)) +
                        .20f * Ring(162f - 223f * t, t) * (.5f + .5f * Ring(9f, t)) +
                        .24f * Knock(t, .29f, 211f);
                case ChildhoodIIHazardKind.Mirror:
                    return .34f * Chime(t, .01f, 1341f, 19f) + .25f * Chime(t, .128f, 1733f, 23f) +
                        .22f * Chime(t, .251f, 2179f, 17f) + .28f * grit * Burst(t, .229f, 29f);
                case ChildhoodIIHazardKind.Floor:
                    return .25f * (Knock(t, .002f, 108f) + Knock(t, .102f, 97f) + Knock(t, .22f, 81f)) +
                        .54f * floor * (Burst(t, .01f, 11f) + Burst(t, .27f, 14f));
                case ChildhoodIIHazardKind.Toy:
                    return .25f * (Tick(t, .007f) + Tick(t, .095f) + Tick(t, .171f) + Tick(t, .227f) +
                        Tick(t, .271f) + Tick(t, .307f)) +
                        .35f * grit * (Burst(t, .01f, 5f) + Burst(t, .245f, 13f));
                case ChildhoodIIHazardKind.MovingObstacle:
                    return .72f * grit * (.56f + .44f * Ring(19f, t)) * Burst(t, .02f, 4f) +
                        .12f * Ring(73f, t) + .23f * Knock(t, .29f, 159f);
                default:
                    return .17f * Chime(t, .015f, 607f, 24f) + .22f * Chime(t, .129f, 773f, 25f) +
                        .27f * Chime(t, .232f, 983f, 24f) + .44f * click * Burst(t, .28f, 6f);
            }
        }

        private static float Release(ChildhoodIIHazardKind kind, float t, float grit, float floor, float click)
        {
            float low = Ring(71f - 56f * t, t);
            switch (kind)
            {
                case ChildhoodIIHazardKind.Wire:
                    return .66f * click * (Decay(t, 17f) + .58f * Burst(t, .09f, 25f)) +
                        .27f * Ring(215f + 223f * t, t) * Decay(t, 15f) + .42f * grit * Decay(t, 8f);
                case ChildhoodIIHazardKind.Television:
                    return .27f * low * Decay(t, 13f) + .30f * Ring(973f - 1120f * t, t) * Decay(t, 11f) +
                        .46f * grit * (Decay(t, 9f) + Burst(t, .13f, 21f));
                case ChildhoodIIHazardKind.Furniture:
                    return .51f * low * Decay(t, 12f) + .61f * floor * Decay(t, 5f) +
                        .24f * grit * Decay(t, 7f) + .29f * Knock(t, .128f, 118f) + .12f * Knock(t, .253f, 174f);
                case ChildhoodIIHazardKind.Mirror:
                    return .52f * click * Decay(t, 7f) + .31f * Chime(t, .002f, 2345f, 19f) +
                        .18f * Chime(t, .047f, 3329f, 16f) + .17f * Chime(t, .118f, 1727f, 15f) +
                        .16f * Chime(t, .247f, 2363f, 17f);
                case ChildhoodIIHazardKind.Floor:
                    return .36f * low * Decay(t, 8f) + .68f * floor * Decay(t, 7f) +
                        .38f * grit * (Decay(t, 14f) + Burst(t, .117f, 24f) + Burst(t, .20f, 18f));
                case ChildhoodIIHazardKind.Toy:
                    return .24f * click * Decay(t, 23f) + .28f * Ring(552f - 644f * t, t) *
                        (.70f + .30f * Ring(49f, t)) * Decay(t, 11f) +
                        .22f * Ring(882f - 1151f * t, t) * Decay(t, 12f) + .26f * Knock(t, .16f, 247f);
                case ChildhoodIIHazardKind.MovingObstacle:
                    return .64f * grit * (.8f - .2f * Ring(14f, t)) * Decay(t, 5f) +
                        .16f * low * Decay(t, 7f) + .37f * Knock(t, .285f, 141f) + .28f * Knock(t, .382f, 121f);
                default:
                    return .77f * low * Decay(t, 9f) + .82f * floor * Decay(t, 7f) +
                        .46f * click * Decay(t, 24f) + .34f * grit * (Decay(t, 7f) + Burst(t, .083f, 13f));
            }
        }

        private static float Tick(float t, float start) =>
            Chime(t, start, 1187f, 72f) + .53f * Chime(t, start, 1873f, 104f);
        private static float Knock(float t, float start, float pitch) =>
            Chime(t, start, pitch, 26f) + .38f * Chime(t, start, pitch * 1.57f, 45f);
        private static float Chime(float t, float start, float pitch, float damping) =>
            t < start ? 0f : Ring(pitch, t - start) * Decay(t - start, damping);
        private static float Ring(float frequency, float time) => Mathf.Sin(Tau * frequency * time);
        private static float Decay(float t, float rate) => Mathf.Exp(-rate * t);
        private static float Burst(float t, float at, float damping) =>
            t < at ? 0f : Mathf.Clamp01((t - at) * 300f) * Decay(t - at, damping);
    }
}
