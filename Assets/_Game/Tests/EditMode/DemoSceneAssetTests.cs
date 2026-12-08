using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class DemoSceneAssetTests
    {
        private const string Scenes = "Assets/_Game/Scenes/";

        [TestCase("MainMenu", "FamilyPortrait.UI.MainMenuController")]
        [TestCase("Intro", "FamilyPortrait.Cinematics.IntroSequence")]
        [TestCase("Childhood", "FamilyPortrait.Childhood.Stage02Run")]
        public void ProductionScenesImportWithExpectedEntryComponent(string name, string expectedComponent)
        {
            string path = Scenes + name + ".unity";
            if (name == "MainMenu")
            {
                var first = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled);
                Assert.That(first?.path, Is.EqualTo(path), "The application must boot to the main menu.");
            }
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == path), Is.True);
            var preview = EditorSceneManager.OpenPreviewScene(path);
            Assert.That(preview.IsValid(), Is.True);
            try
            {
                var objects = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Select(transform => transform.gameObject).ToArray();
                var missing = objects.Where(gameObject => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject) != 0)
                    .Select(gameObject => gameObject.name).ToArray();
                Assert.That(missing, Is.Empty, "Missing script components in " + name);
                Assert.That(objects.SelectMany(gameObject => gameObject.GetComponents<MonoBehaviour>())
                    .Any(behaviour => behaviour != null && behaviour.GetType().FullName == expectedComponent), Is.True);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Test]
        public void RehearsalRoomHasItsAuthoredWallpaper()
        {
            const string room = "Assets/_Game/Floors/ChildhoodI/Rooms/challenge-rehearsal.prefab";
            string path = AssetDatabase.GUIDToAssetPath("20b22a92bc8d3f34ba75a7208e2ac390");
            var wall = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.That(wall, Is.Not.Null);
            Assert.That(wall.name, Is.EqualTo("Stage04 Wallpaper C5A692"));
            Assert.That(AssetDatabase.GetDependencies(room, true), Does.Contain(path));
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(room);
            Assert.That(root, Is.Not.Null);
            Assert.That(root.GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials).Count(material => material == wall), Is.EqualTo(18));
        }
    }
}
