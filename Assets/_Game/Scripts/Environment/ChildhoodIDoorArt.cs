using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    internal enum ChildhoodIDoorStyle { Ordinary, Boss, Shop, Treasure, Challenge }

    // One skin per graph edge. The two generated room modules are physically
    // separate, but the same connection should never change its identity when
    // traversed backwards. Secret doors reveal only their ordinary doorway.
    internal static class ChildhoodIDoorArt
    {
        private const string Root = "ChildhoodIDoors/";
        internal static ChildhoodIDoorStyle ForConnection(RoomKind first, RoomKind second)
        {
            if (first == RoomKind.Secret || second == RoomKind.Secret) return ChildhoodIDoorStyle.Ordinary;
            if (first == RoomKind.Boss || second == RoomKind.Boss) return ChildhoodIDoorStyle.Boss;
            if (first == RoomKind.Treasure || second == RoomKind.Treasure) return ChildhoodIDoorStyle.Treasure;
            if (first == RoomKind.Shop || second == RoomKind.Shop) return ChildhoodIDoorStyle.Shop;
            if (first == RoomKind.Challenge || second == RoomKind.Challenge) return ChildhoodIDoorStyle.Challenge;
            return ChildhoodIDoorStyle.Ordinary;
        }

        // Match the existing two authored visual slots atomically. Do not replace
        // the door prefab, moving hinge, BoxCollider, lockIndicator, audio source,
        // frame colliders, sill, recess or wall infill. The side's original cutaway
        // remains a real cut model; a full header cannot cover Adam on the south.
        internal static bool TryInstall(RoomDoor door, ChildhoodIDoorStyle style)
        {
            if (!door || !door.Leaf) return false;
            MeshFilter leaf = null, frame = null;
            bool cut = false, cutFrame = false;
            foreach (var filter in door.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name is "Door Mesh" or "DoorCut Mesh")
                {
                    if (leaf) return false;
                    leaf = filter;
                    cut = filter.name == "DoorCut Mesh";
                }
                else if (filter.name is "DoorFrame Mesh" or "DoorFrameCut Mesh")
                {
                    if (frame) return false;
                    frame = filter;
                    cutFrame = filter.name == "DoorFrameCut Mesh";
                }
            }
            if (!leaf || !frame || cut != cutFrame ||
                !leaf.transform.IsChildOf(door.Leaf.transform))
                return false;

            string directory = Root + style + "/";
            if (!TryVisual(leaf, directory + (cut ? "LeafCut" : "Leaf"), out var leafMesh, out var leafMaterials, out var leafScale) ||
                !TryVisual(frame, directory + (cut ? "FrameCut" : "Frame"), out var frameMesh, out var frameMaterials, out var frameScale))
                return false;
            leaf.transform.localScale = leafScale;
            leaf.sharedMesh = leafMesh;
            leaf.GetComponent<MeshRenderer>().sharedMaterials = leafMaterials;
            frame.transform.localScale = frameScale;
            frame.sharedMesh = frameMesh;
            frame.GetComponent<MeshRenderer>().sharedMaterials = frameMaterials;
            return true;
        }

        private static bool TryVisual(MeshFilter original, string path, out Mesh mesh, out Material[] materials, out Vector3 scale)
        {
            mesh = null;
            materials = null;
            scale = Vector3.one;
            if (!original.sharedMesh || !original.TryGetComponent<MeshRenderer>(out _)) return false;
            var model = Resources.Load<GameObject>(path);
            if (!model) return false;
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 1 || !filters[0].sharedMesh ||
                !filters[0].TryGetComponent<MeshRenderer>(out var renderer))
                return false;

            // Legacy and custom FBX share their hinge pivot, imported X-axis
            // rotation and zero mesh-child translation; Blender FBX expresses
            // its unit conversion as a 100x mesh-child scale. Preserve that
            // authored uniform scale on the *visual* child only, never on a
            // collider/hinge. Compare both envelopes after their actual scale.
            Transform source = filters[0].transform;
            if ((source != model.transform && source.parent != model.transform) || original.transform.childCount != 0 || original.GetComponent<Collider>() ||
                Quaternion.Angle(original.transform.localRotation, source.localRotation) > .01f ||
                Vector3.Distance(original.transform.localPosition, source.localPosition) > .001f)
                return false;
            Vector3 importedScale = source.localScale;
            if (importedScale.x <= 0f || Mathf.Abs(importedScale.x - importedScale.y) > .001f ||
                Mathf.Abs(importedScale.x - importedScale.z) > .001f)
                return false;
            Bounds previous = original.sharedMesh.bounds, next = filters[0].sharedMesh.bounds;
            Vector3 previousScale = original.transform.localScale;
            if (Vector3.Distance(Vector3.Scale(previous.center, previousScale), Vector3.Scale(next.center, importedScale)) > .005f ||
                Vector3.Distance(Vector3.Scale(previous.size, previousScale), Vector3.Scale(next.size, importedScale)) > .005f)
                return false;
            var finish = renderer.sharedMaterials;
            if (finish.Length != filters[0].sharedMesh.subMeshCount || finish.Length == 0)
                return false;
            foreach (var material in finish)
                if (!material || !material.shader || material.shader.name == "Hidden/InternalErrorShader")
                    return false;
            scale = importedScale;
            mesh = filters[0].sharedMesh;
            materials = finish;
            return true;
        }
    }
}
