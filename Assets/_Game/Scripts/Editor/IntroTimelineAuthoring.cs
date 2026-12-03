using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.IntroSequenceBuilder;

namespace FamilyPortrait.Editor
{
    internal sealed class IntroTimelineAuthoring
    {
        private readonly TimelineAsset asset;
        private readonly PlayableDirector director;
        public bool Updating { get; }
        private GroupTrack group;

        public IntroTimelineAuthoring(TimelineAsset asset, PlayableDirector director, bool updating = false)
        {
            this.asset = asset;
            this.director = director;
            Updating = updating;
        }

        public void Section(string name) =>
            group = (Updating ? asset.GetRootTracks().OfType<GroupTrack>().SingleOrDefault(track => track.name == name) : null)
                ?? asset.CreateTrack<GroupTrack>(null, name);

        public T Track<T>(string name, UnityEngine.Object binding) where T : TrackAsset, new()
        {
            T track = (Updating ? group.GetChildTracks().OfType<T>().SingleOrDefault(candidate => candidate.name == name) : null)
                ?? asset.CreateTrack<T>(group, name);
            director.SetGenericBinding(track, binding);
            return track;
        }

        public ExposedReference<Transform> Reference(Transform anchor)
        {
            var name = new PropertyName(anchor.parent.name + "/" + anchor.name);
            director.SetReferenceValue(name, anchor);
            return new ExposedReference<Transform> { exposedName = name };
        }

        public void Show(GameObject target, string name, params (double from, double until)[] intervals)
        {
            var track = Track<ActivationTrack>(name, target);
            if (Updating && track.GetClips().Any())
                return;
            track.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
            foreach (var (from, until) in intervals)
                Place(track.CreateDefaultClip(), name, from, until);
            target.SetActive(Array.Exists(intervals, interval => interval.from <= 0));
        }

        public void Drive(Transform target, string name, Action<Curves> build, Animator animator = null)
        {
            var curves = new Curves();
            build(curves);
            animator ??= target.GetComponent<Animator>();
            if (animator == null)
                animator = target.gameObject.AddComponent<Animator>();

            var track = Track<AnimationTrack>(name, animator);
            track.trackOffset = TrackOffset.ApplySceneOffsets;
            TimelineClip timelineClip = Updating ? track.GetClips().SingleOrDefault() : null;
            var playback = timelineClip?.asset as AnimationPlayableAsset;
            var clip = playback?.clip;
            if (clip == null || AssetDatabase.GetAssetPath(clip) != AssetDatabase.GetAssetPath(asset))
            {
                clip = new AnimationClip { name = name, frameRate = 30f };
                AssetDatabase.AddObjectToAsset(clip, asset);
            }
            else
                clip.ClearCurves();

            AnimationUtility.SetEditorCurves(clip, curves.Bindings.Keys.ToArray(), curves.Bindings.Values.ToArray());
            EditorUtility.SetDirty(clip);
            timelineClip ??= track.CreateClip(clip);
            playback = (AnimationPlayableAsset)timelineClip.asset;
            playback.clip = clip;
            playback.removeStartOffset = false;
            playback.applyFootIK = false;
            playback.loop = AnimationPlayableAsset.LoopMode.Off;
            EditorUtility.SetDirty(playback);
            Place(timelineClip, name, 0, Runtime);
            EditorUtility.SetDirty(track);
        }

        public void DriveChild(Transform target, string name, Action<Curves, string> build)
        {
            string bindingName = target.name + " · animation";
            Transform binding = target.parent;
            if (binding.name != bindingName)
            {
                binding = Group(binding, bindingName);
                target.SetParent(binding, true);
            }
            Drive(binding, name, curves => build(curves, target.name));
        }

        public static void Place(TimelineClip clip, string title, double from, double until)
        {
            clip.displayName = title;
            clip.start = from;
            clip.duration = until - from;
        }

        public sealed class Curves
        {
            internal readonly Dictionary<EditorCurveBinding, AnimationCurve> Bindings = new();

            public void Float(string path, Type type, string property, params (double time, float value)[] samples)
                => Bindings.Add(EditorCurveBinding.FloatCurve(path, type, property), Spline(samples));

