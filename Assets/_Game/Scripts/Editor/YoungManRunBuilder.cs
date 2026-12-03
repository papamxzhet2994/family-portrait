using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class YoungManRunBuilder
    {
        private const string AnimationFolder = InitialPrototypeBuilder.Root + "/Art/Animations/YoungMan/";
        private const float Speed = 3.6f;
        private const float PlayerScale = 1.75f / 1.80f;
        private const int Frames = 86;
        private const float FrameRate = 120f;
        private const float CycleLength = Frames / FrameRate;
        private const float Support = .34f;
        private const float Landing = .397f;
        private const float SoleClearance = .003f;
        private const float TravelPerCycle = Speed * CycleLength / PlayerScale;

        public static void Bake()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(YoungManHeroBuilder.PrefabPath);
            GameObject actor = UnityEngine.Object.Instantiate(prefab);
            var clip = new AnimationClip { name = "Run", frameRate = FrameRate };
            try
            {
                var rig = new Runner(actor.transform);
                rig.Bake(clip);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                settings.startTime = 0f;
                settings.stopTime = CycleLength;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                var current = LoadClip("Run");
                EditorUtility.CopySerialized(clip, current);
                EditorUtility.SetDirty(current);
                AssetDatabase.SaveAssetIfDirty(current);
                Debug.Log($"Young Man run: {CycleLength:F3}s, {Speed * CycleLength * .5f:F3}m per step.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        private static AnimationClip LoadClip(string name) =>
            AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimationFolder + name + ".anim");

        private sealed class Runner
        {
            private readonly Transform model;
            private readonly Transform pelvis;
            private readonly Transform spine;
            private readonly Transform chest;
            private readonly Transform neck;
            private readonly Transform head;
            private readonly IntroHeroMotion.Limb[] arms;
            private readonly RunningFoot[] feet;
            private readonly Transform[] joints;
            private readonly Quaternion[] restRotations;
            private readonly Vector3 restPelvis;
            private readonly Vector3 forward;
            private readonly float startPhase;

            public Runner(Transform model)
            {
                this.model = model;
                var bones = model.GetComponentsInChildren<Transform>(true).ToLookup(bone => bone.name);
                Transform Bone(string name) => bones[name].Single();
                pelvis = Bone("Pelvis");
                spine = Bone("Spine");
                chest = Bone("Chest");
                neck = Bone("Neck");
                head = Bone("Head");
                var direction = model.InverseTransformDirection(Bone("Face Mount").position - Bone("Head Mount").position);
                forward = model.forward * Mathf.Sign(direction.z);
                LoadClip("Idle").SampleAnimation(model.gameObject, 0f);

                string[] sides = { "L", "R" };
                feet = sides.Select(side =>
                {
                    var thigh = Bone("Thigh_" + side);
                    var shin = Bone("Shin_" + side);
                    var foot = Bone("Foot_" + side);
                    return new RunningFoot(new IntroHeroMotion.Limb(thigh, shin, foot, 108f), model,
                        Sole(model, foot), (shin.position - thigh.position).magnitude + (foot.position - shin.position).magnitude);
                }).ToArray();
                arms = sides.Select(side => new IntroHeroMotion.Limb(Bone("UpperArm_" + side),
                    Bone("Forearm_" + side), Bone("Hand_" + side), 112f)).ToArray();
                joints = new[] { pelvis, spine, chest, neck, head }.Concat(
                    feet.Select(foot => foot.Leg).Concat(arms).SelectMany(limb => new[] { limb.Upper, limb.Joint, limb.End })
                ).ToArray();
                restRotations = Array.ConvertAll(joints, bone => bone.localRotation);
                restPelvis = pelvis.localPosition;

                startPhase = AlignToWalk();
                LoadClip("Idle").SampleAnimation(model.gameObject, 0f);
            }

            public void Bake(AnimationClip clip)
            {
                var rotations = Array.ConvertAll(joints, _ => new (double time, Quaternion rotation)[Frames + 1]);
                var positions = new (double time, Vector3 position)[Frames + 1];
                for (int frame = 0; frame <= Frames; ++frame)
                {
                    float time = frame / FrameRate;
                    Pose(Mathf.Repeat(startPhase + (frame == Frames ? 0f : time / CycleLength), 1f));
                    positions[frame] = (time, pelvis.localPosition);
                    for (int joint = 0; joint < joints.Length; ++joint)
                        rotations[joint][frame] = (time, joints[joint].localRotation);
                }

                var curves = new Curves();
                curves.Positions(Path(pelvis), positions);
                for (int joint = 0; joint < joints.Length; ++joint)
                    curves.Rotations(Path(joints[joint]), rotations[joint]);
                AnimationUtility.SetEditorCurves(clip, curves.Bindings.Keys.ToArray(), curves.Bindings.Values.ToArray());
            }

            private void Pose(float phase)
            {
                for (int joint = 0; joint < joints.Length; ++joint)
                    joints[joint].localRotation = restRotations[joint];
                float swing = Mathf.Cos(phase * Mathf.PI * 2f);
                float step = Mathf.Repeat(phase * 2f, 1f);
                float down = step < .27f ? Mathf.Lerp(.096f, .117f, Drive(step / .27f)) :
                    step < .85f ? Mathf.Lerp(.117f, .056f, Drive((step - .27f) / .58f)) :
                    Mathf.Lerp(.056f, .096f, Drive((step - .85f) / .15f));
                pelvis.localPosition = restPelvis + pelvis.parent.InverseTransformVector(-model.up * down + model.right * (.012f * swing));
                pelvis.rotation = Quaternion.AngleAxis(3.2f * swing, model.up) *
                    Quaternion.AngleAxis(-1.8f * swing, forward) * pelvis.rotation;
                Lean(spine, 9.5f + 2f * Mathf.Cos(step * Mathf.PI * 2f));
                chest.rotation = Quaternion.AngleAxis(-6.2f * swing, model.up) * chest.rotation;
                Lean(neck, -4.5f);
                Lean(head, -2f);

                float leftPhase = phase;
                float rightPhase = Mathf.Repeat(phase + .5f, 1f);
                var left = feet[0].Target(leftPhase, model, forward);
                var right = feet[1].Target(rightPhase, model, forward);

                // Allow the hips to settle enough to reach both contacts. The base controller owns translation.
                Vector3 up = model.up;
                float clearance = Mathf.Min(0f, Mathf.Min(
                    feet[0].HipClearance(left.position, up), feet[1].HipClearance(right.position, up)));
                pelvis.position += up * clearance;
                PlaceLeg(feet[0], left);
                PlaceLeg(feet[1], right);

                for (int i = 0; i < arms.Length; ++i)
                {
                    var limb = arms[i];
                    float side = Mathf.Sign(model.InverseTransformPoint(limb.Upper.position).x);
                    float drive = .5f - .5f * Mathf.Cos((phase + .5f * i + .052f) * Mathf.PI * 2f);
                    Vector3 target = limb.Upper.position + model.right * side * .045f +
                        forward * Mathf.Lerp(-.208f, .307f, drive) + up * Mathf.Lerp(-.375f, -.224f, drive);
                    Vector3 elbow = -up - forward * .51f + model.right * side * .25f;
                    limb.PlaceHand(target, elbow, forward - up * Mathf.Lerp(.8f, .13f, drive), 21f);
                }
            }

            private void PlaceLeg(RunningFoot foot, (Vector3 position, Quaternion rotation) target)
            {
                float side = Mathf.Sign(foot.Lateral);
                foot.Leg.Place(target.position, forward + model.right * side * .1f, target.rotation);
            }

            private void Lean(Transform bone, float degrees) =>
                bone.rotation = Quaternion.AngleAxis(degrees * Vector3.Dot(model.forward, forward), model.right) * bone.rotation;

            private string Path(Transform bone) => AnimationUtility.CalculateTransformPath(bone, model);

            private float AlignToWalk()
            {
                const int samples = 32;
                var walk = LoadClip("Walk");
                var leadingFoot = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    walk.SampleAnimation(model.gameObject, walk.length * i / samples);
                    leadingFoot[i] = Vector3.Dot(feet[0].Leg.End.position - feet[1].Leg.End.position, forward);
                }

                int offset = 0;
                float best = float.NegativeInfinity;
                for (int candidate = 0; candidate < samples; ++candidate)
                {
                    float score = 0;
                    for (int i = 0; i < samples; ++i)
                    {
                        float phase = Mathf.Repeat((float)(i + candidate) / samples, 1f);
                        score += leadingFoot[i] * (FootTravel(phase) - FootTravel(Mathf.Repeat(phase + .5f, 1f)));
                    }
                    if (score > best)
                    {
                        best = score;
                        offset = candidate;
                    }
                }
                return (float)offset / samples;
            }
        }

        private sealed class RunningFoot
        {
            public readonly IntroHeroMotion.Limb Leg;
            public readonly float Lateral;
            private readonly Quaternion restRotation;
            private readonly Vector3[] sole;
            private readonly float reach;

            public RunningFoot(IntroHeroMotion.Limb leg, Transform model, Vector3[] sole, float reach)
            {
                Leg = leg;
                Lateral = model.InverseTransformPoint(leg.End.position).x * .91f;
                restRotation = Quaternion.Inverse(model.rotation) * leg.End.rotation;
                this.sole = sole;
                this.reach = reach;
            }

            public (Vector3 position, Quaternion rotation) Target(float phase, Transform model, Vector3 forward)
            {
                float airborne = Mathf.InverseLerp(Support, 1f, phase);
                float contact = Mathf.Clamp01(phase / Support);
                float pitch = phase <= Support
                    ? -6f * (1f - Drive(contact / .22f)) + 27f * Drive((contact - .64f) / .36f)
                    : Mathf.Lerp(27f, -6f, Drive(airborne));
                Quaternion rotation = Quaternion.AngleAxis(pitch * Vector3.Dot(model.forward, forward), model.right) *
                    model.rotation * restRotation;
                float floor = sole.Min(point => Vector3.Dot(rotation * point, model.up));
                float lift = phase <= Support ? 0f : .261f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * airborne)), 1.55f) *
                    (1f + .27f * Mathf.Cos(Mathf.PI * airborne));
                Vector3 target = model.position + model.right * Lateral + forward * FootTravel(phase) +
                    model.up * (-floor + lift + SoleClearance);
                return (target, rotation);
            }

            public float HipClearance(Vector3 target, Vector3 up)
            {
                Vector3 hipFromTarget = Leg.Upper.position - target;
                float flat = Vector3.ProjectOnPlane(hipFromTarget, up).sqrMagnitude;
                float verticalReach = Mathf.Sqrt(Mathf.Max(0f, (reach - .006f) * (reach - .006f) - flat));
                return verticalReach - Vector3.Dot(hipFromTarget, up);
            }
        }

        private static Vector3[] Sole(Transform model, Transform ankle)
        {
            var body = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(mesh => mesh.name == "Body");
            var sampled = new Mesh();
            try
            {
                body.BakeMesh(sampled);
                float side = Mathf.Sign(model.InverseTransformPoint(ankle.position).x);
                return sampled.vertices.Select(body.transform.TransformPoint)
                    .Where(world =>
                    {
                        Vector3 local = model.InverseTransformPoint(world);
                        return side * local.x > .035f && local.y < .057f;
                    })
                    .Select(ankle.InverseTransformPoint).ToArray();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sampled);
            }
        }

        private static float FootTravel(float phase)
        {
            if (phase <= Support)
                return Landing - TravelPerCycle * phase;

            // Matching tangents in the last stretch preserve the rearward velocity at touchdown.
            float t = Mathf.InverseLerp(Support, 1f, phase);
            float start = Landing - TravelPerCycle * Support;
            float tangent = -TravelPerCycle * (1f - Support);
            return Mathf.LerpUnclamped(start, Landing, Drive(t)) + tangent * t * (1f - t) * (1f - 2f * t);
        }

        private static float Drive(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
