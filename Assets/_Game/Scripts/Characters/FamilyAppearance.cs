using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    /// <summary>Keeps the original Timeline skeleton as the source for the new visible relatives.</summary>
    [DisallowMultipleComponent]
    public sealed class FamilyAppearance : MonoBehaviour
    {
        public enum Relative { Elena, Viktor, Sonya }

        [SerializeField] private Relative relative;

        private GameObject visual;
        private Transform sourceHead, sourceJaw, targetHead, targetJaw;
        private Quaternion headBind, jawBind;
        private (SkinnedMeshRenderer renderer, int shape)[] mouthShapes =
            Array.Empty<(SkinnedMeshRenderer, int)>();
        private const float AuthoredSpeechPitch = 5.3f;
        private const float FullSpeechJawPitch = 9f;
        private (Transform bone, Quaternion rotation)[] bind;
        private (Transform from, Transform to, Transform bone, Transform end)[] links;
        private Renderer[] originals;
        private bool[] visibility;

        private void Start()
        {
            GameObject model = Resources.Load<GameObject>($"FamilyV42/{relative}");
            if (model == null)
            {
                Debug.LogWarning($"Family model is missing: {relative}.", this);
                return;
            }

            originals = GetComponentsInChildren<Renderer>(true);
            visibility = originals.Select(item => item.forceRenderingOff).ToArray();
            visual = Instantiate(model, transform, false);
            visual.name = relative + " · visual";
            var target = new Dictionary<string, Transform>();
            foreach (Transform item in visual.GetComponentsInChildren<Transform>(true))
                target.TryAdd(item.name, item);

            if (!TryBind(target))
            {
                Debug.LogWarning($"Could not bind the appearance of {relative}; using the original.", this);
                Destroy(visual);
                visual = null;
                return;
            }

            foreach (Animator animator in visual.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            foreach (SkinnedMeshRenderer item in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                item.updateWhenOffscreen = true;
            foreach (Renderer item in originals)
                item.forceRenderingOff = true;

            SyncPose();
        }

        private bool TryBind(Dictionary<string, Transform> target)
        {
            sourceHead = transform.Find("Head");
            sourceJaw = sourceHead != null ? sourceHead.Find("Jaw") : null;
            if (sourceHead == null || !target.TryGetValue("Head", out targetHead) ||
                !target.TryGetValue("Jaw", out targetJaw) ||
                !target.TryGetValue("LeftUpLeg", out var leftHip) || !target.TryGetValue("RightUpLeg", out var rightHip) ||
                !target.TryGetValue("LeftFoot", out var leftFoot) || !target.TryGetValue("LeftToeBase", out var leftToe) ||
                !target.TryGetValue("RightFoot", out var rightFoot) || !target.TryGetValue("RightToeBase", out var rightToe))
                return false;

            // The authored actor faces along local -Z.
            var toe = transform.InverseTransformVector(leftToe.position - leftFoot.position + rightToe.position - rightFoot.position);
            toe.y = 0f;
            if (toe.sqrMagnitude < .00001f)
                return false;
            // Turning around must keep the rig upright even when its forward axis is exactly opposite.
            float yaw = Vector3.SignedAngle(toe, Vector3.back, Vector3.up);
            visual.transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * visual.transform.localRotation;
            var hip = transform.InverseTransformPoint((leftHip.position + rightHip.position) * .5f);
            if (hip.y < .5f || hip.y > 1.3f)
                return false;
            // Keep the seat and floor at the authored height, without changing actor or camera keys.
            float scale = .862f / hip.y;
            visual.transform.localScale *= scale;
            visual.transform.localPosition += new Vector3(-hip.x * scale, 0f, .015f - hip.z * scale);

            var mapping = new List<(Transform from, Transform to, Transform bone, Transform end)>();
            // Assign by place in the actor frame, not by whether the old rig names the left of the screen
            // or the character's anatomical left.
            string negative = transform.InverseTransformPoint(leftHip.position).x < 0f ? "Left" : "Right";
            string positive = negative == "Left" ? "Right" : "Left";
            foreach (var (source, side) in new[] { ("Left", negative), ("Right", positive) })
            {
                string upper = source + " shoulder";
                string elbow = upper + "/" + source + " elbow";
                string hand = elbow + "/" + source + " hand";
                string thigh = source + " hip";
                string knee = thigh + "/" + source + " knee";
                if (!Link(upper, elbow, side + "Arm", side + "ForeArm") ||
                    !Link(elbow, hand, side + "ForeArm", side + "Hand") ||
                    !Link(thigh, knee, side + "UpLeg", side + "Leg") ||
                    !Link(knee, knee + "/Foot", side + "Leg", side + "Foot"))
                    return false;
            }

            links = mapping.ToArray();
            bind = target.Values.Select(item => (item, item.localRotation)).ToArray();
            headBind = Quaternion.Inverse(transform.rotation) * targetHead.rotation;
            jawBind = targetJaw.localRotation;

            var renderers = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var shapes = new List<(SkinnedMeshRenderer renderer, int shape)>();
            foreach (var renderer in renderers)
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh == null)
                    continue;
                for (int i = 0; i < mesh.blendShapeCount; ++i)
                {
                    string name = mesh.GetBlendShapeName(i);
                    if (name == "MouthOpen" || name.EndsWith(".MouthOpen", StringComparison.Ordinal))
                        shapes.Add((renderer, i));
                }
            }
            mouthShapes = shapes.ToArray();
            return renderers.Length > 0;

            bool Link(string from, string to, string bone, string end)
            {
                Transform start = transform.Find(from), finish = transform.Find(to);
                if (start == null || finish == null || !target.TryGetValue(bone, out var a) ||
                    !target.TryGetValue(end, out var b))
                    return false;
                mapping.Add((start, finish, a, b));
                return true;
            }
        }

        private void LateUpdate()
        {
            if (visual != null && links != null)
                SyncPose();
        }

        private void SyncPose()
        {
            foreach (var (bone, rotation) in bind)
                bone.localRotation = rotation;
            foreach (var (from, to, bone, end) in links)
            {
                Vector3 a = end.position - bone.position;
                Vector3 b = to.position - from.position;
                if (a.sqrMagnitude > .000001f && b.sqrMagnitude > .000001f)
                    bone.rotation = Quaternion.FromToRotation(a, b) * bone.rotation;
            }

            targetHead.rotation = sourceHead.rotation * headBind;
            if (sourceJaw != null)
            {
                float pitch = Mathf.DeltaAngle(0f, sourceJaw.localEulerAngles.x);
                if (mouthShapes.Length > 0)
                {
                    // The proxy jaw still carries the authored 25 Hz speech envelope.
                    // Use the sculpt for visible lip separation; the separate jaw
                    // rotation follows at the same strength for the lower teeth.
                    float opening = Mathf.InverseLerp(.25f, AuthoredSpeechPitch, -pitch);
                    foreach (var (renderer, shape) in mouthShapes)
                        renderer.SetBlendShapeWeight(shape, 100f * opening);
                    pitch = -FullSpeechJawPitch * opening;
                }
                targetJaw.rotation = Quaternion.AngleAxis(pitch, sourceHead.right) *
                    (targetJaw.parent.rotation * jawBind);
            }
        }

        private void OnDestroy()
        {
            if (visual == null || links == null)
                return;
            for (int i = 0; i < originals.Length; i++)
                if (originals[i] != null)
                    originals[i].forceRenderingOff = visibility[i];
            Destroy(visual);
        }
    }
}
