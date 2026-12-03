using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;

namespace FamilyPortrait.Editor
{
    internal static class IntroFamilyMotion
    {
        private readonly struct Mark
        {
            public readonly double Time;
            public readonly Vector3 Point;
            public readonly float Yaw;

            public Mark(double time, float x, float z, float yaw)
            {
                Time = time;
                Point = new Vector3(x, -.016f, z);
                Yaw = yaw;
            }
        }

        private readonly struct ChairSlide
        {
            public readonly Vector2 Seat;
            public readonly Vector2 End;
            public readonly double Begin, Finish;

            public ChairSlide(float x, float z, float endX, float endZ, double begin, double finish)
            {
                Seat = new Vector2(x, z);
                End = new Vector2(endX, endZ);
                Begin = begin;
                Finish = finish;
            }

            public Vector3 Offset => new(End.x - Seat.x, 0, End.y - Seat.y);
        }

        private readonly struct Foot
        {
            public readonly Vector3 Position;
            public readonly float Yaw;

            public Foot(Vector3 position, float yaw)
            {
                Position = position;
                Yaw = yaw;
            }

            public static Foot Move(Foot from, Foot to, float t, float height)
            {
                var p = Vector3.Lerp(from.Position, to.Position, Ease(t));
                p.y += height * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                return new Foot(p, Mathf.LerpAngle(from.Yaw, to.Yaw, Ease(t)));
            }
        }

        private readonly struct Step
        {
            public readonly double Begin, End;
            public readonly Foot Destination;

            public Step(double begin, double end, Foot destination)
            {
                Begin = begin;
                End = end;
                Destination = destination;
            }
        }

        public static void Stage(IntroTimelineAuthoring edit, CinematicApartment set) => Stage(edit, set.Dining, set.Cast);

        public static void Stage(IntroTimelineAuthoring edit, Transform dining, Transform cast)
        {
            edit.Section("Движение · семья");
            ChairSlide hero = new(-.42f, 1.84f, -.42f, 2.81f, 72.8, 73.78);
            ChairSlide mother = new(.56f, 1.84f, .56f, 2.81f, 65.85, 66.87);
            ChairSlide father = new(1.54f, 1.84f, 1.54f, 2.81f, 66.81, 67.85);
            ChairSlide aunt = new(2.46f, .60f, 3.08f, .60f, 65.02, 65.93);
            ChairSlide uncle = new(1.45f, -.55f, 1.45f, -1.26f, 67.0, 68.0);
            AnimateChairs(edit, dining, hero, mother, father, aunt, uncle);

            StageActor(edit, cast, "Mother", mother, -6f,
                new[] { new Mark(67.88, .55f, 2.30f, -7), new Mark(68.95, .15f, 2.40f, 62),
                    new Mark(70.68, -.76f, 2.44f, 94), new Mark(71.64, -1.05f, 2.43f, 0) },
                (32.4, 35.2), (55, 58.1), (60, 62.6), (70.5, 74.6));
            StageActor(edit, cast, "Father", father, 4f,
                new[] { new Mark(68.84, 1.54f, 2.28f, 5), new Mark(69.43, 1.34f, 2.38f, 60),
                    new Mark(70.85, .68f, 2.45f, 91), new Mark(71.55, .49f, 2.43f, 0) },
                (43, 45.2));
            StageActor(edit, cast, "Aunt", aunt, -8f,
                new[] { new Mark(67.02, 2.72f, .63f, 90), new Mark(68.50, 2.56f, 1.53f, 163),
                    new Mark(69.90, 2.42f, 1.86f, 122), new Mark(71.25, 1.84f, 1.98f, 107), new Mark(72.68, 1.23f, 2.43f, 0) },
                (15, 17.5), (48, 50.6), (65, 67.6), (77, 78.6));
            StageActor(edit, cast, "Uncle", uncle, 8f,
                new[] { new Mark(69.13, 1.45f, -.91f, -178), new Mark(69.83, 1.87f, -.71f, -107),
                    new Mark(71.43, 3.73f, -.65f, -109), new Mark(72.94, 3.74f, .81f, 177),
                    new Mark(74.11, 3.38f, 1.67f, 150), new Mark(74.92, 2.55f, 1.9f, 105),
                    new Mark(75.91, 1.74f, 2.08f, 133), new Mark(76.34, 1.74f, 2.43f, 0) },
                (27, 30.2), (39, 41.5));
        }

