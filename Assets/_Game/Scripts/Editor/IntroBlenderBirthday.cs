using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    /// <summary>Installs the baked Blender hero prop without touching the old candle tracks.</summary>
    public static class IntroBlenderBirthday
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string Root = "Assets/_Game/Art/Models/IntroModernSet/BlenderBirthday/";
        private const string Model = Root + "AdamBirthdayCake.fbx";
        private const string Name = "Adam Birthday Cake - Blender";
        private static readonly string[] Surfaces =
            {"HoneyCrumb", "SourCream", "Walnut", "Raspberry", "DriedChocolate", "ToastedFragments"};
        private static readonly float[] Smoothness = {.20f,.30f,.29f,.38f,.34f,.18f};

        [MenuItem("Family Portrait/Cinematics/Install Blender birthday cake")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var hero = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name=="Hand-decorated birthday cake");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit is required.");
            var modelImporter = (ModelImporter)AssetImporter.GetAtPath(Model);
            if (!modelImporter) throw new IOException("Missing Blender export: " + Model);
            modelImporter.importCameras = false;
            modelImporter.importLights = false;
            modelImporter.importAnimation = false;
            modelImporter.importBlendShapes = false;
            modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
            modelImporter.isReadable = false;
            modelImporter.bakeAxisConversion = true;
            modelImporter.SaveAndReimport();

            var mats = Surfaces.Select((surface, index) =>
            {
                var path = Root + surface + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m)
                {
                    m = new Material(shader) {name=surface};
                    AssetDatabase.CreateAsset(m, path);
                }
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", LoadMap(surface+"_Color", false));
                m.SetTexture("_BumpMap", LoadMap(surface+"_Normal", true));
                m.SetFloat("_BumpScale", .85f);
                m.SetFloat("_Smoothness", Smoothness[index]);
                m.EnableKeyword("_NORMALMAP");
                // Chocolate leaves have a closed solidified edge; all surfaces are ordinary opaque lit.
                EditorUtility.SetDirty(m);
                return m;
            }).ToArray();

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, hero);
            instance.name = Name;
            var filters = instance.GetComponentsInChildren<MeshFilter>();
            if (filters.Length != Surfaces.Length)
                throw new InvalidOperationException("Expected six mesh batches in the Blender export.");
            var min = Vector3.one * float.MaxValue;
            var max = -min;
            foreach (var filter in filters)
            {
                int index = Array.IndexOf(Surfaces, filter.name.StartsWith("FP_", StringComparison.Ordinal)
                    ? filter.name.Substring(3) : filter.name);
                if(index < 0) throw new InvalidOperationException("Unexpected Blender part: "+filter.name);
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = mats[index];
                renderer.shadowCastingMode = ShadowCastingMode.On;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                var b = filter.sharedMesh.bounds;
                var t = hero.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    var q = b.center + Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var p = t.MultiplyPoint3x4(q);
                    min = Vector3.Min(min,p); max = Vector3.Max(max,p);
                }
            }
            Debug.Log($"FP_BLENDER_BOUNDS {min.ToString("F4")} .. {max.ToString("F4")}");
            if (min.y < .019f || min.y > .060f || max.y < .239f || max.y > .288f ||
                max.x-min.x < .40f || max.x-min.x > .55f ||
                max.z-min.z < .36f || max.z-min.z > .51f)
                throw new InvalidOperationException("Blender export has incorrect dimensions/axes.");

            foreach (var old in hero.Cast<Transform>().Where(t=>t.gameObject!=instance).ToArray())
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the opening.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_BLENDER_BIRTHDAY installed validated Blender export and six surfaces.");
        }

        private static Texture2D LoadMap(string name, bool normal)
        {
            var path = Root + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new IOException("Missing Blender map: " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
