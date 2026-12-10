using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    /// <summary>Keeps the original screen renderer and scene lighting while replacing both meshes.</summary>
    public static class IntroVintageCrt
    {
        private const string Scene = "Assets/_Game/Scenes/Intro.unity";
        private const string Prefab = "Assets/_Game/Art/Environment/VintageCRT/FamilyCRT.prefab";
        public const string CabinetName = "Family CRT - fitted cabinet";

        [MenuItem("Family Portrait/Cinematics/Install vintage television")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Scene);
            var tv = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name=="Woodgrain television");
            var legacyTelevision = tv.parent.parent.GetComponentsInChildren<Transform>(true)
                .SingleOrDefault(t => t.name == "Sideboard \u00B7 original beveled CRT");
            if (legacyTelevision != null)
            {
                legacyTelevision.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(legacyTelevision.gameObject);
            }
            tv.gameObject.SetActive(true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tv.gameObject);
            var oldGlass = tv.Find("Phosphor glass");
            var oldFilter = oldGlass.GetComponent<MeshFilter>();
            var oldRenderer = oldGlass.GetComponent<MeshRenderer>();
            if (!oldRenderer.sharedMaterial) throw new InvalidOperationException("The intro phosphor material is missing.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab) throw new IOException("Missing FamilyCRT prefab.");
            var existing = tv.Find(CabinetName);
            var model = existing != null ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(prefab, tv);
            model.name = CabinetName;
            var visual = model.transform;
            var sourceGlass = visual.Find("ScreenGlass");
            var cabinet = visual.Find("Cabinet");
            var glassMesh = sourceGlass.GetComponent<MeshFilter>().sharedMesh;
            var shellMesh = cabinet.GetComponent<MeshFilter>().sharedMesh;
            if (!glassMesh || !shellMesh || !glassMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                throw new InvalidOperationException("The CRT requires a cabinet and a separate UV-mapped screen.");
            var shell = shellMesh.bounds;
            var pane = glassMesh.bounds;
            if (Vector3.Distance(sourceGlass.localPosition, Vector3.zero) > .0001f ||
                Quaternion.Angle(sourceGlass.localRotation, Quaternion.identity) > .001f ||
                Vector3.Distance(sourceGlass.localScale, Vector3.one) > .0001f ||
                shell.size.x < .45f || shell.size.x > .72f || shell.size.y < .38f || shell.size.y > .55f ||
                pane.size.x < .31f || pane.size.y < .23f || Mathf.Abs(pane.center.z-shell.center.z) < .15f)
                throw new InvalidOperationException("The source CRT geometry or placement has changed.");
            visual.localRotation = Quaternion.Euler(0, pane.center.z > shell.center.z ? 180 : 0, 0);
            visual.localScale = new Vector3(.915f/shell.size.x,.69f/shell.size.y,.626f/shell.size.z);
            visual.localPosition = new Vector3(0,-shell.min.y*visual.localScale.y,0);

            foreach (Transform previous in tv)
            {
                if (previous == oldGlass || previous == visual) continue;
                foreach (var renderer in previous.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }

            // Keep the original screen renderer and its bindings, but use the authored glass finish.
            oldFilter.sharedMesh = glassMesh;
            oldRenderer.sharedMaterial = sourceGlass.GetComponent<Renderer>().sharedMaterial;
            oldGlass.SetPositionAndRotation(sourceGlass.position, sourceGlass.rotation);
            oldGlass.localScale = visual.localScale;
            var inactiveCopy = sourceGlass.GetComponent<Renderer>();
            inactiveCopy.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(inactiveCopy);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldGlass);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldFilter);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldRenderer);
            PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the opening.");
            Debug.Log($"FP_INTRO_FAMILY_CRT installed at {visual.localScale.ToString("F4")} with screen {glassMesh.vertexCount} vertices, glass material {oldRenderer.sharedMaterial.name}.");
        }
    }
}