        private static void AnimateChairs(IntroTimelineAuthoring edit, Transform dining, params ChairSlide[] slides)
        {
            Transform[] chairs = dining.Cast<Transform>()
                .Where(child => child.name.StartsWith("Walnut dining chair", StringComparison.Ordinal)).ToArray();
            var bindings = new (Transform chair, ChairSlide slide)[slides.Length];
            for (int i = 0; i < slides.Length; ++i)
            {
                ChairSlide slide = slides[i];
                Transform chair = chairs.Single(item =>
                {
                    if (item.name == $"Walnut dining chair · {i + 1}")
                        return true;
                    if (item.name != "Walnut dining chair")
                        return false;
                    return Vector2.Distance(new Vector2(item.localPosition.x, item.localPosition.z), slide.Seat) < .15f;
                });
                chair.name = $"Walnut dining chair · {i + 1}";
                PrefabUtility.RecordPrefabInstancePropertyModifications(chair.gameObject);
                bindings[i] = (chair, slide);
            }

            edit.Drive(dining, "Отодвинутые стулья", curves =>
            {
                foreach ((Transform chair, ChairSlide slide) in bindings)
                {
                    Vector3 origin = new(slide.Seat.x, chair.localPosition.y, slide.Seat.y);
                    Vector3 end = origin + slide.Offset;
                    curves.Positions(chair.name, (0, origin), (slide.Begin, origin), (slide.Finish, end), (140, end));
                }
            });
        }

        private static void StageActor(IntroTimelineAuthoring edit, Transform cast, string name, ChairSlide chair,
            float glance, Mark[] route, params (double from, double until)[] lines)
        {
            Transform wrapper = cast.Find(name + " · animation");
            Transform root = wrapper == null ? cast.Find(name) : wrapper.Find(name);
            if (wrapper == null)
            {
                wrapper = Group(cast, name + " · animation");
                root.SetParent(wrapper, true);
            }

            var motion = new Motion(root, chair, route, lines[0].from + .32);
            Transform head = root.Find("Head");
            Transform jaw = head.Find("Jaw");
            edit.Drive(wrapper, root.name, curves =>
            {
                motion.Bake(curves, wrapper);
                string Path(Transform bone) => AnimationUtility.CalculateTransformPath(bone, wrapper);
                Quaternion look = head.localRotation;
                curves.Rotations(Path(head), (0, look), (15.5, look * Quaternion.Euler(-5, glance, 1)),
                    (29, look * Quaternion.Euler(3, -glance, -4)), (44, look * Quaternion.Euler(4, glance, 2)),
                    (55, look * Quaternion.Euler(-3, glance * 1.5f, -2)), (65, look * Quaternion.Euler(1, -glance, 3)),
                    (75, look * Quaternion.Euler(-4, glance * .35f, 0)), (79, look), (89, look));
                var jawKeys = new List<(double, float)> { (0, 0) };
                foreach (var (from, until) in lines)
                {
                    jawKeys.Add((from, 0));
                    for (int i = 1; i < 9; i++)
                        jawKeys.Add((from + ((until - from) / 9 * i), i % 2 == 0 ? -1.8f : -5.8f));
                    jawKeys.Add((until, 0));
                }
                jawKeys.Add((89, 0));
                curves.Float(Path(jaw), typeof(Transform), "localEulerAnglesRaw.x", jawKeys.ToArray());
            });
            edit.Show(jaw.Find("Neutral").gameObject, root.name + " · обычное выражение", (0, 81.8));
            edit.Show(jaw.Find("Posed smile").gameObject, root.name + " · первая улыбка", (81.8, 85.7));
            edit.Show(jaw.Find("Fixed smile").gameObject, root.name + " · застывшая улыбка", (85.7, 140));
        }

