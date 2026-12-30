using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Only the old static-archive prefab is edited. The room, old anchors,
    // component IDs, gameplay components and unrelated art remain intact.
    internal static class ChildhoodIIStaticArchiveArt
    {
        private const string Room = "Assets/_Game/Floors/ChildhoodII/Rooms/ch2-static-archive.prefab";
        private const string CRT = "Assets/_Game/Resources/ChildhoodIFurniture/FamilyCRT/Model.prefab";
        private const string Stand = "Assets/_Game/Resources/ChildhoodIFurniture/TelevisionStand/Model.fbx";
        private const string Glass = "Assets/_Game/Floors/ChildhoodII/SetDressing/FP_CH2_ArchiveCRT_Glass.mat";
        private const string NewRoot = "Fitted archive CRT ";
        private static readonly string[] OldNames = { "Bent TV trolley", "Monitor casing", "Clouded CRT glass", "Dead scan line" };

        // Incremental editor entry point: no full dressing regeneration needed.
        public static void RebuildLegacyRoom()
        {
            var room = PrefabUtility.LoadPrefabContents(Room);
            try
            {
                Apply(room.transform);
                PrefabUtility.SaveAsPrefabAsset(room, Room);
            }
            finally { PrefabUtility.UnloadPrefabContents(room); }
            AssetDatabase.SaveAssets();
        }

        internal static void Apply(Transform room)
        {
            Transform set = room.Find("Authored set");
            Transform motif = room.Find("Cold wall of CRT ghosts");
            if (set == null || motif == null)
                throw new InvalidOperationException("Static archive authored roots missing.");
            var old = set.Cast<Transform>().Where(t => OldNames.Contains(t.name)).ToArray();
            var cases = old.Where(t => t.name == "Monitor casing").OrderBy(t => t.localPosition.x).ToArray();
            var prints = motif.Cast<Transform>().Where(t => t.name.StartsWith("Calibrated phosphor ", StringComparison.Ordinal)).ToArray();
            if (cases.Length != 4 || old.Length != 24 || prints.Length != 4)
                throw new InvalidOperationException("Static archive original fixture inventory changed.");
            var crt = AssetDatabase.LoadAssetAtPath<GameObject>(CRT);
            var stand = AssetDatabase.LoadAssetAtPath<GameObject>(Stand);
            var glass = AssetDatabase.LoadAssetAtPath<Material>(Glass);
            if (!crt || !stand || !glass || !Inert(crt) || !Inert(stand))
                throw new InvalidOperationException("Approved archive furniture missing or not static.");
            foreach (Transform previous in set.Cast<Transform>().Where(t => t.name.StartsWith(NewRoot, StringComparison.Ordinal)).ToArray())
                Object.DestroyImmediate(previous.gameObject);
            for (int i = 0; i < cases.Length; ++i)
            {
                var oldCase = cases[i];
                var node = new GameObject(NewRoot + (i + 1)).transform;
                node.SetParent(set, false);
                node.localPosition = new Vector3(oldCase.localPosition.x, 0f, oldCase.localPosition.z);
                node.localRotation = oldCase.localRotation;
                var television = Clone(crt, node, "FamilyCRT");
                var table = Clone(stand, node, "TelevisionStand");
                var screen = television.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "ScreenGlass");
                var cabinet = television.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Cabinet");
                Bounds sb = BoundsIn(television.transform, new[] { screen.GetComponent<MeshFilter>() });
                Bounds cb = BoundsIn(television.transform, new[] { cabinet.GetComponent<MeshFilter>() });
                float depth = sb.center.z - cb.center.z;
                if (Mathf.Abs(depth) < .05f)
                    throw new InvalidOperationException("Imported CRT screen axis could not be determined.");
                // The old casing has +Z face. Native CRT usually faces -Z;
                // derive its actual imported screen direction to avoid FBX axis guesses.
                if (depth < 0f)
                    node.localRotation *= Quaternion.Euler(0f, 180f, 0f);
                screen.sharedMaterial = glass;
                Fit(table.transform, node, new Vector3(1.40f, .80f, .86f), 0f);
                Fit(television.transform, node, new Vector3(1.20f, .96f, .75f), .80f);
            }
            // Only hide old renderers; preserve all original object/transform IDs
            // and other authored art. The motif lives on the actual curved glass.
            foreach (var legacy in old.Concat(prints))
                foreach (var renderer in legacy.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;
        }

        private static bool Inert(GameObject art) =>
            art.GetComponentsInChildren<Component>(true).All(c =>
                c is Transform || c is MeshFilter || c is MeshRenderer);

        private static GameObject Clone(GameObject source, Transform parent, string name)
        {
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            if (!copy) throw new InvalidOperationException("Cannot instantiate approved archive art.");
            copy.name = name;
            copy.transform.localPosition = Vector3.zero;
            // Keep the prefab/FBX root rotation and scale from the native import.
            int layer = LayerMask.NameToLayer("EnvironmentDecoration");
            foreach (var t in copy.GetComponentsInChildren<Transform>(true))
                if (layer >= 0) t.gameObject.layer = layer;
            foreach (var r in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return copy;
        }

        private static Bounds BoundsIn(Transform frame, MeshFilter[] filters)
        {
            bool first = true;
            Bounds result = default;
            foreach (var filter in filters)
            {
                if (!filter.sharedMesh) throw new InvalidOperationException("Missing archive mesh.");
                Bounds b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; ++i)
                {
                    Vector3 p = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 q = frame.InverseTransformPoint(filter.transform.TransformPoint(p));
                    if (first) { result = new Bounds(q, Vector3.zero); first = false; }
                    else result.Encapsulate(q);
                }
            }
            if (first) throw new InvalidOperationException("Empty archive furniture.");
            return result;
        }

        private static void Fit(Transform model, Transform frame, Vector3 size, float bottom)
        {
            // Scale along the visual parent's axes even if the native FBX root
            // has an import rotation. Keep the approved model hierarchy intact.
            var fit = new GameObject("Grounded fit").transform;
            fit.SetParent(frame, false);
            fit.name = model.name;
            model.name = "Approved model";
            model.SetParent(fit, false);
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            Bounds b = BoundsIn(fit, filters);
            if (Mathf.Min(b.size.x, b.size.y, b.size.z) < .001f)
                throw new InvalidOperationException("Invalid archive art bounds.");
            fit.localScale = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
            fit.localPosition = new Vector3(-b.center.x * fit.localScale.x,
                bottom - b.min.y * fit.localScale.y, -b.center.z * fit.localScale.z);
        }
    }
}
