using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Environment
{
    // Visual-only substitutions for the fitted Stage04 furniture roots. The original
    // prefab, authored slot, collider, seed selection and gameplay identity stay intact.
    internal static class ChildhoodIFurnitureArt
    {
        private const string Root = "ChildhoodIFurniture/";
        internal const string VisualName = "Authored furniture visual";
        // Stage04's legacy single-mesh roots use Z-up geometry under a -90° X
        // import rotation. Convert the normal Unity Y-up imported asset into that
        // parent's local basis, keeping the authored slot's yaw and world position.
        private static readonly Quaternion IntoLegacyBasis = Quaternion.Euler(90f, 0f, 0f);

        internal static string ModelPath(string name) => name switch
        {
            "LowDivan" or "DeepArmchair" or "WritingDesk" or "DrawerChest" or
            "IronChildBed" or "BedsideCabinet" or "KitchenRoundTable" or "KitchenSpindleChair" or
            "OpenBookcase" or "Sideboard" or "TelevisionStand" or "DeskSwivelChair" => Root + name + "/Model",
            _ => null
        };

        internal static bool TryInstall(GameObject original)
        {
            if (original == null || !original.activeSelf)
                return false;
            string path = ModelPath(original.name);
            if (path == null || !original.TryGetComponent(out BoxCollider box) ||
                !box.enabled || box.isTrigger)
                return false;
            Transform legacy = original.transform;
            if (legacy.Find(VisualName) != null)
                return true;

            var asset = Resources.Load<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"CHILDHOOD I: missing furniture art {path}; keeping the original model.", original);
                return false;
            }

            GameObject holder = null;
            try
            {
                var oldRenderers = original.GetComponentsInChildren<MeshRenderer>(true);
                holder = new GameObject(VisualName);
                holder.layer = original.layer;
                holder.transform.SetParent(legacy, false);
                var model = Object.Instantiate(asset, holder.transform, false);
                model.name = "Imported furniture geometry";
                model.transform.localPosition = IntoLegacyBasis * asset.transform.localPosition;
                model.transform.localRotation = IntoLegacyBasis * asset.transform.localRotation;
                model.transform.localScale = asset.transform.localScale;
                foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = original.layer;
                // The authored FBX is intentionally geometry only. Reject unexpected
                // colliders (even disabled ones) rather than changing collision layout.
                if (model.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    model.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                    !TryBounds(holder.transform, out Bounds imported) ||
                    !TryFit(imported, new Bounds(box.center, box.size), out Vector3 scale, out Vector3 position))
                {
                    Discard(holder);
                    Debug.LogWarning($"CHILDHOOD I: invalid replacement for {original.name}; keeping the original model.", original);
                    return false;
                }

                holder.transform.localScale = scale;
                holder.transform.localPosition = position;
                // No legacy renderer is touched until the new asset was validated.
                foreach (var renderer in oldRenderers)
                    renderer.enabled = false;
                return true;
            }
            catch (Exception problem)
            {
                Discard(holder);
                Debug.LogWarning($"CHILDHOOD I: furniture replacement skipped for {original.name}: {problem.Message}", original);
                return false;
            }
        }

        // Measurements are in the direct legacy-local, Z-up coordinate space.
        // Tight extent matching also keeps existing objects resting on desks/chests.
        // A bad unit conversion or axis swap must fall back, not distort furniture.
        internal static bool TryFit(Bounds source, Bounds target, out Vector3 scale, out Vector3 position)
        {
            scale = Vector3.one;
            position = Vector3.zero;
            Vector3 a = source.size, b = target.size;
            if (!Finite(a) || !Finite(b) || !Finite(source.center) || !Finite(target.center) ||
                Mathf.Min(a.x, Mathf.Min(a.y, a.z)) < .05f ||
                Mathf.Min(b.x, Mathf.Min(b.y, b.z)) < .05f)
                return false;
            Vector3 ratio = new Vector3(b.x / a.x, b.y / a.y, b.z / a.z);
            if (!Finite(ratio) || ratio.x < .90f || ratio.x > 1.10f ||
                ratio.y < .90f || ratio.y > 1.10f ||
                ratio.z < .90f || ratio.z > 1.10f ||
                (source.center - target.center).sqrMagnitude > .20f * .20f)
                return false;
            scale = ratio;
            position = target.center - Vector3.Scale(source.center, scale);
            return true;
        }

        internal static bool TryBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.forceRenderingOff ||
                    !ActiveWithin(renderer.transform, root) ||
                    !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                var mesh = filter.sharedMesh;
                var mats = renderer.sharedMaterials;
                if (mats.Length < mesh.subMeshCount || mats.Length == 0)
                    return false;
                foreach (var mat in mats)
                    if (mat == null || mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                        return false;
                Matrix4x4 toRoot = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Bounds local = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = toRoot.MultiplyPoint3x4(new Vector3(
                        (corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z));
                    if (!Finite(point))
                        return false;
                    if (!found)
                        bounds = new Bounds(point, Vector3.zero);
                    else
                        bounds.Encapsulate(point);
                    found = true;
                }
            }
            return found;
        }

        private static bool ActiveWithin(Transform node, Transform root)
        {
            for (Transform current = node; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf)
                    return false;
                if (current == root)
                    return true;
            }
            return false;
        }

        private static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
            !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);

        private static void Discard(GameObject holder)
        {
            if (holder == null)
                return;
            holder.name = "Rejected furniture visual";
            holder.SetActive(false);
            if (Application.isPlaying)
                Object.Destroy(holder);
            else
                Object.DestroyImmediate(holder);
        }
    }
}