        private sealed class Motion
        {
            private readonly Transform root;
            private readonly ChairSlide chair;
            private readonly Mark[] route;
            private readonly double gesture;
            private readonly Vector3 sit;
            private readonly float seatYaw;
            private readonly Transform[] hips, knees, ankles, shoulders, elbows, wrists;
            private readonly Foot[] seatedFeet = new Foot[2];
            private readonly Foot[] supportFeet = new Foot[2];
            private readonly List<Step>[] steps = { new(), new() };

            public Motion(Transform root, ChairSlide chair, Mark[] route, double gesture)
            {
                this.root = root;
                this.chair = chair;
                this.route = route;
                this.gesture = gesture;
                sit = root.localPosition;
                seatYaw = Mathf.DeltaAngle(0f, root.localEulerAngles.y);
                hips = new[] { root.Find("Left hip"), root.Find("Right hip") };
                knees = new[] { hips[0].Find("Left knee"), hips[1].Find("Right knee") };
                ankles = new[] { knees[0].Find("Foot"), knees[1].Find("Foot") };
                shoulders = new[] { root.Find("Left shoulder"), root.Find("Right shoulder") };
                elbows = new[] { shoulders[0].Find("Left elbow"), shoulders[1].Find("Right elbow") };
                wrists = new[] { elbows[0].Find("Left hand"), elbows[1].Find("Right hand") };
                for (int side = 0; side < 2; side++)
                {
                    seatedFeet[side] = PlaceFoot(sit, seatYaw, side, .39f);
                    supportFeet[side] = PlaceFoot(route[0].Point, seatYaw, side, .09f);
                }
                BuildSteps();
            }

            public void Bake(IntroTimelineAuthoring.Curves curves, Transform wrapper)
            {
                double last = route[^1].Time;
                double settledAt = Math.Max(steps[0][^1].End, steps[1][^1].End);
                var times = new SortedSet<double> { 0, gesture, gesture + .53, gesture + 1.19, gesture + 1.94,
                    chair.Begin, chair.Finish, route[0].Time, last, settledAt, 140 };
                foreach (Mark mark in route)
                    times.Add(mark.Time);
                for (int frame = 0; chair.Begin + frame / 24.0 < settledAt; frame++)
                    times.Add(chair.Begin + frame / 24.0);

                double[] ordered = times.ToArray();
                var positions = new (double, Vector3)[ordered.Length];
                var yaws = new (double, float)[ordered.Length];
                var joints = hips.Concat(knees).Concat(ankles).Concat(shoulders).Concat(elbows).ToArray();
                var rotations = joints.Select(_ => new (double, Quaternion)[ordered.Length]).ToArray();

                for (int i = 0; i < ordered.Length; i++)
                {
                    double time = ordered[i];
                    Pose(time, out Vector3 position, out float yaw, out float standing);
                    Quaternion orientation = Quaternion.Euler(0, yaw, 0f);
                    Foot leftFoot = FootAt(time, 0);
                    Foot rightFoot = FootAt(time, 1);
                    position.y = Mathf.Min(position.y, Mathf.Min(
                        MaximumHipHeight(position, orientation, leftFoot, 0),
                        MaximumHipHeight(position, orientation, rightFoot, 1)));
                    positions[i] = (time, position);
                    yaws[i] = (time, i == 0 ? yaw : yaws[i - 1].Item2 + Mathf.DeltaAngle(yaws[i - 1].Item2, yaw));
                    for (int side = 0; side < 2; side++)
                    {
                        float sign = side == 0 ? -1 : 1;
                        Foot foot = side == 0 ? leftFoot : rightFoot;
                        Vector3 anklePoint = InActorSpace(foot.Position - position, orientation);
                        Solve(hips[side], knees[side], ankles[side], anklePoint, new Vector3(sign * .04f, 0, -1), 116f,
                            out Quaternion hip, out Quaternion knee);
                        Quaternion footDirection = Quaternion.Euler(0, Mathf.DeltaAngle(yaw, foot.Yaw) + sign * 4f, 0);
                        rotations[side][i] = (time, hip);
                        rotations[2 + side][i] = (time, knee);
                        rotations[4 + side][i] = (time, Quaternion.Inverse(hip * knee) * footDirection);

                        float wave = time >= route[0].Time && time < last ?
                            Mathf.Sin((float)((time - route[0].Time) * Mathf.PI / .44) + side * Mathf.PI) : 0f;
                        bool uncle = root.name == "Uncle";
                        bool compactGesture = uncle || root.name == "Father";
                        Vector3 wrist = Vector3.Lerp(new Vector3(sign * .168f, .94f, compactGesture ? -.155f : -.23f),
                            new Vector3(sign * (uncle ? .195f : .226f), .79f, -.015f + wave * .078f), standing);
                        if (side == 1)
                        {
                            float raise = Window(time, gesture, .53, 1.19, 1.94) * (1f - standing);
                            wrist = Vector3.Lerp(wrist, new Vector3(.166f, 1.296f, compactGesture ? -.107f : -.191f), raise);
                        }
                        Solve(shoulders[side], elbows[side], wrists[side], wrist, new Vector3(sign * .72f, -.69f, .16f), 125f,
                            out Quaternion shoulder, out Quaternion elbow);
                        rotations[6 + side][i] = (time, shoulder);
                        rotations[8 + side][i] = (time, elbow);
                    }
                }

                InitializePose(positions[0].Item2, yaws[0].Item2, joints, rotations);
                string Path(Transform bone) => AnimationUtility.CalculateTransformPath(bone, wrapper);
                curves.Positions(Path(root), positions);
                curves.Yaw(Path(root), yaws);
                for (int i = 0; i < joints.Length; i++)
                    curves.Rotations(Path(joints[i]), rotations[i]);
            }

