using UnityEngine;

namespace FamilyPortrait.Characters
{
    // Presentation only. The motor owns position and facing. On turns the
    // shoulders bank into the curve and the neck keeps the gaze more level.
    internal sealed class AdamMomentum
    {
        private readonly Transform root, pelvis, spine, neck;
        private readonly Arm left, right;
        private readonly Transform[] bones;
        private readonly Quaternion[] heldRotations;
        private Vector3 heldPosition;
        private bool holding;
        private float turnLag;
        private Vector3 previousForward, averageVelocity, lean;

        internal AdamMomentum(Transform root, Transform pelvis, Transform[] bones)
        {
            this.root = root;
            this.pelvis = pelvis;
            this.bones = bones;
            heldRotations = new Quaternion[bones.Length];
            previousForward = root.forward;
            spine = pelvis.Find("Spine");
            Transform chest = spine.Find("Chest");
            neck = chest.Find("Neck");
            left = new Arm(chest, "L");
            right = new Arm(chest, "R");
        }

        // The Animator can resample its base pose at zero delta, losing all
        // post-animation corrections. Capture the visible pose once, before it
        // evaluates, and keep it through the entire pause without advancing filters.
        internal void BeginFrame(bool paused)
        {
            if (paused && !holding)
            {
                heldPosition = pelvis.localPosition;
                for (int i = 0; i < bones.Length; i++)
                    heldRotations[i] = bones[i].localRotation;
            }
            holding = paused;
        }

        internal void HoldPose()
        {
            if (!holding)
                return;
            pelvis.localPosition = heldPosition;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = heldRotations[i];
        }

        internal void SetTravel(Vector3 displacement)
        {
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;

            // Compare actual speed with the recent average. This also produces
            // a short, opposite weight transfer when braking or hitting a wall.
            Vector3 velocity = displacement / delta;
            float response = 1f - Mathf.Exp(-delta * 11f);
            averageVelocity = Vector3.Lerp(averageVelocity, velocity, response);
            Vector3 push = root.InverseTransformDirection(velocity - averageVelocity);
            float angle = Vector3.SignedAngle(previousForward, root.forward, Vector3.up);
            previousForward = root.forward;
            // Keep a small, bounded delay on the visible pivot. Never carry a
            // teleport or a change of room into the next turn.
            if (Mathf.Abs(angle) > 1100f * delta)
                angle = turnLag = 0f;
            turnLag = Mathf.Clamp((turnLag - angle) * Mathf.Exp(-delta * 32f), -18f, 18f);
            float turn = angle / delta;
            Vector3 target = new Vector3(Mathf.Clamp(push.z * 5f, -6f, 8f),
                Mathf.Clamp(turn * .007f, -5f, 5f),
                Mathf.Clamp(-push.x * 4f - turn * .009f, -8f, 8f));
            lean = Vector3.Lerp(lean, target, 1f - Mathf.Exp(-delta * 16f));
        }

        internal void Apply(float blend, float action)
        {
            Quaternion basis = root.rotation;
            Quaternion inverse = Quaternion.Inverse(basis);
            float lag = turnLag * blend;
            pelvis.rotation = Quaternion.AngleAxis(lag, root.up) * pelvis.rotation;
            Vector3 tilt = lean * (blend * (1f - action * .8f));
            spine.rotation = basis * Quaternion.Euler(tilt) * inverse * spine.rotation;
            Vector3 counter = -.7f * tilt;
            counter.y -= lag * .76f;
            neck.rotation = basis * Quaternion.Euler(counter) * inverse * neck.rotation;

            // Filter in actor space so a change of heading never winds up an
            // elbow. Apply from shoulder to wrist after sampling all three bones.
            float response = 1f - Mathf.Exp(-Time.deltaTime * 36f);
            left.Apply(basis, inverse, response, blend);
            right.Apply(basis, inverse, response, blend);
        }

        // Applied after locomotion, in character space. No root motion or accumulated scale.
        internal void Breathe(float intake, float push)
        {
            spine.rotation = Quaternion.AngleAxis(-12f * intake + 13f * push, root.right) * spine.rotation;
            neck.rotation = Quaternion.AngleAxis(6f * intake - 9f * push, root.right) * neck.rotation;
            float lift = 19f * intake + 9f * push;
            left.Lift(root, -lift);
            right.Lift(root, lift);
        }

        private sealed class Arm
        {
            private readonly Transform upper, forearm, hand;
            private Rotation shoulder, elbow, wrist;
            private bool initialized;

            internal Arm(Transform chest, string suffix)
            {
                upper = chest.Find("Clavicle_" + suffix + "/UpperArm_" + suffix);
                forearm = upper.Find("Forearm_" + suffix);
                hand = forearm.Find("Hand_" + suffix);
            }

            internal void Lift(Transform root, float angle)
            {
                Transform clavicle = upper.parent;
                clavicle.rotation = Quaternion.AngleAxis(angle * .54f, root.forward) * clavicle.rotation;
                upper.rotation = Quaternion.AngleAxis(angle, root.forward) * upper.rotation;
                forearm.rotation = Quaternion.AngleAxis(Mathf.Abs(angle) * .78f, root.right) * forearm.rotation;
            }

            internal void Apply(Quaternion basis, Quaternion inverse, float response, float blend)
            {
                float amount = initialized ? response : 1f;
                initialized = true;
                Quaternion a = shoulder.Follow(inverse * upper.rotation, amount, blend);
                Quaternion b = elbow.Follow(inverse * forearm.rotation, amount, blend);
                Quaternion c = wrist.Follow(inverse * hand.rotation, amount, blend);
                upper.rotation = basis * a;
                forearm.rotation = basis * b;
                hand.rotation = basis * c;
            }
        }

        private struct Rotation
        {
            private Quaternion lead, follow;

            internal Quaternion Follow(Quaternion target, float amount, float blend)
            {
                if (amount >= 1f)
                    return lead = follow = target;
                lead = Quaternion.Slerp(lead, target, amount);
                follow = Quaternion.Slerp(follow, lead, amount);
                return Quaternion.Slerp(target, follow, blend);
            }
        }
    }
}
