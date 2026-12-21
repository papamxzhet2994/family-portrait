using UnityEngine;

namespace FamilyPortrait.Characters
{
    // Reorient the baked forward step while the torso faces the shot. Preserve the
    // shoe pitch, clearance and contact timing of each foot throughout the blend.
    internal sealed class AdamStride
    {
        private readonly Transform root;
        private readonly Leg left;
        private readonly Leg right;
        private Vector3 travel = Vector3.forward;
        private float weight;

        internal AdamStride(Transform root, Transform pelvis)
        {
            this.root = root;
            left = new Leg(pelvis, "L", -1f);
            right = new Leg(pelvis, "R", 1f);
        }

        internal void SetTravel(Vector3 displacement, float gait)
        {
            weight = Mathf.Clamp01(gait * 2f);
            if (weight <= .001f)
                travel = Vector3.forward;
            if (displacement.sqrMagnitude < .0000001f)
                return;
            Vector3 local = root.InverseTransformDirection(displacement.normalized);
            travel = Vector3.Lerp(travel, local, 1f - Mathf.Exp(-Time.deltaTime * 17f));
        }

        internal void Apply(float blend)
        {
            if (weight <= .001f || blend <= 0f || (travel - Vector3.forward).sqrMagnitude < .0005f)
                return;
            left.Apply(root, travel, weight * blend);
            right.Apply(root, travel, weight * blend);
        }

        private readonly struct Leg
        {
            private readonly Transform thigh, shin, foot;
            private readonly float side;

            internal Leg(Transform pelvis, string suffix, float side)
            {
                thigh = pelvis.Find("Thigh_" + suffix);
                shin = thigh.Find("Shin_" + suffix);
                foot = shin.Find("Foot_" + suffix);
                this.side = side;
            }

            internal void Apply(Transform root, Vector3 travel, float blend)
            {
                Vector3 ankle = root.InverseTransformPoint(foot.position);
                float lateral = Mathf.Abs(travel.x);
                float swing = ankle.z + .054f;
                // Stagger the tracks when shuffling so the trailing foot clears the lead ankle.
                ankle.x += blend * (side * .128f * lateral + swing * travel.x * .53f);
                ankle.z += blend * (swing * (travel.z - 1f) + .064f * side * travel.x);

                Vector3 upper = shin.position - thigh.position;
                Vector3 lower = foot.position - shin.position;
                Vector3 line = root.TransformPoint(ankle) - thigh.position;
                Vector3 axis = line.normalized;
                float reach = Mathf.Clamp(line.magnitude, Mathf.Abs(upper.magnitude - lower.magnitude) + .001f,
                    (upper.magnitude + lower.magnitude) * .998f);
                float along = (upper.sqrMagnitude - lower.sqrMagnitude + reach * reach) / (2f * reach);
                float bend = Mathf.Sqrt(Mathf.Max(0f, upper.sqrMagnitude - along * along));
                Vector3 targetPole = root.forward + root.right * (side * (.12f + lateral * .32f));
                Vector3 authoredPole = Vector3.ProjectOnPlane(upper, (upper + lower).normalized).normalized;
                Vector3 pole = Vector3.Lerp(authoredPole, targetPole, blend);
                Vector3 knee = axis * along + Vector3.ProjectOnPlane(pole, axis).normalized * bend;
                Quaternion shoe = foot.rotation;
                thigh.rotation = Quaternion.FromToRotation(upper, knee) * thigh.rotation;
                shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, axis * reach - knee) * shin.rotation;
                foot.rotation = shoe;
            }
        }
    }
}
