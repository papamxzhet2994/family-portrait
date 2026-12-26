using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // A held inhale performance layered on the existing imported rig. The combat
    // clock drives it; the motor, colliders and the original FBX clips stay intact.
    internal sealed class BigMouthInhalePose
    {
        private readonly Transform actor, trunk, head, jaw, left, right, eyeLeft, eyeRight;
        private readonly Transform[] bones;
        private readonly LocalPose[] baseline, applied;
        private readonly Vector3 leftPalm, rightPalm;
        private bool hasPose;

        internal BigMouthInhalePose(Transform visual, Transform actor)
        {
            this.actor = actor;
            if (visual != null)
            {
                foreach (var part in visual.GetComponentsInChildren<Transform>(true))
                {
                    switch (part.name)
                    {
                        case "Trunk": trunk = part; break;
                        case "Head": head = part; break;
                        case "Jaw": jaw = part; break;
                        case "Arm_L": left = part; break;
                        case "Arm_R": right = part; break;
                        case "Eye_L": eyeLeft = part; break;
                        case "Eye_R": eyeRight = part; break;
                    }
                }
            }

            // Do not touch the rig Root or either Foot: their existing floor
            // correction and the physical boss's root motion remain authoritative.
            bones = new[] { trunk, head, jaw, left, right, eyeLeft, eyeRight };
            baseline = new LocalPose[bones.Length];
            applied = new LocalPose[bones.Length];
            leftPalm = PalmAnchor(left, -1f);
            rightPalm = PalmAnchor(right, 1f);
        }

        // Approximate lowest strongly weighted knuckles from the original rig's
        // bind geometry, in boss space. Converting once to the bone's local space
        // means the anchor travels with the imported arm even as its parent turns.
        private Vector3 PalmAnchor(Transform arm, float fallbackSide)
        {
            if (arm == null || actor == null)
                return Vector3.zero;
            float x = actor.InverseTransformPoint(arm.position).x;
            float side = Mathf.Abs(x) > .1f ? Mathf.Sign(x) : fallbackSide;
            return arm.InverseTransformPoint(actor.TransformPoint(new Vector3(side * 1.35f, .04f, .65f)));
        }

        private readonly struct LocalPose
        {
            internal readonly Vector3 Position, Scale;
            internal readonly Quaternion Rotation;

            internal LocalPose(Transform bone)
            {
                Position = bone != null ? bone.localPosition : Vector3.zero;
                Scale = bone != null ? bone.localScale : Vector3.one;
                Rotation = bone != null ? bone.localRotation : Quaternion.identity;
            }
        }

        // Called before Animator evaluates the next frame and on every cancellation.
        // Restore only components still owned by this overlay; an animation/crossfade
        // or a new caller may already have written the next authored pose.
        internal void RestoreBeforeAnimation()
        {
            if (!hasPose)
                return;
            for (int i = 0; i < bones.Length; ++i)
            {
                var bone = bones[i];
                if (bone == null)
                    continue;
                if ((bone.localPosition - applied[i].Position).sqrMagnitude <= 1e-10f)
                    bone.localPosition = baseline[i].Position;
                if ((bone.localScale - applied[i].Scale).sqrMagnitude <= 1e-10f)
                    bone.localScale = baseline[i].Scale;
                if (1f - Mathf.Abs(Quaternion.Dot(bone.localRotation, applied[i].Rotation)) <= 1e-7f)
                    bone.localRotation = baseline[i].Rotation;
            }
            hasPose = false;
        }

        internal void Reset() => RestoreBeforeAnimation();

        internal void Draw(BigMouth.State state, float normalized)
        {
            if (actor == null ||
                state is not (BigMouth.State.Telegraph or BigMouth.State.Attack or BigMouth.State.Recovery))
            {
                Reset();
                return;
            }
            // The caller freezes normalized time during pause. Sampling the same
            // value twice is idempotent and never applies the overlay cumulatively.
            RestoreBeforeAnimation();

            float t = Mathf.Clamp01(normalized);
            float brace, inflation, bow, jawGap, jawWeight, shiver = 0f, recoil = 0f;
            switch (state)
            {
                case BigMouth.State.Telegraph:
                    // Gather weight over the knuckles before the room starts to move.
                    brace = Ease(.10f, .86f, t);
                    inflation = .088f * brace;
                    bow = 13f * brace - 4f * Mathf.Sin(Mathf.PI * t) * (1f - brace);
                    jawGap = Mathf.Lerp(-9f, 27f, brace);
                    jawWeight = Ease(.08f, .78f, t);
                    break;
                case BigMouth.State.Attack:
                    // Hold an immense open mouth rather than reusing the short
                    // scream's pulse. The chest fills, then closes the intake.
                    float snapTell = Ease(.73f, .875f, t);
                    float snap = Ease(.875f, .906f, t);
                    recoil = Ease(.90f, .94f, t) * (1f - Ease(.94f, 1f, t));
                    brace = Mathf.Lerp(1f, .48f, Ease(.77f, 1f, t));
                    float appetite = 1f - Ease(.70f, .84f, t);
                    shiver = Mathf.Sin(2f * Mathf.PI * 6.4f * t) * appetite;
                    inflation = (.088f + .026f * Ease(.08f, .42f, t)) * (1f - Ease(.73f, .93f, t)) -
                        .022f * recoil;
                    bow = 13f + 6f * Ease(.15f, .60f, t) - 7f * Ease(.87f, 1f, t) + 10f * recoil;
                    jawGap = Mathf.Lerp(Mathf.Lerp(27f + 1.5f * shiver, 11f, snapTell), -26f, snap);
                    jawWeight = 1f;
                    break;
                default:
                    brace = .48f * (1f - Ease(0f, .72f, t));
                    inflation = -.015f * (1f - Ease(0f, .45f, t));
                    bow = 12f * (1f - Ease(0f, .76f, t));
                    jawGap = -26f;
                    jawWeight = 1f - Ease(0f, .53f, t);
                    break;
            }

            // Arm/shoulder corrections use the unmodified knuckle positions so
            // the four-point silhouette stays planted while the heavy chest swells.
            Vector3 leftContact = left != null ? left.TransformPoint(leftPalm) : Vector3.zero;
            Vector3 rightContact = right != null ? right.TransformPoint(rightPalm) : Vector3.zero;
            for (int i = 0; i < bones.Length; ++i)
                baseline[i] = new LocalPose(bones[i]);

            if (trunk != null)
            {
                trunk.localScale = Vector3.Scale(trunk.localScale,
                    new Vector3(1f + inflation, 1f + inflation * .82f, 1f + inflation * .9f));
                Turn(trunk, actor.right, -5f * brace + 3f * recoil);
                Turn(trunk, actor.forward, 1.4f * shiver);
                // The old coat hem is partly weighted to Trunk close to the floor.
                // Lift that parent as it expands, not the physical root or feet.
                trunk.position += actor.up * (Mathf.Max(0f, inflation) * 1.29f + .075f * brace);
            }

            if (head != null)
            {
                Turn(head, actor.right, bow + 1.2f * shiver);
                Turn(head, actor.forward, 2.2f * shiver + 2.6f * brace);
                head.position += actor.forward * (.105f * brace - .08f * recoil)
                    - actor.up * (.055f * brace);
            }
            SetJawGap(jawGap, jawWeight);

            BraceArm(left, leftPalm, leftContact, -1f, brace, shiver, recoil);
            BraceArm(right, rightPalm, rightContact, 1f, brace, -shiver, recoil);
            SqueezeEye(eyeLeft, .16f * brace + .12f * recoil);
            SqueezeEye(eyeRight, .11f * brace + .14f * recoil);
            for (int i = 0; i < bones.Length; ++i)
                applied[i] = new LocalPose(bones[i]);
            hasPose = true;
        }

        private void SetJawGap(float gap, float weight)
        {
            if (jaw == null || head == null || weight <= 0f)
                return;

            // Both authored bones have the same bind orientation. Read their
            // signed relative hinge angle, instead of assuming Unity's imported
            // local forward/up convention or adding gape to the previous frame.
            Vector3 axis = actor.right;
            Vector3 reference = Vector3.ProjectOnPlane(head.up, axis);
            Vector3 moving = Vector3.ProjectOnPlane(jaw.up, axis);
            if (reference.sqrMagnitude < .04f || moving.sqrMagnitude < .04f)
            {
                reference = Vector3.ProjectOnPlane(head.forward, axis);
                moving = Vector3.ProjectOnPlane(jaw.forward, axis);
            }
            if (reference.sqrMagnitude < .001f || moving.sqrMagnitude < .001f)
                return;
            float current = Vector3.SignedAngle(reference, moving, axis);
            float correction = Mathf.Clamp(Mathf.DeltaAngle(current, gap), -58f, 58f);
            Turn(jaw, axis, correction * weight);
        }

        private void BraceArm(Transform arm, Vector3 palm, Vector3 contact,
            float fallbackSide, float brace, float shiver, float recoil)
        {
            if (arm == null)
                return;
            float x = actor.InverseTransformPoint(arm.position).x;
            float side = Mathf.Abs(x) > .1f ? Mathf.Sign(x) : fallbackSide;
            Turn(arm, actor.forward, side * (7.5f * brace + 1.6f * shiver));
            Turn(arm, actor.right, -3f * brace + 6.5f * recoil + shiver);
            Vector3 desired = contact + actor.right * (side * .085f * brace) -
                actor.forward * (.055f * brace) + actor.up * (.05f * brace);
            // Limit the shoulder correction: mostly floor-height adjustment, not
            // a new IK solver or an oversized reach outside the current hitbox.
            Vector3 delta = desired - arm.TransformPoint(palm);
            arm.position += Vector3.ClampMagnitude(delta, .38f);
        }

        private static void SqueezeEye(Transform eye, float amount)
        {
            if (eye != null)
                eye.localScale *= 1f - Mathf.Clamp(amount, 0f, .27f);
        }

        private static void Turn(Transform joint, Vector3 axis, float degrees)
        {
            joint.rotation = Quaternion.AngleAxis(degrees, axis) * joint.rotation;
        }

        private static float Ease(float from, float to, float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
        }
    }
}
