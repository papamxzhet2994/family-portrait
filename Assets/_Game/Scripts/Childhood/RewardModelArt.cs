using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Childhood
{
    // Import the authored mesh as a child of the existing pickup pivot. Don't
    // change the catalogue prefab, item ID, collision, icon or reward rules.
    internal static class RewardModelArt
    {
        private const string Root = "RewardModels/";
        private const string InstalledName = "Authored pickup model";

        internal static string ModelPath(string id) => id switch
        {
            "loose_tooth" or "broken_glasses" or "broken_speaker" or
            "mothers_sweater" or "old_backpack" or "last_cookie" or "distortion" or
            "broken_jaw" or "empty_chair" or "family_portrait" or
            "childhood_photograph" or "sister_gift" or
            "chorus" or "delay" or "fuzz" or "overdrive" or "feedback" or
            "octaver" or "resonance" or "tinnitus" or "second_voice" or "white_noise" or
            "happy_birthday" or "independence" or "perfect_child" or "unsent_message" or "not_good_enough" or
            "mute" or "screaming_inside" or "unstable_frequency" => Root + id + "/Model",
            _ => null
        };

        internal static bool TryInstall(string id, Transform pivot)
        {
            string path = ModelPath(id);
            if (path == null || pivot == null)
                return false;
            if (pivot.Find(InstalledName) != null)
                return true; // An already-instantiated template can be cloned.

            GameObject asset = Resources.Load<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"Pickup art {id} is not available at {path}; using its original model.");
                return false;
            }

            GameObject model = null;
            try
            {
                var legacy = pivot.GetComponentsInChildren<Renderer>(true);
                model = Object.Instantiate(asset, pivot, false);
                model.name = InstalledName;
                model.transform.localPosition = Vector3.zero;
                // Artists export the front along +Z; typical gameplay viewpoint is
                // on the -Z side. The original tilted pivot remains the art anchor.
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                model.transform.localScale = Vector3.one;

                // A missing/unusable import must not remove the original item art.
                var meshes = model.GetComponentsInChildren<MeshRenderer>(true);
                bool visible = false;
                Bounds footprint = default;
                foreach (var renderer in meshes)
                {
                    if (!renderer.enabled || renderer.forceRenderingOff ||
                        !ActiveUnder(renderer.transform, model.transform) ||
                        !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                        continue;
                    var materials = renderer.sharedMaterials;
                    bool valid = materials.Length >= filter.sharedMesh.subMeshCount && materials.Length > 0;
                    foreach (var material in materials)
                        valid &= material != null && material.shader != null &&
                            material.shader.name != "Hidden/InternalErrorShader";
                    if (!valid)
                    {
                        Debug.LogWarning($"Pickup art {id} has a missing material; using its original model.");
                        Discard(model);
                        return false;
                    }
                    var bounds = filter.sharedMesh.bounds;
                    // Validate the actual imported scale in the pickup's
                    // own coordinate space, including nested FBX transforms.
                    for (int corner = 0; corner < 8; ++corner)
                    {
                        Vector3 local = new Vector3(
                            (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                            (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                            (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                        Vector3 point = pivot.InverseTransformPoint(renderer.transform.TransformPoint(local));
                        if (!visible) footprint = new Bounds(point, Vector3.zero);
                        else footprint.Encapsulate(point);
                        visible = true;
                    }
                }
                if (!visible || !ReasonableFootprint(footprint))
                {
                    Debug.LogWarning($"Pickup art {id} has no usable small-scale geometry; using its original model.");
                    Discard(model);
                    return false;
                }

                // Preserve a collision-free, rendering-only import.
                foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
                foreach (Renderer renderer in legacy)
                    renderer.enabled = false;
                return true;
            }
            catch (Exception problem)
            {
                Discard(model);
                Debug.LogWarning($"Pickup model {id} kept its original art: {problem.Message}");
                return false;
            }
        }

        private static bool ActiveUnder(Transform node, Transform model)
        {
            for (Transform current = node; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf)
                    return false;
                if (current == model)
                    return true;
            }
            return false;
        }

        // Intentionally generous: a small pickup may be thin or tall, but
        // a centimetre/metre conversion error must never fill the room.
        internal static bool ReasonableFootprint(Bounds bounds)
        {
            Vector3 size = bounds.size, center = bounds.center;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            return longest >= .10f && longest <= 1.25f && center.sqrMagnitude <= .55f * .55f &&
                !float.IsNaN(longest) && !float.IsInfinity(longest);
        }

        private static void Discard(GameObject model)
        {
            if (model == null)
                return;
            model.name = "Rejected pickup import";
            model.SetActive(false);
            if (Application.isPlaying)
                Object.Destroy(model);
            else
                Object.DestroyImmediate(model);
        }
    }
}
