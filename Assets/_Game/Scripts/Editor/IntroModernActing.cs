using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    /// <summary>Reproducible, editor-baked acting. The existing blocking, prop hand-offs and sample-accurate edit remain the source.</summary>
    internal static partial class IntroModernActing
    {
        private const double Duration = 100.20;
        private const string Baked = " · acting 2026";
        private const string Library = "Assets/_Game/Cinematics/Intro/Acting";
        private readonly struct Beat
        {
            public readonly string Name;
            public readonly float Start, Peak, Hold, End;
            public readonly Vector3 Head, Left, Right, Chest;
            public readonly float Brow;
            public Beat(string name, float start, float peak, float hold, float end, Vector3 head,
                float brow = 0, Vector3 left = default, Vector3 right = default, Vector3 chest = default)
            {
                Name = name; Start = start; Peak = peak; Hold = hold; End = end;
                Head = head; Left = left; Right = right; Chest = chest; Brow = brow;
            }
            public float At(double time) => time <= Start || time >= End ? 0f : time < Peak
                ? Mathf.SmoothStep(0f, 1f, (float)((time - Start) / (Peak - Start))) : time <= Hold
                ? 1f : Mathf.SmoothStep(1f, 0f, (float)((time - Hold) / (End - Hold)));
        }

        private sealed class Actor
        {
            public string Name;
            public Transform Root, Head, Chest, LeftShoulder, RightShoulder, LeftWrist, RightWrist, RightElbow;
            public AnimationClip Clip, Motion;
            public Transform MotionRoot;
            public Beat[] Beats;
            public float[] Blinks;
            public bool Hero, Bed;
            public IEnumerable<Transform> Bones => new[] { Head, Chest, LeftShoulder, RightShoulder, LeftWrist, RightWrist, RightElbow }
                .Where(bone => bone != null).Distinct();
        }

        internal static void Apply(TimelineAsset asset, PlayableDirector director)
        {
            if (Math.Abs(asset.fixedDuration - Duration) > .001)
                throw new InvalidOperationException("Bake the modern acting before making any change to the voiced V4 timing.");
            var tracks = asset.GetOutputTracks().OfType<AnimationTrack>().ToDictionary(track => track.name);
            (Transform root, AnimationClip clip) Take(string name)
            {
                var track = tracks[name];
                var playable = (AnimationPlayableAsset)track.GetClips().Single().asset;
                return (((Animator)director.GetGenericBinding(track)).transform, playable.clip);
            }

            Actor Family(string speaker, string role, Beat[] notes, float[] blinks)
            {
                var (root, clip) = Take(role);
                Transform actor = root.Find(role);
                Transform left = actor.Find("Left shoulder");
                Transform right = actor.Find("Right shoulder");
                return new Actor {
                    Name = speaker, Clip = clip, Root = root, Head = actor.Find("Head"),
                    LeftShoulder = left, RightShoulder = right,
                    LeftWrist = left.Find("Left elbow/Left hand"), RightWrist = right.Find("Right elbow/Right hand"),
                    RightElbow = role == "Father" ? right.Find("Right elbow") : null,
                    Beats = notes, Blinks = blinks
                };
            }

            Actor Hero(string track, string route, Beat[] notes, float[] blinks, bool bed)
            {
                var (root, clip) = Take(track);
                var (motionRoot, motion) = Take(route);
                Transform Bone(string name) => root.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == name);
                return new Actor {
                    Name = "Адам", Clip = clip, Root = root, Head = Bone("Head"), Chest = Bone("Chest"),
                    LeftShoulder = Bone("Clavicle_L"), RightShoulder = Bone("Clavicle_R"),
                    LeftWrist = Bone("Hand_L"), RightWrist = Bone("Hand_R"),
                    Motion = motion, MotionRoot = motionRoot, Hero = true, Bed = bed, Beats = notes, Blinks = blinks
                };
            }

            var actors = new[]
            {
                Family("Елена", "Mother", Elena, new[] { .91f, 3.32f, 7.12f, 9.91f, 14.73f, 17.70f, 21.41f, 24.12f, 28.91f, 32.13f, 35.72f, 40.12f, 44.16f, 50.88f }),
                Family("Виктор", "Father", Viktor, new[] { 1.63f, 4.93f, 7.44f, 10.77f, 13.72f, 17.51f, 20.48f, 23.61f, 26.14f, 30.06f, 34.57f, 39.51f, 45.20f, 49.51f }),
                Family("Соня", "Aunt", Sonya, new[] { 2.03f, 5.32f, 8.86f, 12.22f, 15.65f, 19.07f, 20.62f, 24.54f, 27.04f, 29.55f, 34.06f, 37.16f, 43.47f, 49.15f }),
                Hero("За столом · жесты и мимика", "Посадка и подъём", AdamTable,
                    new[] { 1.84f, 5.63f, 9.71f, 13.01f, 15.52f, 16.89f, 20.62f, 23.42f, 27.44f, 28.93f, 30.92f, 35.05f, 40.24f, 43.73f, 48.96f, 51.01f }, false),
                Hero("Дверь · жест наушников · у кровати", "У двери и кровати", AdamRoom,
                    new[] { 56.53f, 59.79f, 62.11f, 64.16f, 68.83f, 71.51f, 74.85f, 76.49f, 80.03f, 84.50f, 86.38f, 88.63f, 92.15f, 94.77f }, true)
            };
            var dialogue = IntroEdit.LoadDialogue();
            int baked = 0;
            foreach (var actor in actors)
            {
                if (actor.Clip.name.EndsWith(Baked, StringComparison.Ordinal))
                    continue;

                BakeBody(actor);
                if (actor.Hero)
                    HeroFace(actor, dialogue);
                else
                    FamilyFace(actor, dialogue);

                string folder = actor.Hero ? actor.Bed ? "Adam - bedroom" : "Adam - dinner" : actor.Head.parent.name;
                WriteLibrary(actor, folder);
                actor.Clip.EnsureQuaternionContinuity();
                actor.Clip.name += Baked;
                EditorUtility.SetDirty(actor.Clip);
                baked += actor.Beats.Length;
            }
            if (baked > 0) Debug.Log($"FP_INTRO_ACTING baked {baked} named character beats at 30 Hz; original speech and blocking retained.");
        }

        private static void BakeBody(Actor actor)
        {
            // Patch only original character body channels; root motion, feet, headphones hand-offs and scene cues remain untouched.
            var bounds = (from: (double)actor.Beats.Min(beat => beat.Start), until: (double)actor.Beats.Max(beat => beat.End));
            var glasses = actor.RightElbow == null ? null :
                new IntroHeroMotion.Limb(actor.RightShoulder, actor.RightElbow, actor.RightWrist, 135f);
            IntroV4Cast.PatchRotations(actor.Clip, actor.Root, actor.Bones.ToArray(), actor.Motion, actor.MotionRoot,
                new[] { bounds }, time =>
                {
                    Vector3 head = Sum(actor, time, beat => beat.Head);
                    Vector3 left = Sum(actor, time, beat => beat.Left);
                    Vector3 right = Sum(actor, time, beat => beat.Right);
                    Vector3 torso = Sum(actor, time, beat => beat.Chest);
                    Turn(actor.Head, head);
                    Turn(actor.Chest, torso);
                    Turn(actor.LeftShoulder, left);
                    Turn(actor.RightShoulder, right);
                    // Reactions travel from shoulder into a softer, slower settling at the wrist.
                    Turn(actor.LeftWrist, Sum(actor, time - .054, beat => beat.Left) * -.61f);
                    Turn(actor.RightWrist, Sum(actor, time - .067, beat => beat.Right) * -.65f);
                    if (glasses != null)
                    {
                        // Brief thumb-inward adjustment, using the actual head pose so the
                        // hand follows the spectacles rather than an arbitrary point in space.
                        var take = Viktor[3];
                        float touch = take.At(time) * .91f;
                        if (touch > 0)
                        {
                            Vector3 temple = actor.Head.TransformPoint(new Vector3(.079f,.164f,-.103f));
                            Vector3 reach = (actor.Head.up + actor.Head.right * -.24f).normalized;
                            Vector3 wrist = temple - reach * .092f + actor.Head.right * .012f;
                            Quaternion upper = glasses.Upper.localRotation;
                            Quaternion elbow = glasses.Joint.localRotation;
                            Quaternion hand = glasses.End.localRotation;
                            glasses.PlaceHand(wrist, actor.Head.right * .85f - actor.Head.up, reach, 65f);
                            glasses.Upper.localRotation = Quaternion.Slerp(upper, glasses.Upper.localRotation, touch);
                            glasses.Joint.localRotation = Quaternion.Slerp(elbow, glasses.Joint.localRotation, touch);
                            glasses.End.localRotation = Quaternion.Slerp(hand, glasses.End.localRotation, touch);
                        }
                    }
                });

            static void Turn(Transform transform, Vector3 euler)
            {
                if (transform != null && euler.sqrMagnitude > .000001f)
                    transform.localRotation *= Quaternion.Euler(euler);
            }
        }

        private static Vector3 Sum(Actor actor, double time, Func<Beat, Vector3> value)
        {
            Vector3 result = Vector3.zero;
            foreach (var beat in actor.Beats)
                result += value(beat) * beat.At(time);
            return result;
        }

        private static void WriteLibrary(Actor actor, string folder)
        {
            // Small reusable extracts, not new runtime animators or independent loops.
            EnsureFolder(Library);
            string dir = Library + "/" + folder;
            EnsureFolder(dir);
            var paths = actor.Bones.Select(bone => AnimationUtility.CalculateTransformPath(bone, actor.Root)).ToHashSet();
            var curves = AnimationUtility.GetCurveBindings(actor.Clip).Where(binding =>
                paths.Contains(binding.path) && binding.propertyName.StartsWith("m_LocalRotation.", StringComparison.Ordinal) ||
                binding.propertyName.StartsWith("blendShape.Modern ", StringComparison.Ordinal)).ToArray();
            foreach (var beat in actor.Beats)
            {
                string path = $"{dir}/{beat.Name}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip { name = beat.Name, frameRate = 30f };
                    AssetDatabase.CreateAsset(clip, path);
                }
                else clip.ClearCurves();
                var samples = new AnimationCurve[curves.Length];
                for (int i = 0; i < curves.Length; i++)
                {
                    var track = AnimationUtility.GetEditorCurve(actor.Clip, curves[i]);
                    int frames = Mathf.CeilToInt((beat.End - beat.Start) * 30f);
                    var keys = new (double time, float value)[frames + 1];
                    for (int f = 0; f <= frames; f++)
                    {
                        float t = (beat.End - beat.Start) * f / frames;
                        keys[f] = (t, track.Evaluate(beat.Start + t));
                    }
                    samples[i] = IntroTimelineAuthoring.Curves.Spline(keys, true);
                }
                AnimationUtility.SetEditorCurves(clip, curves, samples);
                clip.EnsureQuaternionContinuity();
                EditorUtility.SetDirty(clip);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path[..slash], path[(slash + 1)..]);
        }
    }
}
