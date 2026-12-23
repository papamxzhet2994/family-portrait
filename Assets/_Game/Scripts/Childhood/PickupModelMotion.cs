using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static class PickupModelMotion
    {
        internal readonly struct Pose
        {
            public readonly float Height, Pitch, Yaw, Roll;
            public Pose(float height, float pitch, float yaw, float roll)
            { Height = height; Pitch = pitch; Yaw = yaw; Roll = roll; }
        }

        internal static float Phase(Vector3 p) => Mathf.Repeat(p.x * .91f + p.z * 1.37f, Mathf.PI * 2f);

        internal static Pose Sample(float age, float phase, float strength, bool stableView)
        {
            age = Mathf.Max(0f, age);
            strength = Mathf.Clamp01(strength);
            if (strength <= 0f)
                return default;

            float landing = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / .38f));
            float clock = age * 1.9f + phase;
            float bob = .032f * Mathf.Sin(clock);
            return new Pose(strength * (.095f * landing + bob),
                strength * 2.2f * Mathf.Sin(clock * .72f),
                stableView ? strength * 13f * Mathf.Sin(clock * .45f) :
                    Mathf.Repeat(age * 11f * strength, 360f),
                strength * 1.8f * Mathf.Cos(clock * .78f));
        }

        internal static void Apply(Transform visual, Vector3 rest, Quaternion rotation,
            float age, float phase, bool stableView)
        {
            if (visual == null)
                return;
            Pose pose = Sample(age, phase, CombatVisuals.Density, stableView);
            visual.localPosition = rest + Vector3.up * pose.Height;
            visual.localRotation = rotation * Quaternion.Euler(pose.Pitch, pose.Yaw, pose.Roll);
        }

        internal static Vector3 TransferPosition(Vector3 start, Vector3 end, float t)
        {
            t = Mathf.Clamp01(t);
            float travel = t * t * (3f - 2f * t);
            return Vector3.Lerp(start, end, travel) + Vector3.up * (.15f * Mathf.Sin(Mathf.PI * t));
        }

        internal static float TransferScale(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1f, t));
        }
    }
}
