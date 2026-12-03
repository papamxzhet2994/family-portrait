using System;
using UnityEngine;
using static FamilyPortrait.Editor.IntroSequenceBuilder;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class IntroBlocking
    {
        private static readonly Vector3 Portrait = new(-.31f, 0, 2.41f);
        private static readonly Vector3 Threshold = new(9.73f, 0, .04f);
        private static readonly Vector3 BedApproach = new(11.24f, 0, -.50f);
        private static readonly Vector3 BedSeat = new(11.24f, -.39f, -.94f);

        public static readonly (double time, Vector3 position, float yaw)[] Dining =
        {
            (0, new(-.43f, -.35f, 1.78f), 180),
            (72.8, new(-.43f, -.35f, 1.78f), 180),
            (73.27, new(-.43f, -.35f, 2.15f), 180),
            (73.78, new(-.43f, -.35f, 2.59f), 180),
            (74.28, new(-.43f, -.16f, 2.50f), 180),
            (74.8, new(-.43f, 0, 2.46f), 181),
            (76.2, Portrait, 184),
            (89, Portrait, 184)
        };

        public static readonly (double time, Vector3 position, float yaw)[] Hall =
        {
            (89, Portrait, 184),
            (89.23, new(-.32f, 0, 2.25f), 175),
            (89.55, new(-.24f, 0, 2.00f), 125),
            (89.87, new(.17f, 0, 1.95f), 92),
            (90.55, new(1.37f, 0, 1.95f), 90),
            (91.23, new(2.40f, 0, 1.86f), 95),
            (91.62, new(3.02f, 0, 1.71f), 113),
            (92.06, new(3.62f, 0, 1.18f), 132),
            (92.65, new(4.28f, 0, .22f), 125),
            (93.03, new(4.88f, 0, .02f), 96),
            (93.77, new(5.58f, 0, -.02f), 90),
            (97, new(7.86f, 0, -.02f), 90),
            (98.72, new(8.79f, 0, .010f), 89),
            (100.85, Threshold, 96),
            (101, Threshold, 96)
        };

        public static readonly (double time, Vector3 position, float yaw)[] Bedroom =
        {
            (101, Threshold, 96),
            (101.63, new(9.80f, 0, -.115f), 182),
            (101.93, new(9.91f, 0, -.11f), 191),
            (102.26, new(10.15f, 0, -.075f), 190),
            (102.65, new(10.18f, 0, -.15f), 187),
            (103.52, new(10.08f, 0, -.28f), 28),
            (106.2, new(10.08f, 0, -.28f), 28),
            (106.58, new(10.26f, 0, -.31f), 77),
            (107.36, new(10.86f, 0, -.40f), 93),
            (107.82, new(11.14f, 0, -.48f), 51),
            (108.25, BedApproach, 0),
            (108.79, new(11.24f, -.085f, -.76f), 0),
            (109.60, BedSeat, 0),
            (137, BedSeat, 0),
            (137.85, new(11.24f, -.16f, -.70f), 0),
            (139.50, BedApproach, 0),
            (140.25, BedApproach, -27),
            (141.10, BedApproach, SpawnYaw),
            (Runtime, BedApproach, SpawnYaw)
        };

        private static readonly (double time, float value)[] DoorYaw =
        {
            (0, 83), (101.83, 83), (102.12, 73), (102.69, 0), (Runtime, 0)
        };

        private static readonly AnimationCurve DoorRotation = Curves.Spline(DoorYaw);

        public static void BedroomDoor(Curves curves, string path) => curves.Yaw(path, DoorYaw);

        public static Vector3 DoorGrip(double time) => new Vector3(8.395f, 0, -.721f) +
            Quaternion.Euler(0, DoorRotation.Evaluate((float)time), 0) * new Vector3(-.175f, 1.08f, 1.255f);

        public sealed class Path
        {
            private readonly AnimationCurve x;
            private readonly AnimationCurve y;
            private readonly AnimationCurve z;
            private readonly AnimationCurve yaw;

            public Path((double time, Vector3 position, float yaw)[] marks)
            {
                x = Curves.Spline(Array.ConvertAll(marks, key => (key.time, key.position.x)));
                y = Curves.Spline(Array.ConvertAll(marks, key => (key.time, key.position.y)));
                z = Curves.Spline(Array.ConvertAll(marks, key => (key.time, key.position.z)));
                yaw = Curves.Spline(Array.ConvertAll(marks, key => (key.time, key.yaw)));
            }

            public (Vector3 position, float yaw) Sample(double seconds)
            {
                float time = (float)seconds;
                return (new Vector3(x.Evaluate(time), y.Evaluate(time), z.Evaluate(time)), yaw.Evaluate(time));
            }
        }
    }
}