            private void InitializePose(Vector3 position, float yaw, Transform[] joints, (double, Quaternion)[][] rotations)
            {
                root.localPosition = position;
                root.localRotation = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < joints.Length; i++)
                    joints[i].localRotation = rotations[i][0].Item2;
            }

            private void BuildSteps()
            {
                double begin = route[0].Time;
                double end = route[^1].Time;
                int side = 0;
                for (double t = begin; t < end + .02; t += .44)
                {
                    double landing = t + .37;
                    EvaluateRoute(Math.Min(end, landing + .19), out Vector3 center, out float yaw);
                    steps[side].Add(new Step(t, landing, PlaceFoot(center, yaw, side, .03f)));
                    side = 1 - side;
                }
                for (int i = 0; i < 2; i++)
                {
                    List<Step> staggered = steps[side];
                    double beginSettle = Math.Max(end - .11 + i * .18, staggered[^1].End);
                    staggered.Add(new Step(beginSettle, beginSettle + .23,
                        PlaceFoot(route[^1].Point, route[^1].Yaw, side, 0f)));
                    side = 1 - side;
                }
            }

            private Foot FootAt(double time, int side)
            {
                if (time < chair.Finish)
                {
                    float t = Fraction(time, chair.Begin, chair.Finish);
                    float first = side == 0 ? Mathf.InverseLerp(.01f, .31f, t) : Mathf.InverseLerp(.24f, .53f, t);
                    float second = side == 0 ? Mathf.InverseLerp(.48f, .73f, t) : Mathf.InverseLerp(.70f, .99f, t);
                    var middle = Foot.Move(seatedFeet[side], supportFeet[side], .5f, 0f);
                    return second > 0f ? Foot.Move(middle, supportFeet[side], second, .037f) :
                        Foot.Move(seatedFeet[side], middle, first, .040f);
                }

                Foot last = supportFeet[side];
                foreach (Step step in steps[side])
                {
                    if (time < step.Begin)
                        break;
                    if (time < step.End)
                        return Foot.Move(last, step.Destination, Fraction(time, step.Begin, step.End), .059f);
                    last = step.Destination;
                }
                return last;
            }

