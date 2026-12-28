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
        internal const string ScenePath = Stage02Run.EditorPreviewScenePath;

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [MenuItem("Family Portrait/Тестирование/Открыть CHILDHOOD II (этаж 2)", false, 10)]
        private static void PlaySecond() => PlayFloor(1);

        [MenuItem("Family Portrait/Тестирование/Открыть SCHOOL I (этаж 3)", false, 11)]
        private static void PlaySchool() => PlayFloor(2);

        [MenuItem("Family Portrait/Тестирование/Открыть CHILDHOOD II (этаж 2)", true)]
        [MenuItem("Family Portrait/Тестирование/Открыть SCHOOL I (этаж 3)", true)]
        private static bool CanPlayFloor() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;

        private static void PlayFloor(int floor)
        {
            if (!CanPlayFloor() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(ScenePath);
            // Do not let a previous CHILDHOOD I preview leak a seed/version into this launch.
            SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            SessionState.EraseBool(RoomFormatPlan.PreviewLegacyKey);
            SessionState.EraseInt(FloorModifierRules.PreviewOverrideKey);
            SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
            SessionState.SetInt(Stage02Run.EditorPreviewFloorKey, floor);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void ClearCancelledRequest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    SessionState.EraseInt(Stage02Run.EditorPreviewFloorKey);
            };
        }
#endif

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
