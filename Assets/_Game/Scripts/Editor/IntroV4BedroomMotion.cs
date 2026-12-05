using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4BedroomMotion
    {
        internal const double DoorClosed = 57.96;
        internal const double DoorTurn = 59.13;
        internal const double HeadphonesOn = 63.43;
        internal const double Phone = 63.80;
        internal static double Entrance => IntroV4VoiceTiming.Remap(43);

        private const string RootTrack = "У двери и кровати";
        private const string OriginalMotion = "Адам · дверь, кровать и подъём";
        private const string RevisedMotion = "Адам · порог, кровать и подъём";
        private const double KeyTolerance = .00008;

        // The source columns use the 80-second staging marks. Read the actual times from the voiced edit.
        // Matching the door, grip and feet to one clock keeps the original planted contacts and handoffs.
        private static readonly (double source, double target)[] Beats =
            Array.ConvertAll(new (double before, double after)[]
            {
                (43, Entrance), (43.46, 57.15), (44, DoorClosed), (44.36, DoorTurn), (44.60, 59.57),
                (45.72, 61.05), (46.57, 61.92), (46.91, 62.02), (47.32, 62.30),
                (48.25, HeadphonesOn), (48.82, Phone), (53.10, IntroV4VoiceTiming.Remap(53.10))
            }, beat => (IntroV4VoiceTiming.Remap(beat.before), beat.after));

        internal static void Apply(TimelineAsset asset, PlayableDirector director)
        {
            if (director.playableAsset != asset || Math.Abs(asset.fixedDuration - IntroV4VoiceTiming.Duration) > .001)
                throw new InvalidOperationException("The bedroom motion pass needs the voiced V4 timeline.");

            var tracks = asset.GetOutputTracks().ToDictionary(track => track.name, StringComparer.Ordinal);
            var root = tracks[RootTrack].GetClips().Single();
            if (root.displayName == RevisedMotion)
                return;
            if (root.displayName != OriginalMotion)
                throw new InvalidOperationException("The bedroom motion track has already been replaced.");

            string[] animationNames =
            {
                RootTrack, "Дверь · жест наушников · у кровати",
                "Дверь спальни", "Высота дверной ручки", "Вибрация телефона"
            };
            foreach (string name in animationNames)
            {
                TrackAsset track = tracks[name];
                TimelineClip clip = track.GetClips().Single();
                if (clip.asset is not AnimationPlayableAsset animation ||
                    Math.Abs(clip.start) > .001 || Math.Abs(clip.clipIn) > .001 ||
                    Math.Abs(clip.timeScale - 1) > .001)
                    throw new InvalidOperationException($"Unexpected clip offset on {name}.");
                RetimeAnimation(animation.clip);
            }

            string[] activationNames =
            {
                "Адам · поднимает наушники", "Надевает наушники", "Телефон Адама",
                "Пустая строка", "Адам начинает печатать", "Черновик"
            };
            foreach (string name in activationNames)
            {
                TrackAsset track = tracks[name];
                foreach (TimelineClip clip in track.GetClips())
                {
                    double start = Remap(clip.start);
                    double end = Remap(clip.end);
                    clip.start = start;
                    clip.duration = end - start;
                }
                EditorUtility.SetDirty(track);
            }

            TrackAsset foley = tracks["Коридор и дверь"];
            TimelineClip latch = foley.GetClips().Single(clip => clip.displayName == "Дверь закрылась");
            latch.start = DoorClosed - latch.duration;
            foley.GetClips().Single(clip => clip.displayName == "Вибрация телефона").start = Phone;
            EditorUtility.SetDirty(foley);

            TrackAsset headphones = tracks["Радио и наушники"];
            TimelineClip music = headphones.GetClips().Single(clip => clip.displayName == "Музыка Адама");
            double musicEnd = music.end;
            music.start = HeadphonesOn;
            music.duration = musicEnd - music.start;
            EditorUtility.SetDirty(headphones);

            root.displayName = RevisedMotion;
            EditorUtility.SetDirty(tracks[RootTrack]);
            EditorUtility.SetDirty(asset);
        }

        private static void RetimeAnimation(AnimationClip clip)
        {
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
            var curves = new AnimationCurve[bindings.Length];
            for (int i = 0; i < bindings.Length; i++)
                curves[i] = RetimeCurve(AnimationUtility.GetEditorCurve(clip, bindings[i]));
            AnimationUtility.SetEditorCurves(clip, bindings, curves);

            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                for (int i = 0; i < frames.Length; i++)
                    frames[i].time = (float)Remap(frames[i].time);
                AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
            }

            EditorUtility.SetDirty(clip);
        }

        private static AnimationCurve RetimeCurve(AnimationCurve curve)
        {
            Keyframe[] original = curve.keys;
            var keys = new List<Keyframe>(original.Length + Beats.Length);
            int next = 0;
            for (int i = 0; i < original.Length; i++)
            {
                Keyframe key = original[i];
                while (next < Beats.Length && Beats[next].source < key.time - KeyTolerance)
                {
                    float seam = (float)Beats[next++].source;
                    if (i == 0 || seam <= original[i - 1].time + KeyTolerance)
                        continue;

                    bool step = float.IsInfinity(original[i - 1].outTangent) || float.IsInfinity(key.inTangent);
                    const float probe = .0005f;
                    float slope = step ? float.PositiveInfinity :
                        (curve.Evaluate(seam + probe) - curve.Evaluate(seam - probe)) / (2 * probe);
                    keys.Add(RetimeKey(new Keyframe(seam, curve.Evaluate(seam), slope, slope)));
                }
                keys.Add(RetimeKey(key));
            }
            return new AnimationCurve(keys.ToArray())
            {
                preWrapMode = curve.preWrapMode,
                postWrapMode = curve.postWrapMode
            };
        }

        private static Keyframe RetimeKey(Keyframe key)
        {
            double source = key.time;
            key.time = (float)Remap(source);
            key.inTangent /= (float)Stretch(Segment(source - KeyTolerance));
            key.outTangent /= (float)Stretch(Segment(source + KeyTolerance));
            return key;
        }

        private static double Remap(double time)
        {
            int segment = Segment(time);
            if (segment < 0)
                return time;
            var (source, target) = Beats[segment];
            return target + (time - source) * Stretch(segment);
        }

        private static int Segment(double time)
        {
            for (int i = 1; i < Beats.Length; i++)
                if (time < Beats[i].source)
                    return time >= Beats[i - 1].source ? i - 1 : -1;
            return -1;
        }

        private static double Stretch(int segment) => segment < 0 ? 1 :
            (Beats[segment + 1].target - Beats[segment].target) /
            (Beats[segment + 1].source - Beats[segment].source);
    }
}