            private void Pose(double time, out Vector3 point, out float yaw, out float standing)
            {
                Vector3 shiftedSeat = sit + chair.Offset * .89f;
                if (time < chair.Finish)
                {
                    point = Vector3.Lerp(sit, shiftedSeat, Ease(Fraction(time, chair.Begin, chair.Finish)));
                    yaw = seatYaw;
                    standing = 0f;
                    return;
                }

                standing = Ease(Fraction(time, chair.Finish, route[0].Time));
                if (time < route[0].Time)
                {
                    point = Vector3.Lerp(shiftedSeat, route[0].Point, standing);
                    yaw = Mathf.LerpAngle(seatYaw, route[0].Yaw, standing);
                    return;
                }

                EvaluateRoute(time, out point, out yaw);
                if (time < route[^1].Time)
                    point.y += .011f * Mathf.Sin((float)((time - route[0].Time) * Mathf.PI / .44)) *
                        Mathf.Clamp01((float)((route[^1].Time - time) * 2));
            }

            private void EvaluateRoute(double time, out Vector3 point, out float yaw)
            {
                for (int i = 1; i < route.Length; i++)
                {
                    if (time > route[i].Time)
                        continue;
                    Mark first = route[i - 1], next = route[i];
                    float t = Fraction(time, first.Time, next.Time);
                    point = Vector3.Lerp(first.Point, next.Point, t);
                    yaw = Mathf.LerpAngle(first.Yaw, next.Yaw, Ease(t));
                    return;
                }
                point = route[^1].Point;
                yaw = route[^1].Yaw;
            }

            private Vector3 InActorSpace(Vector3 relative, Quaternion orientation)
            {
                Vector3 v = Quaternion.Inverse(orientation) * relative;
                Vector3 scale = root.localScale;
                return new Vector3(v.x / scale.x, v.y / scale.y, v.z / scale.z);
            }

            private float MaximumHipHeight(Vector3 position, Quaternion orientation, Foot foot, int side)
            {
                Vector3 localFoot = InActorSpace(foot.Position - position, orientation);
                Vector3 difference = localFoot - hips[side].localPosition;
                float span = knees[side].localPosition.magnitude + ankles[side].localPosition.magnitude - .012f;
                float height = Mathf.Sqrt(Mathf.Max(0f, span * span - difference.x * difference.x - difference.z * difference.z));
                return foot.Position.y + (height - hips[side].localPosition.y) * root.localScale.y;
            }

            private Foot PlaceFoot(Vector3 center, float yaw, int side, float forward)
            {
                float across = hips[side].localPosition.x * root.localScale.x + (side == 0 ? -.014f : .014f);
                Vector3 p = center + Quaternion.Euler(0, yaw, 0) * new Vector3(across, 0, -forward);
                p.y = .008f;
                return new Foot(p, yaw);
            }
        }

        private static void Solve(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 bendHint, float maxBend,
            out Quaternion upperRotation, out Quaternion lowerRotation)
        {
            Vector3 segmentA = lower.localPosition, segmentB = end.localPosition;
            float a = segmentA.magnitude, b = segmentB.magnitude;
            Vector3 toward = target - upper.localPosition;
            Vector3 direction = toward.normalized;
            float minimum = Mathf.Sqrt(a * a + b * b + 2f * a * b * Mathf.Cos(maxBend * Mathf.Deg2Rad));
            float distance = Mathf.Clamp(toward.magnitude, minimum, a + b - .005f);
            Vector3 bend = Vector3.ProjectOnPlane(bendHint, direction).normalized;
            float along = (a * a + distance * distance - b * b) / (2f * distance);
            Vector3 elbow = direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            upperRotation = Quaternion.FromToRotation(segmentA, elbow);
            Vector3 fore = Quaternion.Inverse(upperRotation) * (direction * distance - elbow);
            lowerRotation = Quaternion.FromToRotation(segmentB, fore);
        }

        private static float Fraction(double time, double from, double to) => Mathf.Clamp01((float)((time - from) / (to - from)));
        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, value);

        private static float Window(double time, double from, double peak, double hold, double end) =>
            Ease(Fraction(time, from, from + peak)) * (1f - Ease(Fraction(time, from + hold, from + end)));
    }
}
