using UnityEngine;

namespace FamilyPortrait.Floors
{
    internal static class PsycheSound
    {
        // Original decaying tines and cloth, or a slipping capstan and two latch impacts.
        internal static AudioClip Arrival(bool warm)
        {
            const int rate = 24000;
            const float tau = 2f * Mathf.PI;
            var samples = new float[rate * 2];
            var random = new System.Random(warm ? 811 : 253);
            float felt = 0, hiss = 0, angle = 0;
            for (int i = 0; i < samples.Length; ++i)
            {
                float t = i / (float)rate;
                float noise = (float)random.NextDouble() * 2 - 1;
                felt += (noise - felt) * .052f;
                hiss += (noise - hiss) * .51f;
                float sample;
                if (warm)
                {
                    sample = .3f * Tine(t - .09f, 392) + .21f * Tine(t - .38f, 587.33f) +
                        .24f * Tine(t - .71f, 493.88f) + .16f * Tine(t - .75f, 246.94f);
                    sample += (felt * .42f + .023f * hiss) * Mathf.Exp(-14f * (t - .31f) * (t - .31f));
                }
                else
                {
                    float drag = Mathf.Exp(-1.6f * t);
                    angle += tau / rate * (49f + 134f * drag + 14f * drag * Mathf.Sin(t * 37f));
                    float slip = .48f + .23f * Mathf.Sin(3.12f * angle) + .19f * Mathf.Sin(t * 43);
                    sample = drag * (.28f * Mathf.Sin(angle) + slip * (.105f * Mathf.Sin(2.07f * angle)
                        + .31f * (hiss - felt))) + Knock(t - .07f, noise) + .75f * Knock(t - .59f, noise);
                }
                samples[i] = Mathf.Clamp(sample, -.88f, .88f) * Mathf.Clamp01(120 * t) * Mathf.Clamp01((2f - t) * 4);
            }
            var clip = AudioClip.Create(warm ? "Under the covers" : "Pinched tape", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;

            static float Tine(float age, float hz)
            {
                if (age <= 0) return 0;
                float phase = age * hz * tau;
                return Mathf.Clamp01(age * 156) * Mathf.Exp(-3.1f * age) *
                    (Mathf.Sin(phase) + .21f * Mathf.Sin(phase * 2.003f) + .16f * Mathf.Exp(-16 * age) * Mathf.Sin(phase * 4.77f));
            }

            static float Knock(float age, float noise) => age <= 0 ? 0 :
                .38f * Mathf.Exp(-29f * age) * (Mathf.Sin(693f * age) + .55f * noise);
        }
    }
}
