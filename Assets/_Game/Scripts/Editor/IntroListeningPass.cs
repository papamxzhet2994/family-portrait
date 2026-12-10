using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    /// <summary>Second acting pass onto the existing voiced edit. Only selected animation channels are baked.</summary>
    public static class IntroListeningPass
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string Marker = " · listening";
        private static readonly string[] Components = { "x", "y", "z", "w" };

        private readonly struct Beat
        {
            public readonly float Start, Peak, Hold, End;
            public readonly Vector3 Offset;

            public Beat(float start, float peak, float hold, float end, float x, float y, float z)
            {
                Start = start; Peak = peak; Hold = hold; End = end;
                Offset = new Vector3(x, y, z);
            }

            public float Weight(float t)
            {
                if (t <= Start || t >= End) return 0f;
                if (t < Peak) return Mathf.SmoothStep(0f, 1f, (t - Start) / (Peak - Start));
                return t <= Hold ? 1f : Mathf.SmoothStep(1f, 0f, (t - Hold) / (End - Hold));
            }
        }

        [MenuItem("Family Portrait/Cinematics/Refine listening and reactions")]
        public static void Apply()
        {
            // Validate every actor before saving. Neither the scene nor the clip timings are rewritten.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var director = scene.GetRootGameObjects().Select(node => node.GetComponent<PlayableDirector>())
                .Single(item => item != null);
            if (director.playableAsset is not TimelineAsset timeline || Math.Abs(timeline.fixedDuration - 100.20) > .001 ||
                !scene.GetRootGameObjects().Any(node => node.name == "Modern opening — authored"))
                throw new InvalidOperationException("The listening pass requires the modern 100.20 s opening.");

            var tracks = timeline.GetOutputTracks().OfType<AnimationTrack>().ToDictionary(track => track.name);
            var elena = new Take(director, tracks["Mother"]);
            var viktor = new Take(director, tracks["Father"]);
            var sonya = new Take(director, tracks["Aunt"]);
            var adam = new Take(director, tracks["За столом · жесты и мимика"]);
            var bedroom = new Take(director, tracks["Дверь · жест наушников · у кровати"]);
            var takes = new[] { elena, viktor, sonya, adam, bedroom };
            if (takes.All(t => t.Clip.name.Contains(Marker, StringComparison.Ordinal)))
            {
                Debug.Log("FP_INTRO_LISTENING already baked");
                return;
            }
            if (takes.Any(t => t.Clip.name.Contains(Marker, StringComparison.Ordinal)))
                throw new InvalidOperationException("Restore the five original animation takes before rebaking.");

            // 14s: in Adam's close-up he raises his chin to start, then folds as Elena talks over him.
            adam.Rotate("Head",
                new(13.45f, 14.19f, 14.74f, 15.43f, -8, 3, 0),
                new(15.68f, 16.58f, 17.73f, 19.18f, 16, -8, 4),
                new(20.37f, 21.25f, 21.68f, 22.50f, -5, 7, -2),
                new(26.77f, 27.29f, 28.95f, 30.15f, 6, -8, -4));
            adam.Rotate("Chest",
                new(13.64f, 14.40f, 14.88f, 15.55f, -5, 1, 0),
                new(15.97f, 16.95f, 18.20f, 19.70f, 9, -3, 2),
                new(27.15f, 27.85f, 29.01f, 30.06f, 5, -2, -2));
            adam.Expression("Fear", new(15.88f, 16.72f, 18.16f, 19.60f, 18, 0, 0),
                new(27.32f, 28.09f, 29.43f, 30.20f, 11, 0, 0));

            // Sonya checks Adam first, then turns back to Elena to cut in; her hand starts and stops,
            // rather than cycling a talking gesture throughout the line.
            sonya.Rotate("Head",
                new(16.08f, 16.69f, 17.85f, 18.56f, 6, 12, -5),
                new(18.47f, 19.05f, 20.25f, 20.87f, -7, -16, 5),
                new(20.90f, 21.55f, 22.32f, 23.07f, 10, 8, -3),
                new(24.40f, 25.06f, 25.89f, 26.84f, -5, 11, 4),
                new(28.25f, 28.91f, 30.34f, 31.52f, 13, -7, -6),
                new(42.08f, 42.88f, 43.56f, 44.37f, 4, 13, 3),
                new(48.78f, 49.62f, 50.07f, 51.49f, -3, 11, -4));
            sonya.Rotate("Left shoulder", new Beat(18.83f, 19.46f, 20.04f, 21.03f, -11, 3, -4));
            sonya.Rotate("Left elbow",
                new(19.03f, 19.59f, 19.98f, 20.98f, -16, 0, 3),
                new(21.28f, 21.70f, 21.88f, 22.48f, 4, 0, -2));
            sonya.Rotate("Left hand", new Beat(19.25f, 19.77f, 20.08f, 20.89f, 6, -9, 8));
            sonya.Eyes(
                new(15.93f, 16.32f, 17.90f, 18.44f, -.0028f, -.0009f, -.0017f),
                new(18.35f, 18.64f, 20.01f, 20.76f, .0030f, .0011f, .0022f),
                new(28.02f, 28.63f, 30.28f, 31.28f, .0019f, -.0015f, -.0016f));

            // Parents get their own reactions: Elena arrests her first response, Viktor looks at her
            // instead of joining in. During the photo setup they settle at different times.
            elena.Rotate("Head",
                new(15.10f, 15.93f, 16.36f, 17.06f, -4, -7, -3),
                new(19.25f, 19.77f, 20.39f, 21.08f, -8, 11, -5),
                new(21.03f, 21.80f, 22.64f, 23.62f, 6, -3, 2),
                new(36.69f, 37.42f, 38.41f, 39.05f, -5, -12, -3),
                new(42.10f, 43.18f, 44.07f, 45.47f, -3, -6, 3),
                new(48.73f, 49.34f, 50.18f, 51.47f, 6, -9, -2));
            elena.Rotate("Left shoulder", new Beat(19.39f, 20.00f, 20.46f, 21.36f, -6, 0, 6));
            elena.Eyes(
                new(19.17f, 19.45f, 20.38f, 20.98f, -.0024f, .0010f, .0022f),
                new(21.00f, 21.68f, 22.27f, 23.16f, .0011f, -.0008f, -.0013f));

            viktor.Rotate("Head",
                new(13.86f, 14.45f, 15.44f, 16.16f, 5, -6, 2),
                new(17.16f, 17.91f, 19.02f, 20.41f, -4, -15, 2),
                new(20.44f, 21.47f, 22.86f, 24.12f, 12, 4, -3),
                new(36.49f, 37.15f, 37.77f, 38.31f, 3, -8, 1),
                new(38.26f, 38.50f, 39.12f, 39.88f, -8, 6, -2),
                new(43.06f, 44.07f, 44.89f, 46.14f, -4, 7, 2));
            viktor.Rotate("Right shoulder", new Beat(20.28f, 20.82f, 21.38f, 22.38f, -6, 1, -3));
            viktor.Rotate("Right elbow", new Beat(20.50f, 21.03f, 21.41f, 22.56f, -9, 0, 2));
            viktor.Eyes(
                new(17.00f, 17.48f, 18.89f, 20.21f, .0027f, .0006f, .0011f),
                new(20.32f, 21.03f, 22.80f, 23.97f, -.0013f, -.0014f, -.0020f));

            // The knock interrupts a breath. By the time he speaks the shoulders have settled.
            // No change to either headphone transfer, the scream, the floor contact or the handoff.
            bedroom.Rotate("Head",
                new(75.31f, 76.49f, 77.14f, 78.72f, 8, 3, -4),
                new(79.32f, 79.66f, 80.08f, 81.51f, -8, -11, 4),
                new(82.31f, 83.07f, 84.28f, 85.19f, 6, 4, -3));
            bedroom.Rotate("Chest",
                new(75.30f, 76.29f, 76.89f, 78.31f, -4, 1, 1),
                new(79.42f, 79.77f, 80.23f, 81.61f, -6, -3, 2),
                new(82.55f, 83.73f, 84.22f, 85.37f, 6, 2, 1));
            bedroom.Expression("Fear",
                new(79.36f, 79.91f, 81.41f, 82.40f, 21, 0, 0),
                new(82.65f, 83.43f, 84.76f, 85.38f, 12, 0, 0));

            foreach (var take in takes) take.Bake();
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_INTRO_LISTENING baked {takes.Sum(t => t.Count)} channels in five existing acting takes");
        }

        private sealed class Take
        {
            private readonly Transform root;
            private readonly Dictionary<EditorCurveBinding, AnimationCurve> originals = new();
            private readonly Dictionary<EditorCurveBinding, AnimationCurve> changes = new();
            public AnimationClip Clip { get; }
            public int Count => changes.Count;

            public Take(PlayableDirector director, AnimationTrack track)
            {
                root = ((Animator)director.GetGenericBinding(track)).transform;
                var edit = track.GetClips().Single();
                if (edit.start != 0 || edit.clipIn != 0 || edit.timeScale != 1)
                    throw new InvalidOperationException("Reaction notes use absolute film seconds: " + track.name);
                Clip = ((AnimationPlayableAsset)edit.asset).clip;
                foreach (var binding in AnimationUtility.GetCurveBindings(Clip))
                    originals.Add(binding, AnimationUtility.GetEditorCurve(Clip, binding));
            }

            private Transform Find(string name) =>
                root.GetComponentsInChildren<Transform>(true).Single(node => node.name == name);
            private EditorCurveBinding Bind(Transform node, Type type, string property) =>
                EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(node, root), type, property);

            private AnimationCurve Source(EditorCurveBinding binding)
            {
                if (!originals.TryGetValue(binding, out var curve) || curve.length < 2)
                    throw new InvalidOperationException($"Missing original channel on {root.name}/{binding.path}: {binding.propertyName}");
                return curve;
            }

            public void Rotate(string joint, params Beat[] beats)
            {
                Transform node = Find(joint);
                EditorCurveBinding[] bindings = Components.Select(c => Bind(node, typeof(Transform), "m_LocalRotation." + c))
                    .ToArray();
                var curves = bindings.Select(Source).ToArray();
                Quaternion Original(float t) =>
                    new Quaternion(curves[0].Evaluate(t), curves[1].Evaluate(t), curves[2].Evaluate(t), curves[3].Evaluate(t));
                var windows = Windows(beats);
                for (int channel = 0; channel < 4; channel++)
                {
                    int c = channel;
                    float Sample(float t)
                    {
                        Quaternion original = Original(t);
                        Vector3 offset = Offset(beats, t);
                        if (offset == Vector3.zero) return original[c];
                        // Retain the original curve's norm and hemisphere so the splice is not a new tangent jump.
                        return (original * Quaternion.Euler(offset))[c];
                    }

                    changes.Add(bindings[c], Rewrite(curves[c], windows, Sample));
                }
            }

            public void Eyes(params Beat[] beats)
            {
                var eyes = Find("Head");
                var windows = Windows(beats);
                foreach (string side in new[] { "Left", "Right" })
                {
                    Transform socket = eyes.Find(side + " eye · inset");
                    foreach (string member in new[] { "Iris", "Pupil", "Brow" })
                    {
                        var node = socket.Find(member);
                        if (member == "Brow")
                            Slide("m_LocalPosition.y", 2, side == "Left" ? 1f : .65f);
                        else
                        {
                            Slide("m_LocalPosition.x", 0);
                            Slide("m_LocalPosition.y", 1);
                        }

                        void Slide(string property, int axis, float gain = 1f)
                        {
                            var binding = Bind(node, typeof(Transform), property);
                            var curve = Source(binding);
                            changes.Add(binding, Rewrite(curve, windows, t => curve.Evaluate(t) + Offset(beats, t)[axis] * gain));
                        }
                    }
                }
            }

            public void Expression(string shape, params Beat[] beats)
            {
                var binding = Bind(Find("Body"), typeof(SkinnedMeshRenderer), "blendShape." + shape);
                var curve = Source(binding);
                changes.Add(binding, Rewrite(curve, Windows(beats),
                    t => Mathf.Clamp(curve.Evaluate(t) + Offset(beats, t).x, 0f, 100f)));
            }

            public void Bake()
            {
                AnimationUtility.SetEditorCurves(Clip, changes.Keys.ToArray(), changes.Values.ToArray());
                Clip.name += Marker;
                EditorUtility.SetDirty(Clip);
            }
        }

        private static Vector3 Offset(Beat[] beats, float t)
        {
            Vector3 result = default;
            foreach (var beat in beats) result += beat.Offset * beat.Weight(t);
            return result;
        }

        private static List<(float start, float end)> Windows(Beat[] beats)
        {
            var result = new List<(float start, float end)>();
            foreach (var b in beats.OrderBy(beat => beat.Start))
            {
                if (!(b.Start < b.Peak && b.Peak <= b.Hold && b.Hold < b.End))
                    throw new InvalidOperationException("Invalid acting beat envelope.");
                if (result.Count > 0 && b.Start <= result[^1].end)
                    result[^1] = (result[^1].start, Mathf.Max(b.End, result[^1].end));
                else
                    result.Add((b.Start, b.End));
            }
            return result;
        }

        private static AnimationCurve Rewrite(AnimationCurve original, List<(float start, float end)> windows,
            Func<float, float> value)
        {
            // Keep every original key outside the active beat, and splice into the exact base value at its ends.
            var old = original.keys;
            var keys = old.Where(k => !windows.Any(w => k.time >= w.start && k.time <= w.end)).ToList();
            foreach (var (start, end) in windows)
            {
                int count = Mathf.CeilToInt((end - start) * 30f);
                var moments = new SortedSet<float>(old.Where(k => k.time > start && k.time < end).Select(k => k.time));
                for (int i = 0; i <= count; i++)
                {
                    float t = Mathf.Lerp(start, end, i / (float)count);
                    // Don't place near-identical extra keys alongside an existing baked sample.
                    if (i == 0 || i == count || !moments.GetViewBetween(t - .004f, t + .004f).Any())
                        moments.Add(t);
                }
                foreach (float t in moments)
                {
                    const float dt = .001f;
                    float slope = (value(t + dt) - value(t - dt)) / (2f * dt);
                    keys.Add(new Keyframe(t, value(t), slope, slope));
                }
            }
            return new AnimationCurve(keys.OrderBy(k => k.time).ToArray())
            {
                preWrapMode = original.preWrapMode, postWrapMode = original.postWrapMode
            };
        }
    }
}
