using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodIIRewardTrayAuthor
    {
        private const string Root = "Assets/_Game/Resources/ChildhoodII/RewardTray/";
        [MenuItem("Family Portrait/Art/Refresh Childhood II Reward Tray")]
        internal static void Bake()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "TrayAtlas.png");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!tex || !shader) throw new System.InvalidOperationException("Missing tray atlas or URP Lit");
            var importer = AssetImporter.GetAtPath(Root + "RewardTray.fbx") as ModelImporter;
            if (importer == null) throw new System.InvalidOperationException("Missing tray FBX");
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.addCollider = false;
            importer.isReadable = true;
            importer.bakeAxisConversion = true;
            foreach (var pair in new[]{("FP_TrayWood", 0f, .22f), ("FP_TrayLinen", 0f, .08f),
                ("FP_TrayBrass", .62f, .36f)})
            {
                string path = Root + pair.Item1 + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat,path);
                }
                mat.shader = shader;
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Metallic", pair.Item2);
                mat.SetFloat("_Smoothness", pair.Item3);
                EditorUtility.SetDirty(mat);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Item1), mat);
            }
            importer.SaveAndReimport();
            AssetDatabase.SaveAssets();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "RewardTray.fbx");
            var view = model.GetComponentInChildren<MeshRenderer>();
            if (!view || view.sharedMaterials.Length != 3)
                throw new System.InvalidOperationException("Reward tray must have its three atlas materials");
            foreach(var m in view.sharedMaterials)
                if (!m || m.GetTexture("_BaseMap") != tex)
                    throw new System.InvalidOperationException("Reward tray material remap missing");
            var bounds = view.GetComponent<MeshFilter>().sharedMesh.bounds;
            Debug.Log($"FP_CH2_REWARD_TRAY model={model.name} materials={view.sharedMaterials.Length} bounds={bounds} triangles={view.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3}");
        }
    }
}
