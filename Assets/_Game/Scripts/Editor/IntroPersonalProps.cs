using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    // Bakes Blender geometry into the existing sets without changing any shot or actor bindings.
    public static class IntroPersonalProps
    {
        private const string Folder = "Assets/_Game/Art/Models/IntroModernSet/PersonalProps/";
        private const string Palette = Folder + "Prop surfaces.asset";

        [MenuItem("Family Portrait/Cinematics/Place personal props")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var materials = Materials();
            var intro = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Intro.unity");
            var table = Find(intro, "Birthday cake and candles").parent;
            Place(table, "Spent matches by the birthday cake", "BirthdayMatchbox",
                new Vector3(.075f, .826f, .145f), Quaternion.Euler(0, -21, 0), 1.17f, materials);
            var prior = Find(intro, "Hall \u00B7 old switch plate");
            var oldRenderer = prior.GetComponent<MeshRenderer>();
            if (!oldRenderer) throw new InvalidOperationException("The legacy switch no longer has a renderer.");
            oldRenderer.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldRenderer);
            EditorUtility.SetDirty(oldRenderer);
            Place(prior.parent, "Hall - worn bakelite rocker", "HallBakeliteSwitch",
                prior.localPosition, prior.localRotation * Quaternion.Euler(-90, 0, 0), 1f, materials);
            Save(intro);

            var childhood = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Childhood.unity");
            var desk = Find(childhood, "Compact discs and notebook");
            Place(desk, "Adam's handwritten mixtape", "AdamsMixtape",
                new Vector3(-.292f, .030f, -.052f), Quaternion.Euler(0, -15, 0), 1f, materials);
            Save(childhood);
            AssetDatabase.SaveAssets();
            Debug.Log("FP_PERSONAL_PROPS authored matchbox, hall switch and Adam's tape");
        }

        private static Transform Find(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name == name);

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unable to save " + scene.path);
        }

        private static void Place(Transform parent, string label, string model, Vector3 position,
            Quaternion rotation, float scale, Dictionary<string, Material> materials)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + model + ".fbx");
            if (!asset) throw new InvalidOperationException("Missing Blender export: " + model);
            var item = parent.Find(label);
            if (!item)
            {
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                obj.name = label;
                item = obj.transform;
            }
            item.SetLocalPositionAndRotation(position, rotation);
            item.localScale = Vector3.one * scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            var renderers = item.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0 || item.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Expected a visible, collider-free prop: " + model);
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                string key = renderer.name.Split(new[] { "__" }, StringSplitOptions.None)[0];
                if (!materials.TryGetValue(key, out var surface))
                    throw new InvalidOperationException("Unknown surface " + renderer.name);
                renderer.sharedMaterial = surface;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                bounds.Encapsulate(renderer.bounds);
            }
            if (bounds.size.magnitude < .085f || bounds.size.magnitude > .19f)
                throw new InvalidOperationException($"{model} unexpected dimensions {bounds.size:F3}");
            Debug.Log($"FP_PROP {label}: {bounds.center:F3} {bounds.size:F3} renderers={renderers.Length}");
        }

        private static Dictionary<string, Material> Materials()
        {
            var colors = new (string key, string hex, float smooth, float metal)[]
            {
                ("Kraft","A78458",.12f,0), ("Inner","71513D",.10f,0), ("Cream","CEB896",.20f,0),
                ("RedInk","9D372C",.30f,0), ("GoldInk","9D693B",.29f,0), ("Wood","C6A36B",.22f,0),
                ("Spent","251C1A",.06f,0), ("Oxide","9A4431",.23f,0), ("Bakelite","B9A689",.45f,0),
                ("Inset","534A3C",.38f,0), ("Nickel","918C79",.55f,.64f), ("Tape","302D2B",.47f,0),
                ("Sprocket","A59780",.52f,0), ("Seafoam","617E78",.24f,0), ("Writing","2C4350",.21f,0)
            };
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit is required.");
            var result = AssetDatabase.LoadAllAssetsAtPath(Palette).OfType<Material>().ToDictionary(m => m.name);
            foreach (var color in colors)
            {
                if (result.ContainsKey(color.key)) continue;
                if (!ColorUtility.TryParseHtmlString("#" + color.hex, out var swatch))
                    throw new InvalidOperationException("Invalid swatch.");
                var mat = new Material(shader) {name = color.key};
                mat.SetColor("_BaseColor", swatch);
                mat.SetFloat("_Smoothness", color.smooth);
                mat.SetFloat("_Metallic", color.metal);
                if (result.Count == 0) AssetDatabase.CreateAsset(mat, Palette);
                else AssetDatabase.AddObjectToAsset(mat, Palette);
                result.Add(color.key, mat);
            }
            return result;
        }
    }
}
