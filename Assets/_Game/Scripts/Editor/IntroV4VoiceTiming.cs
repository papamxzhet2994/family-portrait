using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4VoiceTiming
    {
        internal const double Duration = 100.20;
        internal const double Photo = 46.22;

        private static readonly (double before, double after)[] Beats =
        {
            (0, 0), (2.1, 3.05), (5.15, 8.58), (8.65, 14.02), (10.25, 16.15), (13.25, 19.40),
            (15, 22.10), (17.45, 24.60), (20.25, 27.68), (25, 32.80), (28.45, 36.90), (29.7, 38.45),
            (32.65, 43.22), (33.25, 43.98), (35.65, Photo), (37.25, 48.52), (37.9, 49.37), (40, 52.64),
            (42.55, 55.70), (45, 58.62), (48.82, 63.25), (53.1, 69.20), (57, 73.45), (61.5, 78.46),
            (62.39, 79.63), (65.05, 82.62), (68.92, 87.23), (70.55, 89.08), (70.65, 89.18),
            (71.30, 89.83), (74.4, 93.26), (80, Duration)
        };

        public static void Apply()
        {
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(IntroSequenceBuilder.TimelinePath);
            if (timeline == null || Math.Abs(timeline.fixedDuration - IntroV4.Duration) > .001)
                return;

            var scene = EditorSceneManager.OpenScene(InitialPrototypeBuilder.IntroScene);
            var director = scene.GetRootGameObjects().Select(root => root.GetComponent<PlayableDirector>())
                .Single(item => item != null);
            TrackAsset[] tracks = timeline.GetOutputTracks().ToArray();
            TrackAsset speech = tracks.OfType<IntroDialogueTrack>().Single();
            var cues = IntroEdit.LoadDialogue().ToDictionary(cue => cue.id, StringComparer.Ordinal);
            var read = speech.GetClips().Select(clip =>
            {
                var line = (IntroDialogueClip)clip.asset;
                var cue = cues[line.id];
                var audio = IntroAudioStage.Voice(line.id);
                if (audio == null || cue.duration + .001 < audio.length)
                    throw new InvalidOperationException($"Voice cue {line.id} exceeds its authored slot.");
                return (clip, line, cue);
            }).OrderBy(entry => entry.cue.from).ToArray();
            for (int i = 1; i < read.Length; i++)
                if (read[i - 1].cue.from + read[i - 1].cue.duration > read[i].cue.from + .001)
                    throw new InvalidOperationException($"Overlapping voice cues near {read[i].line.id}.");

            foreach (TrackAsset track in tracks.Where(track => track != speech && !track.mutedInHierarchy))
            {
                foreach (TimelineClip clip in track.GetClips())
                {
                    if (clip.asset is AnimationPlayableAsset animation)
                    {
                        if (clip.start != 0 || clip.clipIn != 0 || clip.timeScale != 1)
                            throw new InvalidOperationException($"Unexpected clip offset on {track.name}.");
                        RetimeAnimation(animation.clip);
                    }

                    double start = Remap(clip.start);
                    double end = Remap(clip.end);
                    if (clip.asset is AudioPlayableAsset audio)
                    {
                        if (track.name == "Пространство" || track.name == "Телевизоры" ||
                            track.name == "Радио и наушники" || clip.displayName == "Посуда и часы")
                        {
                            if (audio.clip != null && end - start + clip.clipIn > audio.clip.length)
                            {
                                audio.loop = true;
                                EditorUtility.SetDirty(audio);
                            }
                        }
                        else if (clip.displayName == "Отголосок после наушников")
                            end = start + audio.clip.length;
                        else
                            end = start + clip.duration;
                    }
                    else if (track is ActivationTrack && track.name.StartsWith("Таймер · ", StringComparison.Ordinal))
                    {
                        int digit = track.name[^1] - '0';
                        start = Photo - digit;
                        end = start + 1;
                    }
                    clip.start = start;
                    clip.duration = end - start;
                }
                EditorUtility.SetDirty(track);
            }

            foreach (var (clip, line, cue) in read)
            {
                clip.start = cue.from;
                clip.duration = cue.duration;
                IntroEdit.BindVoice(line, cue);
                EditorUtility.SetDirty(line);
            }
            EditorUtility.SetDirty(speech);

            var notes = read.Select(item => (item.cue, item.line.voice)).ToArray();
            AnimateSpeech("Mother", "Елена", "localEulerAnglesRaw.x", "/Jaw", -5.3f, true);
            AnimateSpeech("Father", "Виктор", "localEulerAnglesRaw.x", "/Jaw", -5.3f, true);
            AnimateSpeech("Aunt", "Соня", "localEulerAnglesRaw.x", "/Jaw", -5.3f, true);
            AnimateSpeech("За столом · жесты и мимика", "Адам", "blendShape.Scream", "Body", 17f, true);
            AnimateSpeech("Дверь · жест наушников · у кровати", "Адам", "blendShape.Scream", "Body", 17f, false);

            var view = (IntroDialogueView)director.GetGenericBinding(speech);
            var viewData = new SerializedObject(view);
            var source = (AudioSource)viewData.FindProperty("voice").objectReferenceValue;
            if (!source.TryGetComponent(out AudioLowPassFilter filter))
                filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.enabled = false;
            filter.lowpassResonanceQ = 1f;
            viewData.FindProperty("voiceFilter").objectReferenceValue = filter;
            viewData.ApplyModifiedPropertiesWithoutUndo();

            var pulse = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<IntroPulseCue>(true)).Single();
            var pulseData = new SerializedObject(pulse);
            pulseData.FindProperty("startTime").floatValue = (float)Remap(IntroV4.Pulse);
            pulseData.ApplyModifiedPropertiesWithoutUndo();

            timeline.fixedDuration = Duration;
            IntroV4BedroomMotion.Apply(timeline, director);
            IntroV4BedroomCamera.Apply(timeline, director);
            IntroV4ActingPass.Apply(timeline, director);
            EditorUtility.SetDirty(timeline);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the scene with the revised dialogue.");
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_INTRO_VOICE baked {read.Length} speech cues, duration {timeline.fixedDuration:F2}s.");

            void AnimateSpeech(string name, string speaker, string property, string path, float amount, bool dining)
            {
                var track = tracks.OfType<AnimationTrack>().SingleOrDefault(item => item.name == name);
                if (track == null)
                    throw new InvalidOperationException($"Missing speech animation track: {name}.");
                var animation = ((AnimationPlayableAsset)track.GetClips().Single().asset).clip;
                var binding = AnimationUtility.GetCurveBindings(animation).Single(item =>
                    item.propertyName == property && item.path.EndsWith(path, StringComparison.Ordinal));
                var curve = AnimationUtility.GetEditorCurve(animation, binding);
                foreach (var (cue, audio) in notes)
                {
                    if (cue.speaker != speaker)
                        continue;
                    bool atTable = cue.id.StartsWith("table.", StringComparison.Ordinal) ||
                        cue.id.StartsWith("photo.", StringComparison.Ordinal);
                    if (dining != atTable || cue.id == "door.scream")
                        continue;
                    curve = AddSpeechEnvelope(curve, audio, cue.from, cue.duration, amount);
                }
                AnimationUtility.SetEditorCurve(animation, binding, curve);
                EditorUtility.SetDirty(animation);
            }
        }

        internal static double Remap(double time)
        {
            int segment = Segment(time, false);
            var (before, after) = Beats[segment];
            return after + (time - before) * Stretch(segment);
        }

        private static double Stretch(int segment) =>
            (Beats[segment + 1].after - Beats[segment].after) / (Beats[segment + 1].before - Beats[segment].before);

        private static int Segment(double time, bool incoming)
        {
            for (int current = 0; current < Beats.Length - 2; current++)
            {
                double boundary = Beats[current + 1].before;
                if (time < boundary - .00005 || incoming && time <= boundary + .00005)
                    return current;
            }
            return Beats.Length - 2;
        }

        private static void RetimeAnimation(AnimationClip clip)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip);
            var curves = new AnimationCurve[bindings.Length];
            for (int i = 0; i < bindings.Length; i++)
            {
                AnimationCurve original = AnimationUtility.GetEditorCurve(clip, bindings[i]);
                Keyframe[] old = original.keys;
                var updated = new List<Keyframe>(old.Length + Beats.Length);
                int next = 1;
                for (int j = 0; j < old.Length; j++)
                {
                    Keyframe key = old[j];
                    while (next < Beats.Length - 1 && Beats[next].before < key.time - .00005)
                    {
                        float seam = (float)Beats[next++].before;
                        if (j == 0 || seam <= old[j - 1].time + .00005f)
                            continue;
                        float sample = original.Evaluate(seam);
                        bool step = float.IsInfinity(old[j - 1].outTangent) || float.IsInfinity(key.inTangent);
                        const float epsilon = .001f;
                        float slope = step ? float.PositiveInfinity :
                            (original.Evaluate(seam + epsilon) - original.Evaluate(seam - epsilon)) / (2 * epsilon);
                        updated.Add(RetimeKey(new Keyframe(seam, sample, slope, slope)));
                    }
                    updated.Add(RetimeKey(key));
                }
                curves[i] = new AnimationCurve(updated.ToArray())
                {
                    preWrapMode = original.preWrapMode,
                    postWrapMode = original.postWrapMode
                };
            }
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

        private static Keyframe RetimeKey(Keyframe key)
        {
            double oldTime = key.time;
            key.time = (float)Remap(oldTime);
            key.inTangent /= (float)Stretch(Segment(oldTime, true));
            key.outTangent /= (float)Stretch(Segment(oldTime, false));
            return key;
        }

        private static AnimationCurve AddSpeechEnvelope(AnimationCurve curve, AudioClip audio,
            double start, double slot, float amount)
        {
            if (audio.channels != 1)
                throw new InvalidOperationException($"{audio.name} must be a mono dialogue take.");
            var pcm = new float[audio.samples];
            if (!audio.GetData(pcm, 0))
                throw new InvalidOperationException($"Could not read the voice samples in {audio.name}.");

            const float stride = .04f;
            int count = Mathf.CeilToInt(audio.length / stride);
            int hop = Mathf.RoundToInt(audio.frequency * stride);
            var rms = new float[count];
            for (int i = 0; i < count; i++)
            {
                int from = Mathf.Min(i * hop, pcm.Length - 1);
                int until = Mathf.Min(from + hop, pcm.Length);
                double power = 0;
                for (int j = from; j < until; j++)
                    power += pcm[j] * pcm[j];
                rms[i] = (float)Math.Sqrt(power / (until - from));
            }
            float reference = Mathf.Max(.02f, rms.OrderBy(value => value).ElementAt((int)((count - 1) * .85)));
            double end = start + slot;
            var keys = curve.keys.Where(key => key.time < start - .001 || key.time > end + .001).ToList();
            keys.Add(new Keyframe((float)start, 0));
            for (int i = 0; i < count; i++)
            {
                float strength = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(reference * .10f, reference, rms[i]));
                keys.Add(new Keyframe((float)(start + (i + .5f) * stride), amount * strength));
            }
            keys.Add(new Keyframe((float)end, 0));
            return new AnimationCurve(keys.OrderBy(key => key.time).ToArray());
        }
    }
}
