using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FamilyPortrait.Editor
{
    public static class IntroAuthoredBed
    {
        private const string RoomScene = "Assets/_Game/Scenes/Childhood.unity";
        private const string PrefabPath = "Assets/_Game/Art/Environment/AdamBedroomBed/AdamBedroomBed.prefab";
        public const string VisualName = "Adam bedroom bed - authored visual";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(RoomScene);
            ApplyToScene(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the shared bedroom.");
        }

        public static void ApplyToScene(Scene scene)
        {
            if (scene.path != RoomScene)
                throw new ArgumentException("Expected the shared Childhood scene.", nameof(scene));
            var room = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name == "Apartment \u00B7 adult bedroom");
            var oldBed = room.Find("Bed");
            var oldThrow = room.Find("Bedroom \u00B7 interior finish/Wool blanket over mattress edge");
            var collider = oldBed != null ? oldBed.GetComponent<BoxCollider>() : null;
            if (collider == null || oldThrow == null)
                throw new InvalidOperationException("The legacy bed footprint or throw is missing.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || prefab.transform.Find("SitAnchor") == null)
                throw new IOException("The authored bed or its sitting anchor is missing.");
            var model = room.Find(VisualName);
            if (model == null)
                model = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, room)).transform;
            model.name = VisualName;

            // Match the existing sitting beat and collision surface without retiming Adam.
            // The authored anchor faces out from the bed's long side.
            Vector3 authoredSeat = model.Find("SitAnchor").localPosition;
            float oldBedTop = room.InverseTransformPoint(oldBed.TransformPoint(
                collider.center + Vector3.up * (collider.size.y * .5f))).y;
            Quaternion angle = Quaternion.Euler(0, 90, 0);
            Vector3 scale = new(.97f, oldBedTop / authoredSeat.y, 1f);
            Vector3 targetSeat = new(11.24f, oldBedTop, -.94f);
            model.localScale = scale;
            model.SetLocalPositionAndRotation(targetSeat - angle * Vector3.Scale(authoredSeat, scale), angle);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);

            // Keep the existing gameplay collision and all shared-room bindings.
            foreach (var renderer in oldBed.GetComponentsInChildren<Renderer>(true)
                     .Concat(oldThrow.GetComponentsInChildren<Renderer>(true)))
            {
                renderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            foreach (var extra in model.GetComponentsInChildren<Collider>(true))
            {
                extra.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(extra);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"FP_INTRO_AUTHORED_BED installed; seat in bedroom coordinates {room.InverseTransformPoint(model.Find("SitAnchor").position):F3}");
        }
    }
}