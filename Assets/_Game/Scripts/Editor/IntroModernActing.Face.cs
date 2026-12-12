using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static partial class IntroModernActing
    {
        private const string Spread = "Modern Spread";
        private const string Round = "Modern Round";
        private const string Seal = "Modern Seal";

        private readonly struct Mouth
        {
            public readonly float Open, Spread, Round, Seal;
            public Mouth(float open, float spread, float round, float seal)
            {
                Open = open; Spread = spread; Round = round; Seal = seal;
            }
        }

        // Approximate Russian sound classes from the written line; the original voice determines
        // pauses and the open/close amplitude. This does not claim phoneme-by-phoneme forced alignment.
        private static Mouth Sound(char c)
        {
            if ("аыя".Contains(c)) return new Mouth(.90f,.14f,0f,0f);
            if ("оёую".Contains(c)) return new Mouth(.60f,0f,.88f,0f);
            if ("иеэ".Contains(c)) return new Mouth(.47f,.88f,0f,0f);
            if ("бпм".Contains(c)) return new Mouth(.05f,0f,0f,1f);
            if ("фв".Contains(c)) return new Mouth(.23f,.23f,0f,.55f);
            if ("жшчщ".Contains(c)) return new Mouth(.25f,.15f,.44f,.13f);
            return new Mouth(.46f,.28f,.06f,0f);
        }

        private sealed class Speech
        {
            public double Start, Stop;
            public (double time, Mouth mouth)[] Samples;
        }

        private static Speech[] ReadSpeech(Actor actor, IntroEdit.DialogueCue[] notes, bool refresh = false)
        {
            bool Included(IntroEdit.DialogueCue cue) => cue.speaker == actor.Name &&
                (actor.Bed ? cue.id.StartsWith("door.", StringComparison.Ordinal) && cue.id != "door.scream" : cue.id.StartsWith("table.", StringComparison.Ordinal) ||
                    cue.id.StartsWith("photo.", StringComparison.Ordinal));
            return notes.Where(Included).Select(cue =>
            {
                AudioClip voice = IntroAudioStage.Voice(cue.id);
                if (voice == null || voice.channels != 1)
                    return null;
                char[] letters = cue.words.ToLowerInvariant().Where(c => c >= 'а' && c <= 'я' || c == 'ё')
                    .Where(c => c != 'ъ' && c != 'ь').ToArray();
                var pcm = new float[voice.samples];
                if (letters.Length == 0 || !voice.GetData(pcm, 0))
                    return null;
                int hop = Mathf.Max(1, voice.frequency / 30);
                int count = Mathf.CeilToInt(pcm.Length / (float)hop);
                var rms = new float[count];
                for (int i = 0; i < count; i++)
                {
                    int from = i * hop, to = Mathf.Min(pcm.Length, from + hop);
                    double sum = 0;
                    for (int j = from; j < to; j++) sum += pcm[j] * pcm[j];
                    rms[i] = (float)Math.Sqrt(sum / (to - from));
                }
                float level = Mathf.Max(.014f, rms.OrderBy(v => v).ElementAt((int)((rms.Length - 1) * .81f)));
                var weights = rms.Select(v => Mathf.SmoothStep(0f, 1f, (v / level - .035f) * 3f)).ToArray();
                float total = Mathf.Max(.01f, weights.Sum());
                var keys = new List<(double, Mouth)> { (cue.from, default) };
                float progress = 0f;
                double stop = Math.Min(cue.from + cue.duration, cue.from + voice.length + .024);
                for (int i = 1; i < count; i++)
                {
                    double time = cue.from + i * hop / (double)voice.frequency;
                    if (time >= stop - .001)
                        break;
                    float energy = Mathf.Clamp01((rms[i - 1] + 2f * rms[i] + rms[Mathf.Min(count - 1, i + 1)]) / (4f * level));
                    float phoneme = (progress + .5f * weights[i]) / total * letters.Length;
                    progress += weights[i];
                    int index = Mathf.Min(letters.Length - 1, Mathf.FloorToInt(phoneme));
                    Mouth core = Sound(letters[index]);
                    Mouth next = Sound(letters[Mathf.Min(index + 1, letters.Length - 1)]);
                    float ease = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.54f, 1f, phoneme - index));
                    float Voice(float a, float b) => Mathf.Lerp(a, b, ease) * energy;
                    keys.Add((time, new Mouth(Voice(core.Open, next.Open), Voice(core.Spread, next.Spread),
                        Voice(core.Round, next.Round), Voice(core.Seal, next.Seal))));
                }
                keys.Add((stop, default));
                // Remove the previous take even where the replacement line has a shorter tail.
                double start = refresh ? Math.Max(0, cue.from - .15) : cue.from;
                double end = refresh ? cue.from + cue.duration + .06 : stop;
                if (refresh)
                {
                    keys.Insert(0, (start, default));
                    if (end > stop) keys.Add((end, default));
                }
                return new Speech { Start = start, Stop = end, Samples = keys.ToArray() };
            }).Where(line => line != null).ToArray();
        }

        private static void Put(Actor actor, EditorCurveBinding binding, IEnumerable<(double time, float value)> values)
        {
            // Different actions can coincide near a neutral splice; keep one stable value per float time.
            var keys = values.GroupBy(key => (float)key.time).Select(group => group.Last())
                .OrderBy(key => key.time).ToArray();
            AnimationUtility.SetEditorCurve(actor.Clip, binding, IntroTimelineAuthoring.Curves.Spline(keys));
        }

        private static void SpeechChannel(Actor actor, EditorCurveBinding binding, Speech[] lines, float rest,
            Func<Mouth, float> value)
        {
            var previous = AnimationUtility.GetEditorCurve(actor.Clip, binding);
            var keys = previous == null ? new List<(double, float)> { (0, rest), (Duration, rest) } :
                previous.keys.Where(key => !lines.Any(line => key.time > line.Start - .001 && key.time < line.Stop + .001))
                    .Select(key => ((double)key.time, key.value)).ToList();
            foreach (Speech line in lines)
            {
                keys.AddRange(line.Samples.Select(sample => (sample.time, value(sample.mouth))));
                if (previous != null)
                {
                    // Conserve intentionally authored emotion outside the speaking take, including Adam's scream.
                    if (line.Start > .03) keys.Add((line.Start - .03, previous.Evaluate((float)(line.Start - .03))));
                    if (line.Stop < Math.Max(Duration, actor.Clip.length) - .03) keys.Add((line.Stop + .03, previous.Evaluate((float)(line.Stop + .03))));
                }
            }
            Put(actor, binding, keys);
        }

        private static void FamilyMouth(Actor actor, IntroEdit.DialogueCue[] dialogue, bool refresh = false)
        {
            EditorCurveBinding Binding(Transform t, string p) =>
                EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(t, actor.Root), typeof(Transform), p);
            Speech[] lines = ReadSpeech(actor, dialogue, refresh);
            var jaw = actor.Head.Find("Jaw");
            if (lines.Length > 0)
                SpeechChannel(actor, Binding(jaw, "localEulerAnglesRaw.x"), lines, 0f, pose => -7.0f * pose.Open);
            var lips = jaw.Find("Neutral");
            if (lips != null && lines.Length > 0)
            {
                SpeechChannel(actor, Binding(lips, "m_LocalScale.x"), lines, 1f,
                    pose => 1f + .13f * pose.Spread - .19f * pose.Round - .075f * pose.Seal);
                SpeechChannel(actor, Binding(lips, "m_LocalScale.y"), lines, 1f,
                    pose => 1f + .18f * pose.Open + .16f * pose.Round - .25f * pose.Seal);
                SpeechChannel(actor, Binding(lips, "m_LocalPosition.z"), lines, lips.localPosition.z,
                    pose => lips.localPosition.z - .0032f * pose.Round);
            }

        }

        private static void FamilyFace(Actor actor, IntroEdit.DialogueCue[] dialogue)
        {
            EditorCurveBinding Binding(Transform t, string p) =>
                EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(t, actor.Root), typeof(Transform), p);
            FamilyMouth(actor, dialogue);

            foreach (int side in new[] { -1, 1 })
            {
                Transform eye = actor.Head.Find(side < 0 ? "Left eye · inset" : "Right eye · inset");
                if (eye == null) continue;
                Transform iris = eye.Find("Iris"), pupil = eye.Find("Pupil");
                Transform white = eye.Find("Eye white under lids"), lid = eye.Find("Upper eyelid · crease");
                Transform seam = eye.Find("Socket seam"), brow = eye.Find("Brow");
                if (iris == null || pupil == null || white == null || lid == null || brow == null || seam == null)
                    continue;
                var clock = new SortedSet<double> { 0, Duration };
                foreach (var b in actor.Beats)
                {
                    clock.Add(b.Start); clock.Add(b.Peak); clock.Add(b.Hold); clock.Add(b.End);
                }
                foreach (float blink in actor.Blinks)
                {
                    clock.Add(blink - .065); clock.Add(blink); clock.Add(blink + .027);
                    clock.Add(blink + .105);
                }
                float BrowAt(double t) => actor.Beats.Sum(b => b.At(t) * b.Brow);
                float Close(double t)
                {
                    float value = 0;
                    foreach (float blink in actor.Blinks)
                    {
                        if (t >= blink - .065 && t <= blink + .105)
                        {
                            float u = t < blink ? Mathf.InverseLerp(blink - .065f, blink, (float)t) :
                                1f - Mathf.InverseLerp(blink + .027f, blink + .105f, (float)t);
                            value = Mathf.Max(value, Mathf.SmoothStep(0f, 1f, u));
                        }
                    }
                    return Mathf.Max(value, Mathf.Clamp01(-BrowAt(t)) * .22f);
                }

                void Channel(Transform node, string property, Func<double, float> sample) =>
                    Put(actor, Binding(node, property), clock.Select(t => (t, sample(t))));
                foreach (var node in new[] { white, seam })
                {
                    Vector3 scale = node.localScale;
                    float y = node.localPosition.y, pivot = iris.localPosition.y;
                    Channel(node, "m_LocalScale.y", t => scale.y * (1f - .94f * Close(t)));
                    Channel(node, "m_LocalPosition.y", t => y + (pivot - y) * .94f * Close(t));
                }
                foreach (var node in new[] { iris, pupil })
                {
                    Vector3 p = node.localPosition;
                    float height = node.localScale.y;
                    Channel(node, "m_LocalPosition.x", t => p.x +
                        Mathf.Clamp(Sum(actor, t + .055, b => b.Head).y * -.00026f, -.004f, .004f));
                    Channel(node, "m_LocalPosition.y", t => p.y +
                        Mathf.Clamp(Sum(actor, t + .062, b => b.Head).x * -.00019f, -.0022f, .0022f) * (1f - Close(t)));
                    Channel(node, "m_LocalScale.y", t => height * (1f - .97f * Close(t)));
                }
                Channel(lid, "m_LocalPosition.y", t => lid.localPosition.y - .008f * Close(t));
                Channel(brow, "m_LocalPosition.y", t => brow.localPosition.y +
                    (.0046f + side * .0009f) * BrowAt(t));
            }
        }

        private static void HeroFace(Actor actor, IntroEdit.DialogueCue[] dialogue)
        {
            var body = actor.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(mesh => mesh.name == "Body");
            string path = AnimationUtility.CalculateTransformPath(body.transform, actor.Root);
            EditorCurveBinding Shape(string name) =>
                EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + name);
            if (body.sharedMesh.GetBlendShapeIndex("Blink") >= 0)
            {
                var old = AnimationUtility.GetEditorCurve(actor.Clip, Shape("Blink"));
                // Keep longer authored eyelid closures at the impact/scream.
                var blink = old?.keys.Where(k => !actor.Blinks.Any(t => k.time > t - .075f && k.time < t + .135f))
                    .Select(k => ((double)k.time, k.value)).ToList() ?? new List<(double, float)> { (0, 0), (Duration, 0) };
                foreach (float time in actor.Blinks)
                {
                    blink.Add((time - .069f, old?.Evaluate(time - .069f) ?? 0));
                    blink.Add((time, 96f));
                    blink.Add((time + .025f, 92f));
                    blink.Add((time + .121f, old?.Evaluate(time + .121f) ?? 0));
                }
                Put(actor, Shape("Blink"), blink);
            }
            HeroMouth(actor, body, dialogue);
        }

        private static void HeroMouth(Actor actor, SkinnedMeshRenderer body,
            IntroEdit.DialogueCue[] dialogue, bool refresh = false)
        {
            string path = AnimationUtility.CalculateTransformPath(body.transform, actor.Root);
            EditorCurveBinding Shape(string name) =>
                EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + name);
            Speech[] lines = ReadSpeech(actor, dialogue, refresh);
            if (lines.Length == 0 || body.sharedMesh.GetBlendShapeIndex("Scream") < 0)
                return;
            SpeechChannel(actor, Shape("Scream"), lines, 0f, pose => 18f * pose.Open);
            if (AddHeroVisemes(actor, body))
            {
                SpeechChannel(actor, Shape(Spread), lines, 0f, pose => 80f * pose.Spread);
                SpeechChannel(actor, Shape(Round), lines, 0f, pose => 80f * pose.Round);
                SpeechChannel(actor, Shape(Seal), lines, 0f, pose => 77f * pose.Seal);
            }
        }

        private static bool AddHeroVisemes(Actor actor, SkinnedMeshRenderer body)
        {
            Mesh source = body.sharedMesh;
            if (source.GetBlendShapeIndex(Spread) >= 0)
                return true;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(YoungManHeroBuilder.PrefabPath);
            if (prefab == null)
                return false;
            Transform reference = prefab.transform;
            Transform mouth = reference.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Mouth Mount");
            Transform head = reference.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Head Mount");
            Vector3 center = reference.InverseTransformPoint(mouth.position);
            float front = Mathf.Sign(reference.InverseTransformDirection(mouth.position - head.position).z);
            Matrix4x4 toActor = actor.Root.worldToLocalMatrix * body.transform.localToWorldMatrix;
            Matrix4x4 toMesh = toActor.inverse;
            using var data = MeshUtility.AcquireReadOnlyMeshData(source);
            using var vertices = new NativeArray<Vector3>(source.vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            var spread = new Vector3[vertices.Length];
            var round = new Vector3[vertices.Length];
            var seal = new Vector3[vertices.Length];
            int edited = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = toActor.MultiplyPoint3x4(vertices[i]) - center;
                float z = p.z * front;
                if (Mathf.Abs(p.x) > .063f || Mathf.Abs(p.y) > .035f || z < -.051f)
                    continue;
                float k = Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x)-.017f)/.028f, 2f) - Mathf.Pow(p.y/.019f, 2f)) *
                    Mathf.SmoothStep(0, 1, (z + .051f) / .037f);
                if (k < .04f) continue;
                spread[i] = toMesh.MultiplyVector(new Vector3(p.x * .21f, -p.y * .16f, 0f) * k);
                round[i] = toMesh.MultiplyVector(new Vector3(-p.x * .24f, p.y * .11f, front * .006f) * k);
                seal[i] = toMesh.MultiplyVector(new Vector3(0f, -p.y * .42f, -front * .0014f) * k);
                edited++;
            }
            if (edited < 10)
            {
                Debug.LogWarning("FP_INTRO_ACTING could not localize Adam's mouth vertices; prior mouth mesh retained.", body);
                return false;
            }
            var face = Object.Instantiate(source);
            face.name = actor.Bed ? "Adam · modern bedroom visemes" : "Adam · modern dinner visemes";
            face.AddBlendShapeFrame(Spread, 100f, spread, null, null);
            face.AddBlendShapeFrame(Round, 100f, round, null, null);
            face.AddBlendShapeFrame(Seal, 100f, seal, null, null);
            // The original Timeline is already large. An external mesh keeps each serialized
            // object independently editable and keeps this addition below GitHub's file cap.
            EnsureFolder(Library);
            string meshDirectory = Library + "/Meshes";
            EnsureFolder(meshDirectory);
            string meshPath = meshDirectory + (actor.Bed ? "/Adam Bedroom Face.asset" : "/Adam Dinner Face.asset");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing == null)
                AssetDatabase.CreateAsset(face, meshPath);
            else
            {
                EditorUtility.CopySerialized(face, existing);
                Object.DestroyImmediate(face);
                face = existing;
                EditorUtility.SetDirty(face);
            }
            body.sharedMesh = face;
            foreach (var shape in new[] { Spread, Round, Seal })
                body.SetBlendShapeWeight(face.GetBlendShapeIndex(shape), 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            EditorUtility.SetDirty(body);
            return true;
        }
    }
}
