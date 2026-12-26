using UnityEngine;

namespace FamilyPortrait.Characters
{
    // Reorient the baked forward step while the torso faces the shot. Preserve the
    // shoe pitch, clearance and contact timing of each foot throughout the blend.
    internal sealed class AdamStride
    {
        private readonly Transform root;
        private readonly Transform pelvis;
        private readonly Leg left;
        private readonly Leg right;
        private Vector3 travel = Vector3.forward;
        private Vector3 turnVelocity;
        private float weight, previousGait, transition;

        internal Transform Shoe(bool isLeft) => (isLeft ? left : right).Shoe;

        internal AdamStride(Transform root, Transform pelvis)
        {
            this.root = root;
            this.pelvis = pelvis;
            left = new Leg(pelvis, "L", -1f);
            right = new Leg(pelvis, "R", 1f);
        }

        internal void SetTravel(Vector3 displacement, float gait)
        {
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;
            float change = Mathf.Clamp01(Mathf.Abs(gait - previousGait) / (2.6f * delta));
            previousGait = gait;
            transition = Mathf.MoveTowards(transition, change, delta * (change > transition ? 22f : 7f));
            weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gait * 2f));
            if (weight <= .001f)
            {
                turnVelocity = Vector3.zero;
                travel = Vector3.forward;
            }
            if (displacement.sqrMagnitude < .0000001f)
                return;
            Vector3 local = root.InverseTransformDirection(displacement.normalized);
            travel = Vector3.SmoothDamp(travel, local, ref turnVelocity, .085f);
        }

        internal void Apply(float dip, float blend)
        {
            float redirect = (travel - Vector3.forward).sqrMagnitude < .0005f ? 0f : weight * blend;
            // Keep the planted shoes where the Animator put them as the knees give.
            // A running stride already compresses the knees during stance.
            dip *= 1f - weight;
            if (weight <= .001f && dip < .0001f)
            {
                left.Reset();
                right.Reset();
                return;
            }
            pelvis.position -= root.up * dip;
            left.Apply(root, travel, redirect, dip, transition * blend);
            right.Apply(root, travel, redirect, dip, transition * blend);
        }

        private sealed class Leg
        {
            private readonly Transform thigh, shin, foot;
            internal Transform Shoe => foot;
            private readonly float side;
            private Vector3 smoothed, velocity;
            private bool tracking;

            internal void Reset() => tracking = false;

            internal Leg(Transform pelvis, string suffix, float side)
            {
                thigh = pelvis.Find("Thigh_" + suffix);
                shin = thigh.Find("Shin_" + suffix);
                foot = shin.Find("Foot_" + suffix);
                this.side = side;
            }

            // Support points in the shoe bone's local space, from heel to toe.
            private float SoleHeight(Vector3 up)
            {
                up.x *= side;
                float low = Vector3.Dot(up, new Vector3(-.0832f, -.0714f, .1452f));
                low = Mathf.Min(low, Vector3.Dot(up, new Vector3(.0321f, .1291f, .0999f)));
                low = Mathf.Min(low, Vector3.Dot(up, new Vector3(-.0555f, .1937f, .0409f)));
                low = Mathf.Min(low, Vector3.Dot(up, new Vector3(-.0312f, .222f, .0296f)));
                low = Mathf.Min(low, Vector3.Dot(up, new Vector3(-.0047f, .2414f, .0191f)));
                return -Mathf.Min(low, Vector3.Dot(up, new Vector3(.0214f, .2463f, .0196f)));
            }

            internal void Apply(Transform root, Vector3 travel, float blend, float dip, float transition)
            {
                Vector3 ankle = root.InverseTransformPoint(foot.position);
                ankle.y += dip;
                float lateral = Mathf.Abs(travel.x);
                float swing = ankle.z + .054f;
                // Stagger the tracks when shuffling so the trailing foot clears the lead ankle.
                ankle.x += blend * (side * .128f * lateral + swing * travel.x * .53f);
                ankle.z += blend * (swing * (travel.z - 1f) + .064f * side * travel.x);

                // Buffer the change in foot velocity where the walk and run
                // tracks meet. At steady speed the authored stride passes through.
                if (!tracking)
                {
                    smoothed = ankle;
                    velocity = Vector3.zero;
                    tracking = true;
                }
                smoothed = Vector3.SmoothDamp(smoothed, ankle, ref velocity, .047f);
                ankle = Vector3.Lerp(ankle, smoothed, transition);

                // Quaternion blending between strides can lower the sole below
                // the floor even when both source clips are grounded.
                float floor = SoleHeight(foot.InverseTransformDirection(root.up)) + .0055f + .0025f * transition;
                if (transition <= .001f && blend <= .001f && dip < .0001f && ankle.y >= floor)
                    return;
                ankle.y = Mathf.Max(ankle.y, floor);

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
