using System.Linq;
using FamilyPortrait.Childhood;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private const string ChallengeId = "challenge-rehearsal";
        private const string ChallengeBase = "Assets/_Game/Floors/ChildhoodI/";

        [MenuItem("Family Portrait/Stage 04/Install Rehearsal Room")]
        public static void InstallRehearsalRoom()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ChildhoodFloorCatalog.ConfigPath);
            var shell = AssetDatabase.LoadAssetAtPath<GameObject>(ChallengeBase + "Apartment shell.prefab");
            if (config == null || shell == null)
                throw new System.InvalidOperationException("Install the existing Childhood I catalog and shell first.");

            var prefabPath = ChallengeBase + "Rooms/" + ChallengeId + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                var sceneObject = (GameObject)PrefabUtility.InstantiatePrefab(shell);
                try
                {
                    sceneObject.name = ChallengeId;
                    prefab = PrefabUtility.SaveAsPrefabAsset(sceneObject, prefabPath);
                }
                finally
                {
                    Object.DestroyImmediate(sceneObject);
                }
            }

            var path = ChallengeBase + "Layout/" + ChallengeId + ".asset";
            var template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(path);
            if (template == null)
            {
                template = ScriptableObject.CreateInstance<RoomTemplate>();
                AssetDatabase.CreateAsset(template, path);
            }

            var data = new SerializedObject(template);
            data.FindProperty("identifier").stringValue = ChallengeId;
            data.FindProperty("title").stringValue = "Кукольная · репетиция";
            data.FindProperty("environment").objectReferenceValue = prefab;
            data.FindProperty("roomKinds").intValue = (int)RoomKind.Challenge;
            data.FindProperty("supportedExits").intValue = (int)RoomExits.All;
            data.FindProperty("difficulty").intValue = 2;
            data.FindProperty("weight").intValue = 10;
            data.FindProperty("roomSize").vector2Value = new Vector2(16f, 12f);
            data.FindProperty("rewardPoint").vector3Value = new Vector3(.92f, 0f, .22f);
            data.FindProperty("fillColor").colorValue = new Color(.86f, .63f, .52f);
            SetChallengePoints(data.FindProperty("entryPoints"), new Vector3(0, .03f, 4.65f),
                new Vector3(6.65f, .03f, 0), new Vector3(0, .03f, -4.65f), new Vector3(-6.65f, .03f, 0));
            SetChallengePoints(data.FindProperty("enemySpawns"), new Vector3(2.6f, .03f, 2.45f),
                new Vector3(-2.8f, .03f, -2.54f), new Vector3(3.1f, .03f, 2.44f));
            data.ApplyModifiedPropertiesWithoutUndo();
            BuildRoom(template, LoadLibrary());

            if (!config.Templates.Contains(template))
            {
                var catalog = new SerializedObject(config);
                var list = catalog.FindProperty("templates");
                int index = list.arraySize++;
                list.GetArrayElementAtIndex(index).objectReferenceValue = template;
                catalog.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }

        private static void SetChallengePoints(SerializedProperty property, params Vector3[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).vector3Value = values[i];
        }

        private static void AuthorChallengeBell(Transform root)
        {
            var node = Node(root, "Rehearsal drum", new Vector3(-.84f, 0f, -.10f));
            var drum = AssetDatabase.LoadAssetAtPath<GameObject>(PropArt + "Toys/ToyDrum.fbx");
            if (drum == null)
                throw new System.InvalidOperationException("The rehearsal drum model is missing.");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(drum, node);
            model.transform.localScale *= 1.8f;
            FitToBase(model);
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = LayerMask.NameToLayer("EnvironmentDecoration");

            var light = Node(node, "Rehearsal light", new Vector3(.06f, 1.06f, -.12f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .56f, .26f);
            light.range = 2.85f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
            var bell = new SerializedObject(node.gameObject.AddComponent<ChallengeBell>());
            bell.FindProperty("lamp").objectReferenceValue = light;
            bell.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}