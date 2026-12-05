using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    // One skin is shared by the Young Man prefab, the showcase and every Intro pose.
    // The gameplay prefab may override the controller without touching Timeline.
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class AdamAppearance : MonoBehaviour
    {
        [SerializeField] private GameObject playableModel;
        [SerializeField] private RuntimeAnimatorController playableController;
        [SerializeField] private AdamMutationMounts mutationMounts;
        [SerializeField] private GameObject wornHeadphones;

        public bool IsPlayableVariant => playableModel != null;

        private void Awake()
        {
            if (!TryInstall(out var error) && IsPlayableVariant)
                Debug.LogWarning("Adam appearance was not replaced: " + error, this);
        }

        // Also called on an isolated prefab copy by the editor validator.
        public bool TryInstall(out string error)
        {
            var model = playableModel;
            if (model == null)
                return Fail("body model is missing", out error);

            SkinnedMeshRenderer body = FindBody(GetComponentsInChildren<SkinnedMeshRenderer>(true));
            var sources = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedMeshRenderer source = FindBody(sources);
            if (source == null || source.sharedMesh == null || body == null)
                return Fail("the Body renderer is missing", out error);

            var originals = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var controllerTarget = playableController != null ? GetComponentInChildren<Animator>(true) : null;
            if (playableController != null && controllerTarget == null)
                return Fail("the Animator is missing", out error);

            var existing = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (Transform bone in body.bones)
                if (bone != null)
                    existing[bone.name] = bone;
            if (body.rootBone != null)
                existing[body.rootBone.name] = body.rootBone;

            var ready = new List<(SkinnedMeshRenderer source, Transform[] bones, Transform root)>();
            foreach (var renderer in sources)
            {
                if (renderer.sharedMesh == null || renderer.rootBone == null ||
                    !existing.TryGetValue(renderer.rootBone.name, out var root))
                    return Fail("mesh/root bone mismatch on " + renderer.name, out error);
                Transform[] from = renderer.bones;
                var bones = new Transform[from.Length];
                for (int i = 0; i < from.Length; ++i)
                    if (from[i] == null || !existing.TryGetValue(from[i].name, out bones[i]))
                        return Fail("unmapped skin bone on " + renderer.name, out error);
                ready.Add((renderer, bones, root));
            }

            var details = body.transform.Find("Adam · playable details");
            if (details != null)
            {
                // Repeated validation must not stack duplicate trim objects.
                error = "appearance already installed";
                return false;
            }

            SkinnedMeshRenderer neck = Array.Find(originals, item => item.name == "Neck_Headphones");
            if (neck == null)
                return Fail("the original Timeline-bound Neck_Headphones renderer is missing", out error);

            foreach (var skin in ready)
            {
                SkinnedMeshRenderer target = body;
                if (skin.source.name == "Neck_Headphones")
                {
                    // Same object and path, so ToggleHeadphones and the Intro tracks keep working.
                    target = neck;
                }
                else if (skin.source != source)
                {
                    if (details == null)
                    {
                        var root = new GameObject("Adam · playable details");
                        root.transform.SetParent(body.transform, false);
                        details = root.transform;
                    }
                    var part = new GameObject(skin.source.name) { layer = body.gameObject.layer };
                    part.transform.SetParent(details, false);
                    target = part.AddComponent<SkinnedMeshRenderer>();
                    target.shadowCastingMode = body.shadowCastingMode;
                    target.receiveShadows = body.receiveShadows;
                    target.lightProbeUsage = body.lightProbeUsage;
                }

                target.sharedMesh = skin.source.sharedMesh;
                target.sharedMaterials = skin.source.sharedMaterials;
                target.bones = skin.bones;
                target.rootBone = skin.root;
                target.localBounds = skin.source.localBounds;
            }

            // The scene's authored worn / handheld copies are rigid children of head/hand mounts.
            // Replace visual geometry only; never change their visibility, position or timing.
            if (wornHeadphones != null)
            {
                foreach (Transform item in GetComponentsInChildren<Transform>(true))
                {
                    if (item.name != "Red wired headphones · worn" &&
                        !item.name.StartsWith("Адам · снимает наушники", StringComparison.Ordinal) &&
                        !item.name.StartsWith("Адам · поднимает наушники", StringComparison.Ordinal))
                        continue;
                    AdamHeadsetView.Replace(item, wornHeadphones);
                }
            }

            if (playableController != null)
                controllerTarget.runtimeAnimatorController = playableController;
            if (mutationMounts != null)
                mutationMounts.Bind(body);

            error = null;
            return true;
        }

        private static SkinnedMeshRenderer FindBody(SkinnedMeshRenderer[] renderers)
        {
            foreach (var renderer in renderers)
                if (renderer.name == "Body")
                    return renderer;
            return null;
        }

        private static bool Fail(string detail, out string error)
        {
            error = detail;
            return false;
        }
    }
}
