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
    internal static class IntroV4Cast
    {
        private const double End = 80;
        private const double Hall = 38.5;
        private const double Bedroom = 43;
        public const string PhoneSmile = "Phone Smile";

        private static readonly (double from, double until)[] AdamAtTable = { (8.65, 10.15), (20.25, 22.5), (28.45, 29.6) };
        private static readonly (double from, double until)[] ElenaAtTable =
        {
            (2.1, 5.05), (10.25, 13.15), (15, 17.25), (25, 28.35), (33.25, 35.6), (37.9, 39.65)
        };
        private static readonly (double from, double until)[] ViktorAtTable = { (5.15, 8.55), (29.7, 30.95) };
        private static readonly (double from, double until)[] SonyaAtTable = { (13.25, 14.9), (17.45, 20.0) };
        private static readonly (double oldTime, double newTime)[] FamilyTiming =
            { (0, 0), (64, 28.95), (67, 30.40), (69, 31.32), (72.68, 33.65), (77, 34.8), (89, 39.85), (155, End) };
        private static readonly (double oldTime, double newTime)[] DinnerTiming =
        {
            (0, 0), (51.8, 24), (58.2, 28.5), (60.8, 29.45), (72.55, 29.79), (72.8, 30), (73.78, 31.05),
            (74.8, 32.05), (76.2, 33.78), (79, 35.65), (87.6, 37.25), (89, Hall), (155, End)
        };
        private static readonly (double oldTime, double newTime)[] HallTiming =
        {
            (0, 0), (89, Hall), (89.55, 38.83), (91.23, 39.53), (93.03, 40.64),
            (97, 41.92), (98.72, 42.39), (101, Bedroom), (155, End)
        };
        private static readonly (double oldTime, double newTime)[] BedroomTiming =
        {
            (0, 0), (101, Bedroom), (101.83, 43.46), (102.69, 44), (103.52, 44.36), (106.2, 44.60),
            (108.25, 45.72), (109.60, 46.57), (137, 60), (139.50, 61.64),
            (141.10, 62.42), (155, End)
        };

        internal static void Apply(TimelineAsset asset, PlayableDirector director, Transform cast)
        {
            var tracks = asset.GetOutputTracks().ToDictionary(track => track.name, StringComparer.Ordinal);
            AnimationClip chairs = Animation(tracks, "Отодвинутые стулья");
            Remap(chairs, binding => binding.path.EndsWith(" · 1", StringComparison.Ordinal) ? DinnerTiming :
                binding.path.EndsWith(" · 5", StringComparison.Ordinal) ? null : FamilyTiming);
            FitTrack(tracks["Отодвинутые стулья"], "Стулья · отход от стола");

            var familyGroup = (GroupTrack)tracks["Mother"].parent;
            Family(asset, director, tracks, cast, "Mother", "Елена · мать", ElenaAtTable);
            Family(asset, director, tracks, cast, "Father", "Виктор · отец", ViktorAtTable);
            Family(asset, director, tracks, cast, "Aunt", "Соня · сестра", SonyaAtTable);
            Transform uncle = cast.Find("Uncle · animation");
            uncle.gameObject.SetActive(false);
            foreach (TrackAsset track in tracks.Values.Where(track => track.name == "Uncle" ||
                track.name.StartsWith("Uncle · ", StringComparison.Ordinal)).ToArray())
            {
                director.ClearGenericBinding(track);
                track.muted = true;
                EditorUtility.SetDirty(track);
            }
            EditorUtility.SetDirty(familyGroup);

            Activation(asset, (ActivationTrack)tracks["За столом и на снимке"], "Адам · за столом и на фото", (0, Hall));
            Activation(asset, (ActivationTrack)tracks["Идёт"], "Адам · выход из гостиной", (Hall, Bedroom));
            Activation(asset, (ActivationTrack)tracks["Спальня"], "Адам · спальня", (Bedroom, End));
            Hide(director, tracks, "Повреждение эмульсии");

            AnimationClip seatedPath = Retimed(tracks, "Посадка и подъём", "Адам · подъём и выход к семье", DinnerTiming);
            AnimationClip seatedPose = Retimed(tracks, "За столом · жесты и мимика", "Адам · жесты за столом", DinnerTiming);
            AnimationClip hallPose = Retimed(tracks, "Шаг", "Адам · быстрые шаги", HallTiming);
            Retimed(tracks, "От стола через порог", "Адам · маршрут до спальни", HallTiming);
            AnimationClip bedroomPath = Retimed(tracks, "У двери и кровати", "Адам · дверь, кровать и подъём", BedroomTiming);
            AnimationClip bedroomPose = Retimed(tracks, "Дверь · жест наушников · у кровати",
                "Адам · жесты и крик в спальне", BedroomTiming);
            BedroomFacing(bedroomPath);
            Transform seated = AnimatorBinding(director, tracks["За столом · жесты и мимика"]).transform;
            Transform bedroom = AnimatorBinding(director, tracks["Дверь · жест наушников · у кровати"]).transform;
            HeroFaces(asset, seated, seatedPose, bedroom, bedroomPose);
            HeroHeadphones(asset, director, tracks, seated, seatedPose, seatedPath, bedroom, bedroomPose, bedroomPath);
            EditorUtility.SetDirty(hallPose);
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(asset);
        }

        private static void Family(TimelineAsset asset, PlayableDirector director, Dictionary<string, TrackAsset> tracks,
            Transform cast, string name, string role, (double from, double until)[] lines)
        {
            Transform wrapper = cast.Find(name + " · animation");
            wrapper.name = role;
            AnimationClip pose = Retimed(tracks, name, role, FamilyTiming);
            Transform actor = wrapper.Find(name);
            Transform jaw = actor.Find("Head/Jaw");
            WriteCurve(pose, wrapper, jaw, "localEulerAnglesRaw.x", VoiceCurve(lines, -5.3f));
            if (name == "Aunt")
            {
                Vector3 scale = actor.localScale;
                actor.localScale = new Vector3(scale.x * .91f, scale.y, scale.z * .95f);
            }
            if (name == "Mother")
                ElenaGesture(wrapper, actor, pose);

            // Leave all three facial models in the scene. The scene and photograph use one modest staged expression.
            var neutral = (ActivationTrack)tracks[name + " · обычное выражение"];
            var smile = (ActivationTrack)tracks[name + " · первая улыбка"];
            Hide(director, tracks, name + " · застывшая улыбка");
            Activation(asset, neutral, role + " · обычное выражение", (0, 35.65), (37.25, End));
            Activation(asset, smile, role + " · улыбка на фото", (35.65, 37.25));
        }

        private static void ElenaGesture(Transform wrapper, Transform actor, AnimationClip pose)
        {
            Transform upper = actor.Find("Right shoulder");
            Transform elbow = upper.Find("Right elbow");
            Transform wrist = elbow.Find("Right hand");
            Transform nearShoulder = actor.Find("Left shoulder");
            Transform nearElbow = nearShoulder.Find("Left elbow");
            Transform nearHand = nearElbow.Find("Left hand");
            Transform head = actor.Find("Head");
            var limb = new IntroHeroMotion.Limb(upper, elbow, wrist, 118);
            var sleeveHand = new IntroHeroMotion.Limb(nearShoulder, nearElbow, nearHand, 118);
            PatchRotations(pose, wrapper, new[] { upper, elbow, wrist, nearShoulder, nearElbow, nearHand, head }, null, null,
                new[] { (25.13, 26.88), (32.75, 35.25) }, time =>
                {
                    float reach = Pulse(time, 25.13, 25.73, 26.25, 26.88);
                    if (reach > 0)
                    {
                        Vector3 target = actor.parent.parent.TransformPoint(new Vector3(.64f, 1.021f, 1.383f));
                        Quaternion palm = Quaternion.FromToRotation(wrist.TransformDirection(Vector3.down), -actor.forward) *
                            wrist.rotation;
                        limb.Place(Vector3.Lerp(wrist.position, target, reach), actor.right * .72f - Vector3.up,
                            Quaternion.Slerp(wrist.rotation, palm, reach));
                    }
                    float look = Pulse(time, 32.75, 33.24, 34.51, 35.25);
                    head.localRotation *= Quaternion.Euler(3f * look, -21f * look, -3f * look);
                    float straighten = Pulse(time, 33.35, 33.86, 34.15, 34.8);
                    if (straighten > 0)
                    {
                        Vector3 sleeve = actor.parent.parent.TransformPoint(new Vector3(-.57f, 1.37f, 2.35f));
                        sleeveHand.PlaceHand(Vector3.Lerp(nearHand.position, sleeve, straighten),
                            Vector3.down - actor.forward * .35f, (sleeve - nearShoulder.position).normalized, 42f);
                    }
                });
        }

        private static void HeroFaces(TimelineAsset asset, Transform seated, AnimationClip dining,
            Transform bedroom, AnimationClip reaction)
        {
            SkinnedMeshRenderer body = Body(seated);
            float[] opening = { 12, 4, 17, 7, 10, 5, 15, 4 };
            AnimationCurve dialogue = VoiceCurve(AdamAtTable, 1, opening);
            AddPulse(dialogue, 35.06, 35.35, 35.6, 35.65, 13);
            AddPulse(dialogue, 37.25, 37.52, 37.88, 38.14, 14);
            Shape(dining, seated, body, "Scream", dialogue);
            Shape(dining, seated, body, "Fear", KeyCurve((0, 0), (34.95, 0), (35.28, 38),
                (35.63, 24), (35.65, 0), (37.24, 0), (37.25, 35), (37.79, 29), (38.19, 0), (End, 0)));
            if (MakeSmile(asset, seated, body))
                Shape(dining, seated, body, PhoneSmile, KeyCurve((0, 0), (35.649, 0), (35.65, 88),
                    (37.249, 88), (37.25, 0), (End, 0)));

            body = Body(bedroom);
            AnimationCurve shout = VoiceCurve(new[] { (67.45, 68.9) }, 1, opening);
            AddPulse(shout, 70.40, 70.72, 71.47, 71.89, 98);
            Shape(reaction, bedroom, body, "Scream", shout);
            Shape(reaction, bedroom, body, "Fear", KeyCurve((0, 0), (58.9, 0), (60.1, 26), (62.5, 34),
                (64.0, 24), (67.9, 39), (69.9, 61), (70.46, 34), (70.71, 0), (71.55, 0), (72.5, 31),
                (74.1, 18), (77.2, 0), (End, 0)));
        }

        private static void BedroomFacing(AnimationClip motion)
        {
            EditorCurveBinding yaw = AnimationUtility.GetCurveBindings(motion).Single(binding => binding.propertyName == "localEulerAnglesRaw.y");
            AnimationCurve curve = AnimationUtility.GetEditorCurve(motion, yaw);
            var keys = curve.keys.Where(key => key.time < 62.43f).ToList();
            keys.AddRange(new[] { new Keyframe(62.65f, -62), new Keyframe(67, -70), new Keyframe(69.7f, -73),
                new Keyframe(70.65f, -76), new Keyframe(71.78f, -76), new Keyframe(76.2f, IntroSequenceBuilder.SpawnYaw),
                new Keyframe((float)End, IntroSequenceBuilder.SpawnYaw) });
            AnimationUtility.SetEditorCurve(motion, yaw, Linear(keys));
            EditorCurveBinding height = AnimationUtility.GetCurveBindings(motion).Single(binding => binding.propertyName == "m_LocalPosition.y");
            curve = AnimationUtility.GetEditorCurve(motion, height);
            keys = curve.keys.Where(key => key.time < 62.43f).ToList();
            keys.Add(new Keyframe(76.2f, IntroSequenceBuilder.Spawn.y));
            keys.Add(new Keyframe((float)End, IntroSequenceBuilder.Spawn.y));
            AnimationUtility.SetEditorCurve(motion, height, Linear(keys));
            EditorUtility.SetDirty(motion);
        }

        private static void HeroHeadphones(TimelineAsset asset, PlayableDirector director, Dictionary<string, TrackAsset> tracks,
            Transform seated, AnimationClip dining, AnimationClip seatedPath, Transform bedroom, AnimationClip room, AnimationClip bedroomPath)
        {
            var neckTrack = (ActivationTrack)tracks["Наушники за столом"];
            ((GameObject)director.GetGenericBinding(neckTrack)).SetActive(false);
            Activation(asset, neckTrack, "Адам · наушники на шее", (5.55, Hall));
            var bedroomWornTrack = (ActivationTrack)tracks["Надевает наушники"];
            var roomWorn = (GameObject)director.GetGenericBinding(bedroomWornTrack);
            Activation(asset, bedroomWornTrack, "Адам · наушники в спальне", (48.25, 58.43));
            Transform diningHead = Find(seated, "Head");
            Transform diningFace = Find(seated, "Face Mount");
            GameObject dinnerWorn = IntroHeroAppearance.WornHeadphones(seated, diningFace, diningHead, FaceSign(seated));
            var wornTrack = asset.CreateTrack<ActivationTrack>((GroupTrack)bedroomWornTrack.parent, "Адам · наушники на ушах");
            director.SetGenericBinding(wornTrack, dinnerWorn);
            Activation(asset, wornTrack, wornTrack.name, (0, 4.68));
            dinnerWorn.SetActive(true);

            Transform seatedRoot = seated.parent.parent;
            Transform bedroomRoot = bedroom.parent.parent;
            HeroHands(seated, dining, seatedRoot, seatedPath, false);
            HeroHands(bedroom, room, bedroomRoot, bedroomPath, true);
            AddHeldHeadphones(asset, director, (GroupTrack)wornTrack.parent, "Адам · снимает наушники",
                dinnerWorn, seated, dining, seatedRoot, seatedPath, (4.68, 5.55), 4.68);
            AddHeldHeadphones(asset, director, (GroupTrack)wornTrack.parent, "Адам · поднимает наушники",
                roomWorn, bedroom, room, bedroomRoot, bedroomPath, (47.32, 48.25), 48.25);
            AddHeldHeadphones(asset, director, (GroupTrack)wornTrack.parent, "Адам · снимает наушники в спальне",
                roomWorn, bedroom, room, bedroomRoot, bedroomPath, (58.43, 59.16), 58.43);
        }

        private static void HeroHands(Transform model, AnimationClip pose, Transform actor, AnimationClip motion, bool room)
        {
            var chain = new Transform[6];
            var arms = new IntroHeroMotion.Limb[2];
            for (int i = 0; i < 2; i++)
            {
                string suffix = i == 0 ? "R" : "L";
                chain[i * 3] = Find(model, "UpperArm_" + suffix);
                chain[i * 3 + 1] = Find(model, "Forearm_" + suffix);
                chain[i * 3 + 2] = Find(model, "Hand_" + suffix);
                arms[i] = new IntroHeroMotion.Limb(chain[i * 3], chain[i * 3 + 1], chain[i * 3 + 2], 122);
            }
            float forward = FaceSign(model);
            Transform face = Find(model, "Face Mount");
            Transform spine = Find(model, "Spine");
            Transform head = Find(model, "Head");
            var adjusted = chain.Concat(new[] { spine, head }).ToArray();
            (double, double)[] windows = room ?
                new[] { (44.36, 44.61), (46.73, 48.74), (48.78, 53.19), (57.78, 59.36), (62.3, 76.2) } :
                new[] { (3.75, 5.72), (28.48, 29.47) };
            PatchRotations(pose, model, adjusted, motion, actor, windows, time =>
            {
                float lift = room
                    ? Pulse(time, 46.91, 48.16, 48.28, 48.74) + Pulse(time, 57.78, 58.34, 58.51, 59.36)
                    : Pulse(time, 3.75, 4.41, 4.71, 5.72);
                float suppress = room ? Pulse(time, 44.36, 44.393, 44.58, 44.61)
                    : Pulse(time, 28.48, 28.54, 29.42, 29.47);
                float phone = room ? Pulse(time, 48.78, 49.36, 52.64, 53.19) : 0f;
                for (int side = 0; side < arms.Length; side++)
                {
                    IntroHeroMotion.Limb arm = arms[side];
                    float sign = Mathf.Sign(model.InverseTransformPoint(arm.Upper.position).x);
                    Vector3 grip = face.position + model.right * (sign * .133f) + model.up * .016f -
                        model.forward * (forward * .043f);
                    float raise = side == 0 ? lift : lift * .67f;
                    Vector3 relaxed = arm.Upper.position + model.up * (room ? -.43f : -.31f) +
                        model.right * (sign * .075f) + model.forward * (forward * (room ? .045f : .155f));
                    Vector3 target = Vector3.Lerp(Vector3.Lerp(arm.End.position, relaxed, suppress), grip, raise);
                    float nearPhone = sign < 0f ? phone : 0f;
                    if (nearPhone > .001f)
                    {
                        float tap = Pulse(time, 49.76, 49.87, 49.91, 50.06) + Pulse(time, 51.07, 51.22, 51.28, 51.43) +
                            Pulse(time, 52.16, 52.31, 52.36, 52.48);
                        var besidePhone = new Vector3(10.937f + .024f * tap, .60f - .009f * tap, -.717f + .018f * tap);
                        target = Vector3.Lerp(target, besidePhone, nearPhone);
                    }
                    if (raise > .001f || suppress > .001f || nearPhone > .001f)
                    {
                        Vector3 elbow = model.right * (sign * .30f) - model.up + model.forward * (.22f * forward);
                        arm.PlaceHand(target, elbow, Vector3.Lerp(model.forward * forward, model.up, raise), 28f);
                    }
                }

                if (room)
                {
                    head.rotation = Quaternion.AngleAxis(20f * phone * forward, model.right) * head.rotation;
                    float recoil = Pulse(time, 69.65, 70.31, 70.5, 70.69);
                    float shout = Pulse(time, 70.43, 70.76, 71.51, 72.16);
                    spine.rotation = Quaternion.AngleAxis((10 * shout - 6 * recoil) * forward, model.right) * spine.rotation;
                    head.rotation = Quaternion.AngleAxis(-5 * shout * forward, model.right) * head.rotation;
                }
            });
        }

        private readonly struct TransformState
        {
            public readonly Transform Transform;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly Vector3 Scale;

            public TransformState(Transform target)
            {
                Transform = target;
                Position = target.localPosition;
                Rotation = target.localRotation;
                Scale = target.localScale;
            }

            public void Restore()
            {
                Transform.localPosition = Position;
                Transform.localRotation = Rotation;
                Transform.localScale = Scale;
            }
        }

        internal static void PatchRotations(AnimationClip pose, Transform target, Transform[] bones, AnimationClip motion,
            Transform motionTarget, (double from, double until)[] windows, Action<double> adjust)
        {
            var samples = new Dictionary<Transform, List<(double time, Quaternion rotation)>>();
            foreach (Transform bone in bones)
                samples[bone] = new List<(double, Quaternion)>();
            TransformState[] restore = Snapshot(motionTarget == null ? target : motionTarget);
            var rotationPaths = new HashSet<string>(AnimationUtility.GetCurveBindings(pose)
                .Where(binding => binding.type == typeof(Transform) &&
                    (binding.propertyName.StartsWith("m_LocalRotation.", StringComparison.Ordinal) ||
                    binding.propertyName.StartsWith("localEulerAngles", StringComparison.Ordinal)))
                .Select(binding => binding.path), StringComparer.Ordinal);
            var animationNodes = bones.Where(bone => rotationPaths.Contains(AnimationUtility.CalculateTransformPath(bone, target)))
                .ToHashSet();
            var restRotations = bones.ToDictionary(bone => bone, bone => bone.localRotation);
            try
            {
                foreach ((double from, double until) in windows)
                {
                    int steps = Mathf.CeilToInt((float)((until - from) * 30));
                    for (int i = 0; i <= steps; i++)
                    {
                        double time = from + (until - from) * i / steps;
                        if (motion != null)
                            motion.SampleAnimation(motionTarget.gameObject, (float)time);
                        pose.SampleAnimation(target.gameObject, (float)time);
                        RestoreUndrivenBones();
                        adjust(time);
                        foreach (Transform bone in bones)
                            samples[bone].Add((time, bone.localRotation));
                    }
                }
            }
            finally
            {
                Restore(restore);
            }

            var changed = new IntroTimelineAuthoring.Curves();
            foreach (Transform bone in bones)
            {
                string path = AnimationUtility.CalculateTransformPath(bone, target);
                AnimationCurve[] original = components.Select(component => AnimationUtility.GetEditorCurve(pose,
                    EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + component))).ToArray();
                var existing = original.Where(curve => curve != null).SelectMany(curve => curve.keys.Select(key => key.time))
                    .Distinct().Where(time => !windows.Any(window => time >= window.from && time <= window.until)).ToArray();
                Quaternion fallback = bone.localRotation;
                float[] values = { fallback.x, fallback.y, fallback.z, fallback.w };
                float Read(int i, float t) => original[i] == null ? values[i] : original[i].Evaluate(t);
                foreach (float time in existing)
                    samples[bone].Add((time, new Quaternion(Read(0, time), Read(1, time), Read(2, time), Read(3, time))));
                if (existing.Length == 0)
                {
                    samples[bone].Add((0, fallback));
                    samples[bone].Add((End, fallback));
                }
                changed.Rotations(path, samples[bone].OrderBy(key => key.time).ToArray());
            }
            AnimationUtility.SetEditorCurves(pose, changed.Bindings.Keys.ToArray(), changed.Bindings.Values.ToArray());
            EditorUtility.SetDirty(pose);

            void RestoreUndrivenBones()
            {
                foreach (Transform bone in bones)
                {
                    if (animationNodes.Contains(bone))
                        continue;
                    if (restRotations.TryGetValue(bone, out Quaternion value))
                        bone.localRotation = value;
                }
            }
        }

        private static readonly string[] components = { "x", "y", "z", "w" };

        private static TransformState[] Snapshot(Transform root) =>
            root.GetComponentsInChildren<Transform>(true).Select(item => new TransformState(item)).ToArray();

        private static void Restore(TransformState[] states)
        {
            foreach (TransformState state in states)
                state.Restore();
        }

        private static void AddHeldHeadphones(TimelineAsset asset, PlayableDirector director, GroupTrack group, string title,
            GameObject worn, Transform model, AnimationClip pose, Transform actor, AnimationClip motion,
            (double from, double until) active, double transfer)
        {
            TransformState[] snapshot = Snapshot(actor);
            GameObject held;
            try
            {
                motion.SampleAnimation(actor.gameObject, (float)transfer);
                pose.SampleAnimation(model.gameObject, (float)transfer);
                Transform wrist = Find(model, "Hand_R");
                held = Object.Instantiate(worn, wrist, true);
                held.transform.SetPositionAndRotation(worn.transform.position, worn.transform.rotation);
                held.name = title;
            }
            finally
            {
                Restore(snapshot);
            }
            held.SetActive(false);
            ActivationTrack track = asset.CreateTrack<ActivationTrack>(group, title);
            director.SetGenericBinding(track, held);
            Activation(asset, track, title, active);
        }

        private static bool MakeSmile(TimelineAsset asset, Transform actor, SkinnedMeshRenderer body)
        {
            if (body.sharedMesh.GetBlendShapeIndex(PhoneSmile) >= 0)
                return true;
            var bodySource = AssetDatabase.LoadAssetAtPath<GameObject>(YoungManHeroBuilder.PrefabPath).transform;
            Vector3 lips = bodySource.InverseTransformPoint(Find(bodySource, "Mouth Mount").position);
            float front = FaceSign(bodySource);
            Mesh source = body.sharedMesh;
            using var data = MeshUtility.AcquireReadOnlyMeshData(source);
            using var vertices = new NativeArray<Vector3>(source.vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            var changes = new Vector3[vertices.Length];
            int affected = 0;
            Matrix4x4 toActor = actor.worldToLocalMatrix * body.transform.localToWorldMatrix;
            Matrix4x4 toMesh = toActor.inverse;
            for (int i = 0; i < changes.Length; i++)
            {
                Vector3 p = toActor.MultiplyPoint3x4(vertices[i]) - lips;
                if (Mathf.Abs(p.x) > .066f || Mathf.Abs(p.y) > .038f || p.z * front < -.058f)
                    continue;
                float corner = Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - .027f) / .019f, 2)) *
                    Mathf.Exp(-Mathf.Pow(p.y / .021f, 2)) * Mathf.SmoothStep(0f, 1f, (p.z * front + .058f) / .045f);
                if (corner <= .014f)
                    continue;
                var shift = new Vector3(Mathf.Sign(p.x) * .007f, .014f, -.002f * front) * corner;
                changes[i] = toMesh.MultiplyVector(shift);
                affected++;
            }
            if (affected < 10)
            {
                Debug.LogWarning("Phone photograph smile could not be centered on Adam's mouth.", body);
                return false;
            }
            Mesh altered = Object.Instantiate(source);
            altered.name = "Adam · phone photograph expression";
            altered.AddBlendShapeFrame(PhoneSmile, 100f, changes, new Vector3[changes.Length], null);
            AssetDatabase.AddObjectToAsset(altered, asset);
            body.sharedMesh = altered;
            body.SetBlendShapeWeight(altered.GetBlendShapeIndex(PhoneSmile), 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            EditorUtility.SetDirty(body);
            return true;
        }

        private static float FaceSign(Transform model) =>
            Mathf.Sign(model.InverseTransformDirection(Find(model, "Mouth Mount").position - Find(model, "Head Mount").position).z);

        private static Transform Find(Transform parent, string name) =>
            parent.GetComponentsInChildren<Transform>(true).Single(item => item.name == name);

        private static SkinnedMeshRenderer Body(Transform model) =>
            model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(item => item.name == "Body");

        private static Animator AnimatorBinding(PlayableDirector director, TrackAsset track) =>
            (Animator)director.GetGenericBinding(track);

        private static void Shape(AnimationClip clip, Transform animator, SkinnedMeshRenderer mesh, string suffix, AnimationCurve curve)
        {
            string property = Enumerable.Range(0, mesh.sharedMesh.blendShapeCount).Select(mesh.sharedMesh.GetBlendShapeName)
                .Single(name => name == suffix || name.EndsWith("." + suffix, StringComparison.Ordinal));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(mesh.transform, animator), typeof(SkinnedMeshRenderer),
                "blendShape." + property), curve);
            EditorUtility.SetDirty(clip);
        }

        private static void WriteCurve(AnimationClip clip, Transform animator, Transform bone, string property, AnimationCurve curve)
        {
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(bone, animator), typeof(Transform), property), curve);
            EditorUtility.SetDirty(clip);
        }

        private static AnimationCurve VoiceCurve((double from, double until)[] phrases, float scale, float[] cadence = null)
        {
            var keys = new List<Keyframe> { new(0, 0), new((float)End, 0) };
            cadence ??= new[] { .77f, .16f, .95f, .43f, .72f, .23f };
            foreach ((double from, double until) in phrases)
            {
                keys.Add(new Keyframe((float)from, 0));
                int sampleCount = Math.Max(1, (int)Math.Round((until - from) * 9.5));
                for (int sample = 1; sample < sampleCount; sample++)
                    keys.Add(new Keyframe((float)(from + (until - from) * sample / sampleCount), cadence[sample % cadence.Length] * scale));
                keys.Add(new Keyframe((float)until, 0));
            }
            return Linear(keys);
        }

        private static void AddPulse(AnimationCurve curve, double start, double high, double hold, double end, float amount)
        {
            var points = new[] { (start, 0), (high, amount), (hold, amount), (end, 0) };
            foreach ((double time, float value) in points)
                curve.AddKey((float)time, value);
        }

        private static AnimationCurve KeyCurve(params (double time, float value)[] points) =>
            IntroTimelineAuthoring.Curves.Spline(points, true);

        private static AnimationCurve Linear(IEnumerable<Keyframe> points)
        {
            var curve = new AnimationCurve(points.OrderBy(key => key.time).ToArray());
            for (int i = 0; i < curve.length; ++i)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            return curve;
        }

        private static AnimationClip Animation(Dictionary<string, TrackAsset> tracks, string name) =>
            ((AnimationPlayableAsset)tracks[name].GetClips().Single().asset).clip;

        private static AnimationClip Retimed(Dictionary<string, TrackAsset> tracks, string trackName, string title,
            (double oldTime, double newTime)[] map)
        {
            AnimationClip clip = Animation(tracks, trackName);
            Remap(clip, _ => map);
            FitTrack(tracks[trackName], title);
            return clip;
        }

        private static void Remap(AnimationClip clip,
            Func<EditorCurveBinding, (double oldTime, double newTime)[]> timing)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip);
            var curves = new AnimationCurve[bindings.Length];
            for (int i = 0; i < bindings.Length; i++)
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, bindings[i]);
                (double oldTime, double newTime)[] map = timing(bindings[i]);
                if (map == null)
                {
                    curves[i] = new AnimationCurve(new Keyframe(0, curve.Evaluate(0)), new Keyframe((float)End, curve.Evaluate(0)));
                    continue;
                }
                Keyframe[] original = curve.keys;
                var samples = new SortedSet<float>(original.Select(key => key.time).Concat(map.Select(key => (float)key.oldTime)));
                if (original.Length <= 35 && bindings[i].type == typeof(Transform) &&
                    (bindings[i].propertyName.StartsWith("m_LocalPosition.", StringComparison.Ordinal) ||
                    bindings[i].propertyName.StartsWith("localEulerAngles", StringComparison.Ordinal)))
                {
                    // The foot contacts were baked against the source scene's eased root path. Keep that
                    // spatial curve at frame resolution while changing the pace between its waypoints.
                    for (int j = 1; j < original.Length; j++)
                    {
                        Keyframe a = original[j - 1], b = original[j];
                        if (Mathf.Approximately(a.value, b.value) && Mathf.Approximately(a.outTangent, 0) &&
                            Mathf.Approximately(b.inTangent, 0))
                            continue;
                        int frames = Mathf.CeilToInt((b.time - a.time) * 30f);
                        for (int frame = 1; frame < frames; frame++)
                            samples.Add(Mathf.Lerp(a.time, b.time, frame / (float)frames));
                    }
                }
                // Include source endpoints and every time-map boundary so a change of playback speed does not skip a pose.
                curves[i] = Linear(samples.Select(time => new Keyframe(Map(time, map), curve.Evaluate(time))));
            }
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            EditorUtility.SetDirty(clip);
        }

        private static float Map(float seconds, (double oldTime, double newTime)[] map)
        {
            for (int i = 1; i < map.Length; i++)
            {
                if (seconds > map[i].oldTime)
                    continue;
                var t = (seconds - map[i - 1].oldTime) / (map[i].oldTime - map[i - 1].oldTime);
                return (float)(map[i - 1].newTime + (map[i].newTime - map[i - 1].newTime) * t);
            }
            return (float)map[^1].newTime;
        }

        private static void FitTrack(TrackAsset track, string title)
        {
            TimelineClip clip = track.GetClips().Single();
            clip.start = clip.clipIn = 0;
            clip.timeScale = 1;
            clip.duration = End;
            clip.displayName = title;
            EditorUtility.SetDirty(track);
        }

        private static void Activation(TimelineAsset timeline, ActivationTrack track, string title,
            params (double from, double until)[] sections)
        {
            foreach (TimelineClip clip in track.GetClips().ToArray())
                timeline.DeleteClip(clip);
            for (int i = 0; i < sections.Length; i++)
            {
                TimelineClip clip = track.CreateDefaultClip();
                clip.start = sections[i].from;
                clip.duration = sections[i].until - sections[i].from;
                clip.displayName = title;
            }
            track.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
            EditorUtility.SetDirty(track);
        }

        private static void Hide(PlayableDirector director, Dictionary<string, TrackAsset> tracks, string name)
        {
            TrackAsset track = tracks[name];
            if (director.GetGenericBinding(track) is GameObject item)
                item.SetActive(false);
            director.ClearGenericBinding(track);
            track.muted = true;
            EditorUtility.SetDirty(track);
        }

        internal static float Pulse(double time, double start, double high, double hold, double end)
        {
            float Fade(double from, double to) => Mathf.SmoothStep(0, 1, (float)((time - from) / (to - from)));
            return Fade(start, high) * (1f - Fade(hold, end));
        }
    }
}
