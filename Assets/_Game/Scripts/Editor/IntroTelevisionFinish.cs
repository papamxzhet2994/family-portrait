using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    public static class IntroTelevisionFinish
    {
        private const string Art = "Assets/_Game/Art/Environment/VintageCRT/";
        private const string ProbeName = "Dining CRT - glass reflection";
        private const string Reflection = Art + "DiningCRTReflection.exr";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Intro.unity");
            var glass = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true))
                .Single(renderer => renderer.name == "Phosphor glass");
            if (!glass.gameObject.activeInHierarchy)
                throw new InvalidOperationException("The dining CRT is not active.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "FamilyCRT_ScreenGlass.mat");
            if (!material) throw new IOException("Missing authored CRT glass.");
            glass.sharedMaterial = material;
            glass.reflectionProbeUsage = ReflectionProbeUsage.Simple;
            PrefabUtility.RecordPrefabInstancePropertyModifications(glass);

            // Capture the real set offline. Only the small volume around the TV uses this cubemap.
            var anchor = scene.GetRootGameObjects().SingleOrDefault(root => root.name == ProbeName) ??
                new GameObject(ProbeName);
            var probe = anchor.GetComponent<ReflectionProbe>();
            if (!probe) probe = anchor.AddComponent<ReflectionProbe>();
            var centre = glass.bounds.center;
            var dining = glass.transform.parent.parent.parent;
            var towardRoom = dining.Find("Birthday table").position - centre;
            towardRoom.y = 0;
            probe.transform.position = centre + towardRoom.normalized * .58f + Vector3.up * .16f;
            probe.center = centre - probe.transform.position;
            probe.size = glass.bounds.size + new Vector3(.20f, .22f, .36f);
            probe.resolution = 128;
            probe.nearClipPlane = .14f;
            probe.farClipPlane = 15f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(.05f, .06f, .07f);
            probe.hdr = true;
            probe.intensity = .96f;
            probe.importance = 10;
            probe.mode = ReflectionProbeMode.Custom;
            probe.renderDynamicObjects = true;
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Reflection);
            if (!cube)
            {
                if (!Lightmapping.BakeReflectionProbe(probe, Reflection))
                    throw new IOException("Unity did not bake the dining CRT reflection; run with graphics enabled.");
                AssetDatabase.ImportAsset(Reflection, ImportAssetOptions.ForceSynchronousImport);
                cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Reflection);
                if (!cube && AssetImporter.GetAtPath(Reflection) is TextureImporter importer)
                {
                    importer.textureShape = TextureImporterShape.TextureCube;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                    cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Reflection);
                }
                if (!cube) throw new IOException("Baked reflection did not import as a cubemap.");
            }
            probe.customBakedTexture = cube;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the dining CRT.");

            // This renderer has its own existing Timeline activation. Do not animate the desk LCD
            // or change the bedroom television after gameplay takes ownership of the room.
            scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Childhood.unity");
            var bedroom = scene.GetRootGameObjects().Select(root => root.GetComponent<SharedBedroom>())
                .Single(component => component);
            var screen = bedroom.transform.Find("Desk insert \u00B7 childhood television/TelevisionScreen")
                .GetComponentInChildren<MeshRenderer>(true);
            if (!screen) throw new IOException("Missing bedroom television screen.");
            var signal = AssetDatabase.LoadAssetAtPath<Material>(Art + "BedroomCRTSignal.mat");
            if (!signal)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "BedroomCRTSignal.shader");
                if (!shader) throw new IOException("Missing bedroom CRT shader.");
                signal = new Material(shader);
                AssetDatabase.CreateAsset(signal, Art + "BedroomCRTSignal.mat");
            }
            signal.SetTexture("_BaseMap", screen.sharedMaterial.GetTexture("_BaseMap"));
            EditorUtility.SetDirty(signal);
            var settings = new SerializedObject(bedroom);
            settings.FindProperty("tripTelevisionScreen").objectReferenceValue = screen;
            settings.FindProperty("tripTelevisionSignal").objectReferenceValue = signal;
            settings.ApplyModifiedPropertiesWithoutUndo();
            IntroAuthoredBed.ApplyToScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the bedroom CRT.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_CRT_FINISH: baked dining reflection and cinematic-only bedroom signal assigned.");
        }
    }
}
