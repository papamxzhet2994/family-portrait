using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Characters;
using FamilyPortrait.Interaction;
using FamilyPortrait.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FamilyPortrait.Editor
{
    internal static class YoungManHeroBuilder
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public const string ModelPath = Root + "/Art/Models/YoungMan/YoungMan.fbx";
        public const string PrefabPath = Root + "/Prefabs/Characters/YoungMan.prefab";
        public const string GameplayPath = Root + "/Prefabs/Characters/YoungManGameplay.prefab";
        private const string Animations = Root + "/Art/Animations/YoungMan";
        private const string Showcase = Root + "/Scenes/CharacterShowcase.unity";

        [MenuItem("Family Portrait/Setup/Use Young Man Hero")]
        private static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        [MenuItem("Family Portrait/Setup/Use Original Hero")]
        private static void UseOriginal()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var playable = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayHeroBuilder.PrefabPath);
            if (playable == null)
                throw new InvalidOperationException("Build the original gameplay hero first.");

            Use(HeroAssetsBuilder.LoadOrCreate(), playable);
        }

        public static void Build()
        {
            var editable = HeroAssetsBuilder.LoadOrCreate(ModelPath, PrefabPath, Animations, RemapMaterial);
            var playable = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPath);
            if (playable == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(editable);
                instance.name = "Young Man Gameplay";
                try
                {
                    GameplayHeroBuilder.AddGameplayControls(instance);
                    playable = PrefabUtility.SaveAsPrefabAsset(instance, GameplayPath);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            Use(editable, playable);
            Debug.Log("Family Portrait: Young Man assigned to the gameplay room and character showcase.");
        }

        private static void RemapMaterial(ModelImporter importer)
        {
            const string path = Root + "/Art/Models/AdamPlayable/Adam_Rebuild_Surface.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
                throw new FileNotFoundException("Adam material is missing.", path);

            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Adam_Rebuild_Surface"), material);
            var adult = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Models/AdamPlayable/Adam_Protagonist_Surface.mat");
            if (adult != null)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Adam_Protagonist_Surface"), adult);
        }

        private static void Use(GameObject editable, GameObject playable)
        {
            if (playable == null)
                throw new InvalidOperationException("The selected playable hero prefab is missing.");

            Scene review = EditorSceneManager.OpenScene(Showcase, OpenSceneMode.Single);
            CharacterShowcase showcase = RootComponent<CharacterShowcase>(review);
            HeroRig reviewHero = RootComponent<HeroRig>(review);
            GameObject actor = Replace(reviewHero.gameObject, editable, review);
            InitialPrototypeBuilder.Configure(showcase, ("hero", actor.GetComponent<HeroRig>()));
            Save(review);

            Scene room = EditorSceneManager.OpenScene(InitialPrototypeBuilder.PrototypeScene, OpenSceneMode.Single);
            GameplayHeroMotor current = room.GetRootGameObjects().Select(item => item.GetComponent<GameplayHeroMotor>())
                .FirstOrDefault(candidate => candidate != null);
            if (current == null)
            {
                GameplayHeroBuilder.Install(playable, room);
            }
            else
            {
                GameObject player = Replace(current.gameObject, playable, room);
                var motor = player.GetComponent<GameplayHeroMotor>();
                InitialPrototypeBuilder.Configure(motor, ("view", RootComponent<Camera>(room).transform));
                InitialPrototypeBuilder.Configure(RootComponent<PrototypeReturn>(room), ("playerControl", motor));
            }

            Save(room);
            AssetDatabase.SaveAssets();
        }

        private static T RootComponent<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().Select(item => item.GetComponent<T>()).Single(candidate => candidate != null);

        private static GameObject Replace(GameObject previous, GameObject prefab, Scene scene)
        {
            if (PrefabUtility.GetCorrespondingObjectFromSource(previous) == prefab)
                return previous;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetPositionAndRotation(previous.transform.position, previous.transform.rotation);
            instance.transform.localScale = previous.transform.localScale;
            instance.transform.SetSiblingIndex(previous.transform.GetSiblingIndex());
            UnityEngine.Object.DestroyImmediate(previous);
            return instance;
        }

        private static void Save(Scene scene)
        {
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Could not save {scene.path}.");
        }
    }
}
