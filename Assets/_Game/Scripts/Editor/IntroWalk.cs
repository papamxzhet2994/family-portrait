using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class IntroWalk
    {
        private const float StepLength = .43f;
        private const float Tick = 1f / 30f;
        private readonly struct Plant
        {
            public readonly float Land;
            public readonly float Swing;
            public readonly Vector3 Point;
            public readonly Quaternion Rotation;

            public Plant(float land, float swing, Vector3 point, Quaternion rotation)
            {
                Land = land;
                Swing = swing;
                Point = point;
                Rotation = rotation;
            }
        }

        public static void Bake(Curves curves, Transform model, float forward, AnimationClip cycle,
            (double time, Vector3 position, float yaw)[] marks)
        {
            Transform motion = model.parent;
            var path = new IntroBlocking.Path(marks);
            float start = (float)marks[0].time;
            float end = (float)marks[^1].time;
            int count = Mathf.RoundToInt((end - start) / Tick) + 1;
            var positions = new Vector3[count];
            var facings = new Quaternion[count];
            var distance = new float[count];
            for (int i = 0; i < count; ++i)
            {
                var (position, yaw) = path.Sample(start + i * Tick);
                positions[i] = motion.parent.TransformPoint(position);
                facings[i] = motion.parent.rotation * Quaternion.Euler(0, yaw, 0);
                if (i > 0)
                    distance[i] = distance[i - 1] + Vector3.Distance(positions[i], positions[i - 1]);
            }

            var bones = model.GetComponentsInChildren<Transform>(true).ToLookup(bone => bone.name);
            Transform Bone(string name) => bones[name].Single();
            var pelvis = Bone("Pelvis");
            var legs = new[]
            {
                Chain("L"), Chain("R")
            };
            IntroHeroMotion.Limb Chain(string side) =>
                new(Bone("Thigh_" + side), Bone("Shin_" + side), Bone("Foot_" + side), 106f);

            string[] body = { "Spine", "Chest", "Neck", "Head", "Clavicle_L", "Clavicle_R",
                "UpperArm_L", "UpperArm_R", "Forearm_L", "Forearm_R", "Hand_L", "Hand_R" };
            var animated = body.Select(Bone).Concat(legs.SelectMany(limb =>
                new[] { limb.Upper, limb.Joint, limb.End })).ToArray();
            var basis = Array.ConvertAll(animated, bone => bone.localRotation);
            Vector3 hips = pelvis.localPosition;
            Vector3 originalPosition = motion.position;
            Quaternion originalRotation = motion.rotation;
            var rotations = Array.ConvertAll(animated, _ => new (double, Quaternion)[count]);
            var hipKeys = new (double, Vector3)[count];
            float total = distance[^1];
            var placements = Array.ConvertAll(legs, limb => Plan(limb, model, forward, distance, positions, facings,
                limb == legs[0] ? StepLength * .72f : StepLength * 1.62f));

            try
            {
                for (int i = 0; i < count; ++i)
                {
                    float travel = distance[i];
                    float stride = travel / (2 * StepLength);
                    motion.SetPositionAndRotation(positions[i], facings[i]);
                    cycle.SampleAnimation(model.gameObject, Mathf.Repeat(stride * cycle.length, cycle.length));
                    float rocking = Mathf.Clamp01(Mathf.Min(travel / .40f, (total - travel) / .64f));
                    for (int joint = 0; joint < body.Length; ++joint)
                        animated[joint].localRotation = Quaternion.Slerp(basis[joint], animated[joint].localRotation, rocking * .85f);
                    float drop = (.048f + .021f * Mathf.Cos(stride * Mathf.PI * 4f)) * rocking;
                    pelvis.localPosition = hips + pelvis.parent.InverseTransformVector(-model.up * drop);
                    for (int side = 0; side < legs.Length; ++side)
                    {
                        var (point, orientation) = FootAt(placements[side], travel);
                        float lateral = side == 0 ? -.14f : .14f;
                        Vector3 knee = model.forward * forward + model.right * lateral;
                        legs[side].Place(point, knee, orientation);
                    }

                    double time = start + i * (double)Tick;
                    hipKeys[i] = (time, pelvis.localPosition);
                    for (int joint = 0; joint < animated.Length; ++joint)
                        rotations[joint][i] = (time, animated[joint].localRotation);
                }
            }
            finally
            {
                cycle.SampleAnimation(model.gameObject, 0);
                pelvis.localPosition = hips;
                for (int joint = 0; joint < animated.Length; ++joint)
                    animated[joint].localRotation = basis[joint];
                motion.SetPositionAndRotation(originalPosition, originalRotation);
            }

            curves.Positions(AnimationUtility.CalculateTransformPath(pelvis, model), hipKeys);
            for (int joint = 0; joint < animated.Length; ++joint)
                curves.Rotations(AnimationUtility.CalculateTransformPath(animated[joint], model), rotations[joint]);
        }

        private static List<Plant> Plan(IntroHeroMotion.Limb limb, Transform model, float forward,
            float[] distance, Vector3[] positions, Quaternion[] facings, float first)
        {
            Vector3 ankle = model.parent.InverseTransformPoint(limb.End.position);
            Quaternion alignment = Quaternion.Inverse(model.parent.rotation) * limb.End.rotation;
            var plants = new List<Plant> { Contact(0, 0) };
            float final = distance[^1] - (first < StepLength ? 0f : .18f);
            for (float land = first; land < final - .40f; land += 2 * StepLength)
                plants.Add(Contact(land, Mathf.Max(0, land - .36f)));
            plants.Add(Contact(final, Mathf.Max(plants[^1].Land, final - .42f), true));
            return plants;

            Plant Contact(float land, float swing, bool stopped = false)
            {
                int index = stopped ? distance.Length - 1 : Array.BinarySearch(distance, land);
                if (index < 0)
                    index = Mathf.Min(~index, distance.Length - 1);
                Quaternion rotation = facings[index];
                float lead = stopped || land == 0 ? 0f : .17f;
                Vector3 point = positions[index] + rotation * (ankle + Vector3.forward * (lead * forward));
                return new Plant(land, swing, point, rotation * alignment);
            }
        }

        private static (Vector3 point, Quaternion rotation) FootAt(List<Plant> plants, float travel)
        {
            for (int i = 1; i < plants.Count; ++i)
            {
                Plant previous = plants[i - 1];
                Plant next = plants[i];
                if (travel <= next.Swing)
                    return (previous.Point, previous.Rotation);
                if (travel < next.Land)
                {
                    float t = Mathf.InverseLerp(next.Swing, next.Land, travel);
                    float blend = Mathf.SmoothStep(0f, 1f, t);
                    float lift = .055f * Mathf.Pow(Mathf.Sin(Mathf.PI * t), 2f);
                    return (Vector3.Lerp(previous.Point, next.Point, blend) + Vector3.up * lift,
                        Quaternion.Slerp(previous.Rotation, next.Rotation, blend));
                }
            }
            return (plants[^1].Point, plants[^1].Rotation);
        }
    }
}