            internal static AnimationCurve Spline((double time, float value)[] samples, bool linear = false)
            {
                var keys = new Keyframe[samples.Length];
                for (int i = 0; i < keys.Length; i++)
                    keys[i] = new Keyframe((float)samples[i].time, samples[i].value);
                var curve = new AnimationCurve(keys);
                for (int i = 0; i < keys.Length; i++)
                {
                    var tangent = linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.ClampedAuto;
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, tangent);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, tangent);
                }
                return curve;
            }

            public void Positions(string path, params (double time, Vector3 position)[] samples)
            {
                bool baked = samples.Length > 32;
                if (baked)
                    samples = Simplify(samples, .0008f, (key, from, to, t) =>
                        Vector3.Distance(key, Vector3.LerpUnclamped(from, to, t)));

                void Component(string name, Func<Vector3, float> value)
                {
                    var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition." + name);
                    Bindings.Add(binding, Spline(Array.ConvertAll(samples, key => (key.time, value(key.position))), baked));
                }
                Component("x", key => key.x);
                Component("y", key => key.y);
                Component("z", key => key.z);
            }

            public void Rotations(string path, params (double time, Quaternion rotation)[] samples)
            {
                var continuous = new (double time, Quaternion rotation)[samples.Length];
                Quaternion previous = samples[0].rotation.normalized;
                for (int i = 0; i < samples.Length; ++i)
                {
                    var (time, rotation) = samples[i];
                    rotation = rotation.normalized;
                    if (Quaternion.Dot(rotation, previous) < 0)
                        rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                    continuous[i] = (time, rotation);
                    previous = rotation;
                }

                continuous = Simplify(continuous, .55f, (key, from, to, t) =>
                    Quaternion.Angle(key, Quaternion.LerpUnclamped(from, to, t)));
                void Component(string name, Func<Quaternion, float> value)
                {
                    var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + name);
                    Bindings.Add(binding, Spline(Array.ConvertAll(continuous, key => (key.time, value(key.rotation))), true));
                }
                Component("x", key => key.x);
                Component("y", key => key.y);
                Component("z", key => key.z);
                Component("w", key => key.w);
            }

            private static (double time, T value)[] Simplify<T>((double time, T value)[] samples,
                float tolerance, Func<T, T, T, float, float> error)
            {
                if (samples.Length <= 2)
                    return samples;

                var retained = new bool[samples.Length];
                retained[0] = retained[^1] = true;
                var spans = new Stack<(int first, int last)>();
                spans.Push((0, samples.Length - 1));
                while (spans.TryPop(out var span))
                {
                    var (first, last) = span;
                    double duration = samples[last].time - samples[first].time;
                    if (duration <= 0)
                        continue;

                    int split = 0;
                    float peak = tolerance;
                    for (int i = first + 1; i < last; ++i)
                    {
                        float t = (float)((samples[i].time - samples[first].time) / duration);
                        float difference = error(samples[i].value, samples[first].value, samples[last].value, t);
                        if (difference > peak)
                        {
                            peak = difference;
                            split = i;
                        }
                    }

                    if (split > first)
                    {
                        retained[split] = true;
                        spans.Push((first, split));
                        spans.Push((split, last));
                    }
                }

                return samples.Where((_, index) => retained[index]).ToArray();
            }

            public void Yaw(string path, params (double time, float value)[] samples) =>
                Float(path, typeof(Transform), "localEulerAnglesRaw.y", samples);
        }

        public void Movement(Transform actor, string label, params (double time, Vector3 position, float yaw)[] samples)
        {
            Transform motionFrame = actor.Find("Motion");
            if (motionFrame == null)
            {
                motionFrame = Group(actor, "Motion");
                for (int i = actor.childCount - 2; i >= 0; --i)
                    actor.GetChild(i).SetParent(motionFrame, false);
            }
            string path = motionFrame.name;
            motionFrame.localPosition = samples[0].position;
            motionFrame.localRotation = Quaternion.Euler(0, samples[0].yaw, 0);
            Drive(actor, label, curves =>
            {
                curves.Positions(path, Array.ConvertAll(samples, key => (key.time, key.position)));
                curves.Yaw(path, Array.ConvertAll(samples, key => (key.time, key.yaw)));
            });
        }
    }
}
