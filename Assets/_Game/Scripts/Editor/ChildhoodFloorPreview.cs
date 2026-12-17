using System;
using FamilyPortrait.Cinematics;
using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodFloorPreview
    {
        internal const string ScenePath = "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity";

        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null &&
                !AssetDatabase.CopyAsset(IntroSequenceBuilder.ArrivalScene, ScenePath))
                throw new InvalidOperationException($"Could not create {ScenePath}.");

            var scene = EditorSceneManager.OpenScene(ScenePath);
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ChildhoodFloorCatalog.ConfigPath);
            if (config == null)
                throw new InvalidOperationException("Build the Childhood I catalog first.");
            var arrival = UnityEngine.Object.FindFirstObjectByType<ChildhoodArrival>();
            var run = UnityEngine.Object.FindFirstObjectByType<Stage02Run>();
            var arrivalFields = new SerializedObject(arrival);
            var runFields = new SerializedObject(run);
            var end = (GameObject)runFields.FindProperty("passageEnd").objectReferenceValue;
            var session = run.GetComponent<FloorSession>() ?? run.gameObject.AddComponent<FloorSession>();
            InitialPrototypeBuilder.Configure(session,
                ("configuration", config),
                ("apartmentLook", ApartmentLookBuilder.Library()),
                ("bedroom", arrivalFields.FindProperty("room").objectReferenceValue),
                ("bedroomExit", end.transform));
            runFields.FindProperty("floor").objectReferenceValue = session;
            runFields.ApplyModifiedPropertiesWithoutUndo();
            var fields = new SerializedObject(session).FindProperty("enemyPrefabs");
            string[] names = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            fields.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/_Game/Prefabs/Characters/Stage02/{names[i]}.prefab");
                fields.GetArrayElementAtIndex(i).objectReferenceValue = prefab.GetComponent<Stage02Enemy>();
            }
            fields.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Could not save {ScenePath}.");
            AssetDatabase.SaveAssets();
        }
    }
}
