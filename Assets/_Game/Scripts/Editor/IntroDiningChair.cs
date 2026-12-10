using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    /// <summary>Replaces only the render geometry, keeping the Timeline's original chair targets.</summary>
    public static class IntroDiningChair
    {
        private const string Scene = "Assets/_Game/Scenes/Intro.unity";
        private const string Prefab = "Assets/_Game/Art/Environment/DiningChair/FamilyDiningChair.prefab";
        public const string VisualName = "Family dining chair - fitted visual";

        [MenuItem("Family Portrait/Cinematics/Install dining chair model")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Scene);
            var chairs = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name.StartsWith("Walnut dining chair", StringComparison.Ordinal)).ToArray();
            if (chairs.Length != 7) throw new InvalidOperationException($"Expected seven animated-set chair roots, got {chairs.Length}.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab) throw new IOException("Missing FamilyDiningChair prefab.");
            var raw = prefab.GetComponent<MeshFilter>().sharedMesh.bounds;
            Debug.Log($"FP_CHAIR_MESH {raw.min.ToString("F4")} .. {raw.max.ToString("F4")}");
            if (raw.size.x < .40f || raw.size.x > .53f || raw.size.y < .84f || raw.size.y > 1f ||
                raw.size.z < .46f || raw.size.z > .65f || raw.center.z < .010f)
                throw new InvalidOperationException("Chair export has unexpected scale or front/back orientation.");
            foreach (var chair in chairs)
            {
                if (chair.Find(VisualName)) continue;
                foreach (Transform original in chair)
                {
                    if (original.TryGetComponent(out Renderer renderer))
                    {
                        renderer.enabled = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    }
                }
                var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, chair);
                item.name = VisualName;
                // Blender's cushion reaches 0.478 m; the actor poses use the existing 0.505 m seat.
                var visual = item.transform;
                visual.localScale = new Vector3(1.045f, .505f / .4777f, .87f);
                visual.localPosition = new Vector3(0, -raw.min.y * visual.localScale.y, -.020f);
                visual.localRotation = Quaternion.identity;
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the opening.");
            Debug.Log("FP_INTRO_USER_CHAIR installed seven visuals without replacing any Timeline targets.");
        }
    }
}
