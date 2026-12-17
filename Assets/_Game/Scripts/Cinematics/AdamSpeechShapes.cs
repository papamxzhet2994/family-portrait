using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // A small deterministic approximation from the recorded energy and the dialogue text.
    // This is not a speech recognizer: dialogue still plays from its original audio takes.
    internal static class AdamSpeechShapes
    {
        internal static readonly string[] Names =
            { "Viseme_AH", "Viseme_EE", "Viseme_OH", "Viseme_OO", "Viseme_MBP", "Viseme_FV" };

        internal readonly struct Pose
        {
            readonly int from, to;
            readonly float fromWeight, toWeight;
            internal bool IsSet { get; }

            internal Pose(int from, int to, float eased, float energy)
            {
                this.from = from; this.to = to;
                fromWeight = (1 - eased) * Percent(from, energy);
                toWeight = eased * Percent(to, energy);
                IsSet = true;
            }

            internal float Weight(int shape) => IsSet
                ? (from == shape ? fromWeight : 0f) + (to == shape ? toWeight : 0f) : 0f;

            private static float Percent(int shape, float energy) => shape switch
            {
                0 => 78f * energy, 1 => 69f * energy, 2 => 77f * energy, 3 => 70f * energy,
                4 => 92f * Mathf.Sqrt(energy), 5 => 74f * Mathf.Sqrt(energy), _ => 0f
            };
        }

        internal sealed class Take
        {
            readonly List<(int shape, float midpoint)> gestures = new();
            readonly float[] activity;
            readonly float totalActivity;
            readonly float length;
            readonly float beatCount;

            internal Take(string words, float[] envelope, float length)
            {
                this.length = length;
                float beat = 0f;
                bool inTag = false;
                foreach (char ch in words.ToLowerInvariant())
                {
                    if (ch == '[') { inTag = true; continue; }
                    if (ch == ']') { inTag = false; continue; }
                    if (inTag) continue;
                    int shape = ch switch
                    {
                        'а' or 'я' => 0, 'и' or 'ы' or 'е' or 'э' => 1,
                        'о' or 'ё' => 2, 'у' or 'ю' => 3,
                        'м' or 'б' or 'п' => 4, 'ф' or 'в' => 5,
                        _ => -1
                    };
                    if (ch is 'ь' or 'ъ' || !char.IsLetter(ch)) continue;
                    float hold = shape is >= 0 and <= 3 ? 1f : .45f;
                    gestures.Add((shape, beat + hold * .5f));
                    beat += hold;
                }
                beatCount = beat;
                activity = new float[envelope.Length];
                float sum = 0f;
                for (int i = 0; i < envelope.Length; ++i)
                {
                    float sample = Mathf.Clamp01(envelope[i] * 2.4f);
                    sum += Mathf.Sqrt(sample);
                    activity[i] = sum;
                }
                totalActivity = sum;
            }

            internal Pose Sample(float at, float energy)
            {
                if (gestures.Count == 0 || totalActivity <= .001f || at < 0f || at >= length || energy < .001f)
                    return default;
                float sample = at * 30f;
                int index = Mathf.Min((int)sample, activity.Length - 1);
                float elapsed = Mathf.Lerp(index == 0 ? 0f : activity[index - 1], activity[index], sample - index);
                float beat = elapsed * beatCount / totalActivity;
                int lo = 0, hi = gestures.Count;
                while (lo < hi)
                {
                    int mid = (lo + hi) / 2;
                    if (gestures[mid].midpoint <= beat) lo = mid + 1;
                    else hi = mid;
                }
                var before = lo == 0 ? (-1, 0f) : gestures[lo - 1];
                var after = lo == gestures.Count ? (-1, beatCount) : gestures[lo];
                float phase = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(before.Item2, after.Item2, beat));
                return new Pose(before.Item1, after.Item1, phase, Mathf.Clamp01(energy * 1.65f));
            }
        }
    }
}
