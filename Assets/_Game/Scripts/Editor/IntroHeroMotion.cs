using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class IntroHeroMotion
    {
        internal sealed class Limb
        {
            public readonly Transform Upper;
            public readonly Transform Joint;
            public readonly Transform End;
            private readonly float upperLength;
            private readonly float lowerLength;
            private readonly float minimumDistance;
            private readonly float maximumDistance;
            private readonly Quaternion upperOffset;
            private readonly Quaternion lowerOffset;
            private readonly Quaternion endRest;
            private readonly Vector3 endAxis;

            public Limb(Transform upper, Transform middle, Transform end, float maximumBend)
            {
                Upper = upper;
                Joint = middle;
                End = end;
                Vector3 first = middle.position - upper.position;
                Vector3 second = end.position - middle.position;
                upperLength = first.magnitude;
                lowerLength = second.magnitude;
                minimumDistance = Reach(maximumBend);
                maximumDistance = Reach(4f);
                Vector3 normal = Vector3.Cross(first, second).normalized;
                if (normal.sqrMagnitude < .01f)
                    normal = Vector3.ProjectOnPlane(upper.right, first).normalized;
                upperOffset = Quaternion.Inverse(Quaternion.LookRotation(first, normal)) * upper.rotation;
                lowerOffset = Quaternion.Inverse(Quaternion.LookRotation(second, normal)) * middle.rotation;
                endRest = end.localRotation;
                endAxis = end.childCount == 0 ? Vector3.up : end.GetChild(0).localPosition.normalized;
                if (endAxis == Vector3.zero)
                    endAxis = Vector3.up;
            }

            private float Reach(float bend) => Mathf.Sqrt(upperLength * upperLength + lowerLength * lowerLength +
                2f * upperLength * lowerLength * Mathf.Cos(bend * Mathf.Deg2Rad));

            public void Place(Vector3 target, Vector3 bendDirection, Quaternion endpointRotation)
            {
                Solve(target, bendDirection);
                End.rotation = endpointRotation;
            }

            public void PlaceHand(Vector3 target, Vector3 bendDirection, Vector3 fingers, float wristRange)
            {
                Solve(target, bendDirection);
                End.localRotation = endRest;
                Quaternion rotation = Quaternion.FromToRotation(End.TransformDirection(endAxis), fingers) * End.rotation;
                End.rotation = Quaternion.RotateTowards(End.rotation, rotation, wristRange);
            }

            private void Solve(Vector3 target, Vector3 bendDirection)
            {
                Vector3 direction = target - Upper.position;
                float distance = direction.magnitude;
                direction = distance > .001f ? direction / distance : Vector3.down;
                distance = Mathf.Clamp(distance, minimumDistance, maximumDistance);
                Vector3 pole = Vector3.ProjectOnPlane(bendDirection, direction).normalized;
                if (pole.sqrMagnitude < .01f)
                {
                    Vector3 perpendicular = Mathf.Abs(direction.y) < .9f ? Vector3.up : Vector3.forward;
                    pole = Vector3.ProjectOnPlane(perpendicular, direction).normalized;
                }

                float height = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
                float offset = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - height * height));
                Vector3 first = direction * height + pole * offset;
                Vector3 second = direction * distance - first;
                Vector3 normal = Vector3.Cross(first, second).normalized;
                Upper.rotation = Quaternion.LookRotation(first, normal) * upperOffset;
                Joint.rotation = Quaternion.LookRotation(second, normal) * lowerOffset;
            }
        }

        private readonly struct Step
        {
            public readonly double Lift;
            public readonly double Land;
            public readonly double Contact;
            public readonly float Stance;
            public readonly float Height;

            public Step(double from, double until, double contact, float stance = 0f, float height = .052f)
            {
                Lift = from;
                Land = until;
                Contact = contact;
                Stance = stance;
                Height = height;
            }
        }

        public static void Dining(Curves curves, Transform model, float forward,
            Func<double, (Vector3 position, float yaw)> route)
        {
            var rig = new Rig(model, forward, route);
            rig.Bake(curves, new[] { (51.8, 54.5), (58.2, 60.8), (72.55, 77.0) }, time =>
            {
                float seated = 1f - Fade(time, 73.78, 74.80);
                rig.SetTorso(.055f * seated, 7f * seated + 12f * Pulse(time, 73.25, 73.78, 74.12, 74.90));
                rig.Feet(time, 0, .34f,
                    new Step(72.83, 73.14, 73.29, .20f, .039f),
                    new Step(73.43, 73.76, 73.78, .32f, .040f),
                    new Step(74.10, 74.63, 74.80, .075f),
                    new Step(75.30, 75.79, 76.28));
                rig.Feet(time, 1, .34f,
                    new Step(73.12, 73.48, 73.62, .29f, .042f),
                    new Step(73.76, 74.08, 74.14, .22f, .041f),
                    new Step(74.66, 75.19, 75.32, .03f),
                    new Step(75.83, 76.28, 76.8));

                float necklace = Pulse(time, 58.25, 59.23, 59.52, 60.61);
                for (int side = 0; side < 2; side++)
                {
                    Vector3 lap = rig.Lap(side);
                    Vector3 raised = rig.Point(rig.Side(side) * .103f, 1.28f, .128f);
                    float gesture = side == 0 ? .19f * necklace : necklace;
                    if (side == 1)
                        lap += rig.Up * (.042f * Pulse(time, 51.93, 52.38, 52.8, 53.94));
                    Vector3 target = Vector3.Lerp(rig.CalmWrist(side), Vector3.Lerp(lap, raised, gesture), seated);
                    rig.Hand(side, target, Vector3.Lerp(rig.Forward + rig.Up * .14f, rig.Up + rig.Forward * .24f, gesture));
                }
            });
        }

        public static void Bedroom(Curves curves, Transform model, float forward,
            Func<double, (Vector3 position, float yaw)> route)
        {
            var rig = new Rig(model, forward, route);
            rig.Bake(curves, new[] { (101.0, 109.65), (136.9, 141.23) }, time =>
            {
                float seated = Fade(time, 108.27, 109.60) * (1f - Fade(time, 137.0, 139.44));
                rig.SetTorso(.038f * seated, 7f * seated +
                    12f * Pulse(time, 108.25, 108.65, 109.04, 109.62) +
                    12f * Pulse(time, 137.0, 137.62, 138.02, 139.43));
                rig.Feet(time, 0, 0,
                    new Step(101.02, 101.34, 101.46, .06f),
                    new Step(101.99, 102.33, 102.4, .005f),
                    new Step(103.02, 103.36, 103.52),
                    new Step(106.34, 106.78, 106.91, .095f),
                    new Step(107.27, 107.73, 107.88, .065f),
                    new Step(108.02, 108.30, 108.25),
                    new Step(139.57, 140.02, 140.40), new Step(140.52, 141.08, 141.10));
                rig.Feet(time, 1, 0,
                    new Step(101.32, 101.67, 101.75),
                    new Step(102.32, 102.69, 102.78),
                    new Step(103.24, 103.58, 103.53),
                    new Step(106.77, 107.23, 107.36, .095f),
                    new Step(107.72, 108.19, 108.25),
                    new Step(140.05, 140.60, 141.10));

                for (int side = 0; side < 2; side++)
                {
                    float handSide = rig.Side(side);
                    bool adjustsCup = handSide > 0;
                    float phones = adjustsCup ? Pulse(time, 104.0, 104.92, 105.59, 106.33)
                        : .23f * Pulse(time, 104.26, 105.06, 105.31, 106.2);
                    float press = adjustsCup ? Pulse(time, 101.35, 101.75, 101.89, 102.17) : 0f;
                    Vector3 door = IntroBlocking.DoorGrip(time);
                    Vector3 ear = rig.Point(handSide * .188f, 1.46f, .163f);
                    Vector3 rest = Vector3.Lerp(rig.CalmWrist(side), rig.Lap(side), seated);
                    Vector3 goal = Vector3.Lerp(Vector3.Lerp(rest, door, press), ear, phones);
                    Vector3 fingers = Vector3.Lerp(-rig.Up, rig.Forward, seated);
                    fingers = Vector3.Lerp(fingers, rig.Forward + rig.Up * .13f, press);
                    fingers = Vector3.Lerp(fingers, rig.Up - rig.Forward * .48f, phones);
                    rig.Hand(side, goal, fingers, phones);
                }
            });
        }

        private static float Fade(double time, double from, double until) =>
            Mathf.SmoothStep(0f, 1f, (float)((time - from) / (until - from)));

        private static float Pulse(double time, double from, double peak, double release, double until) =>
            Fade(time, from, peak) * (1f - Fade(time, release, until));

        private sealed class Rig
        {
            private readonly Transform model;
            private readonly Transform frame;
            private readonly Transform pelvis;
            private readonly Transform spine;
            private readonly Func<double, (Vector3 position, float yaw)> route;
            private readonly Limb[] arms;
            private readonly Limb[] legs;
            private readonly Vector3[] handRest;
            private readonly Vector3[] footRest;
            private readonly Quaternion[] footOrientation;
            private readonly Transform[] bones;
            private readonly Quaternion[] rotations;
            private readonly Vector3 pelvisPosition;
            private readonly float scale;
            private readonly float forward;

            public Vector3 Up => model.up;
            public Vector3 Forward => model.forward * forward;

            public Rig(Transform model, float forward, Func<double, (Vector3 position, float yaw)> route)
            {
                this.model = model;
                this.forward = forward;
                this.route = route;
                frame = model.parent;
                scale = model.localScale.x;
                var transforms = model.GetComponentsInChildren<Transform>(true);
                pelvis = Bone("Pelvis");
                spine = Bone("Spine");
                arms = new[] { MakeLimb("UpperArm", "Forearm", "Hand", "R", 125f), MakeLimb("UpperArm", "Forearm", "Hand", "L", 125f) };
                legs = new[] { MakeLimb("Thigh", "Shin", "Foot", "R", 111f), MakeLimb("Thigh", "Shin", "Foot", "L", 111f) };
                handRest = Array.ConvertAll(arms, limb => model.InverseTransformPoint(limb.End.position));
                footRest = Array.ConvertAll(legs, limb => model.InverseTransformPoint(limb.End.position));
                footOrientation = Array.ConvertAll(legs, limb => Quaternion.Inverse(model.rotation) * limb.End.rotation);
                bones = new[] { spine }.Concat(arms.Concat(legs).SelectMany(limb => new[] { limb.Upper, limb.Joint, limb.End })).ToArray();
                rotations = Array.ConvertAll(bones, bone => bone.localRotation);
                pelvisPosition = pelvis.localPosition;

                Transform Bone(string name) => transforms.Single(bone => bone.name == name);
                Limb MakeLimb(string first, string middle, string last, string side, float maxBend) =>
                    new(Bone($"{first}_{side}"), Bone($"{middle}_{side}"), Bone($"{last}_{side}"), maxBend);
            }

            public void SetTorso(float lift, float lean)
            {
                pelvis.localPosition = pelvisPosition + pelvis.parent.InverseTransformVector(model.up * lift);
                spine.rotation = Quaternion.AngleAxis(lean * forward, model.right) * spine.rotation;
            }

            public Vector3 Point(float x, float y, float z) => model.TransformPoint(new Vector3(x, y, z * forward));

            public Vector3 CalmWrist(int side)
            {
                Vector3 neutral = handRest[side];
                neutral.z += .025f * forward;
                return model.TransformPoint(neutral);
            }

            public Vector3 Lap(int side)
            {
                Limb leg = legs[side];
                return Vector3.Lerp(leg.Upper.position, leg.Joint.position, .69f) + Up * .096f +
                    model.right * (Side(side) * .022f);
            }

            public void Hand(int side, Vector3 target, Vector3 fingers, float headsetReach = 0f)
            {
                Vector3 elbow = model.right * (Side(side) * Mathf.Lerp(.67f, .17f, headsetReach)) -
                    Up * .85f + Forward * Mathf.Lerp(-.25f, .16f, headsetReach);
                arms[side].PlaceHand(target, elbow, fingers, Mathf.Lerp(19f, 33f, headsetReach));
            }

            public float Side(int side) => Mathf.Sign(handRest[side].x);

            public void Feet(double time, int side, float sittingStance, params Step[] steps)
            {
                (Vector3 Position, Quaternion Rotation) target = Plant(0, side, sittingStance);
                foreach (Step step in steps)
                {
                    if (time < step.Lift)
                        break;

                    var next = Plant(step.Contact, side, step.Stance);
                    if (time < step.Land)
                    {
                        float lift = (float)((time - step.Lift) / (step.Land - step.Lift));
                        float flight = Mathf.Sin(lift * Mathf.PI);
                        float transition = Mathf.SmoothStep(0f, 1f, lift);
                        target = (Vector3.Lerp(target.Position, next.Position, transition) + Up * (step.Height * flight * flight),
                            Quaternion.Slerp(target.Rotation, next.Rotation, transition));
                        break;
                    }

                    target = next;
                }

                float spread = sittingStance > .1f ? -.10f : .14f;
                Vector3 knee = Forward + model.right * (spread * Side(side));
                legs[side].Place(target.Position, knee, target.Rotation);
            }

            private (Vector3 Position, Quaternion Rotation) Plant(double time, int side, float stance)
            {
                var (position, yaw) = route(time);
                Quaternion facing = Quaternion.Euler(0, yaw, 0);
                Vector3 offset = footRest[side] * scale + Vector3.forward * (stance * forward);
                if (stance > .05f)
                    offset.x -= .043f * Mathf.Sign(offset.x);
                Vector3 ground = new(position.x, 0, position.z);
                return (frame.parent.TransformPoint(ground + facing * offset), frame.parent.rotation * facing * footOrientation[side]);
            }

            public void Bake(Curves curves, (double from, double until)[] spans, Action<double> pose)
            {
                var times = new SortedSet<double> { 0, IntroSequenceBuilder.Runtime };
                foreach (var (from, until) in spans)
                {
                    int count = Mathf.CeilToInt((float)((until - from) * 30));
                    for (int i = 0; i <= count; i++)
                        times.Add(from + (until - from) * i / count);
                }
                var samples = Array.ConvertAll(bones, _ => new List<(double, Quaternion)>(times.Count));
                var pelvisSamples = new List<(double, Vector3)>(times.Count);
                Vector3 oldPosition = frame.localPosition;
                Quaternion oldRotation = frame.localRotation;
                try
                {
                    foreach (double time in times)
                    {
                        Restore();
                        var (position, yaw) = route(time);
                        frame.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
                        pose(time);
                        pelvisSamples.Add((time, pelvis.localPosition));
                        for (int i = 0; i < bones.Length; i++)
                            samples[i].Add((time, bones[i].localRotation));
                    }
                }
                finally
                {
                    Restore();
                    frame.SetLocalPositionAndRotation(oldPosition, oldRotation);
                }

                curves.Positions(AnimationUtility.CalculateTransformPath(pelvis, model), pelvisSamples.ToArray());
                for (int i = 0; i < bones.Length; i++)
                    curves.Rotations(AnimationUtility.CalculateTransformPath(bones[i], model), samples[i].ToArray());
            }

            private void Restore()
            {
                pelvis.localPosition = pelvisPosition;
                for (int i = 0; i < bones.Length; i++)
                    bones[i].localRotation = rotations[i];
            }
        }
    }
}
