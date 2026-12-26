using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class MemoryExitTests
    {
        private const string Root = "Assets/_Game/";
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type Presentation => Type.GetType("FamilyPortrait.Childhood.MemoryExitPresentation, Assembly-CSharp", true);

        [Test]
        public void ProjectorHasSixArticulatedRenderersAndNoBlockingColliders()
        {
            var model = Resources.Load<GameObject>("MemoryExit/ProjectorAssembly");
            Assert.That(model, Is.Not.Null);
            var expected = new[] { "MemoryProjectorAssembly", "MemoryScreen", "ProjectorLens",
                "ProjectorBeam", "FilmReelLeft", "FilmReelRight" };
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers.Select(r => r.name), Is.EquivalentTo(expected));
            Assert.That(renderers.All(r => r.sharedMaterial != null && r.sharedMaterial.shader != null), Is.True);
            Assert.That(renderers.Single(r => r.name == "MemoryScreen").sharedMaterial.shader.name,
                Is.EqualTo("FamilyPortrait/MemoryProjectorScreen"));
            Assert.That(renderers.Single(r => r.name == "ProjectorBeam").sharedMaterial.shader.name,
                Is.EqualTo("FamilyPortrait/MemoryProjectorBeam"));
            foreach (string reel in new[] { "FilmReelLeft", "FilmReelRight" })
            {
                var filter = renderers.Single(r => r.name == reel).GetComponent<MeshFilter>();
                Assert.That(filter.sharedMesh.bounds.center.magnitude, Is.LessThan(.05f), reel);
            }
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(model));
            Assert.That(importer.importAnimation, Is.False);
            Assert.That(importer.addCollider, Is.False);
        }

        [TestCase("dont-leave", 358, 267)]
        [TestCase("happy-birthday", 356, 264)]
        [TestCase("grow-up", 358, 267)]
        [TestCase("the-promise", 354, 256)]
        [TestCase("family-portrait", 354, 249)]
        [TestCase("first-day", 352, 261)]
        [TestCase("dog", 309, 309)]
        [TestCase("the-joke", 306, 307)]
        public void ProjectionStillsKeepTheExistingFilmDimensions(string id, int width, int height)
        {
            var image = Resources.Load<Texture2D>("MemoryExit/Frames/floor-transition-" + id);
            Assert.That(image, Is.Not.Null);
            Assert.That(image.width, Is.EqualTo(width));
            Assert.That(image.height, Is.EqualTo(height));
        }

        [TestCase("ChildhoodI/dinner-arena", false)]
        [TestCase("ChildhoodI/mr-cuddles-arena", false)]
        [TestCase("ChildhoodI/no-signal-arena", false)]
        [TestCase("ChildhoodII/ch2-puppet-master", true)]
        [TestCase("ChildhoodII/ch2-other-me", true)]
        [TestCase("ChildhoodII/ch2-uninvited", true)]
        public void SharedExitPreservesEachAuthoredMarker(string id, bool school)
        {
            string[] name = id.Split('/');
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + $"Floors/{name[0]}/Rooms/{name[1]}.prefab");
            Assert.That(prefab, Is.Not.Null);
            var boss = prefab.GetComponentsInChildren<MonoBehaviour>(true).Single(c => c != null &&
                c.GetType().BaseType?.Name == "BossEncounter");
            var exit = (GameObject)new SerializedObject(boss).FindProperty("exit").objectReferenceValue;
            Assert.That(exit, Is.Not.Null);
            var clone = Object.Instantiate(exit);
            try
            {
                clone.SetActive(false);
                var position = clone.transform.position;
                var rotation = clone.transform.rotation;
                var scale = clone.transform.localScale;
                var oldChildren = Enumerable.Range(0, clone.transform.childCount)
                    .Select(i => clone.transform.GetChild(i)).ToArray();
                var install = Presentation.GetMethod("Install", Hidden);
                var first = (Component)install.Invoke(null, new object[] { clone, school });
                Assert.That(first, Is.Not.Null);
                Assert.That(clone.activeSelf, Is.False);
                Assert.That(oldChildren.All(child => !child.gameObject.activeSelf), Is.True);
                Assert.That(clone.transform.position, Is.EqualTo(position));
                Assert.That(clone.transform.rotation, Is.EqualTo(rotation));
                Assert.That(clone.transform.localScale, Is.EqualTo(scale));
                Assert.That(install.Invoke(null, new object[] { clone, school }), Is.SameAs(first));
                Assert.That(clone.GetComponentsInChildren(Presentation, true).Length, Is.EqualTo(1));
                var picture = (Texture2D)Presentation.GetField("picture", Hidden).GetValue(first);
                Assert.That(picture.name, Is.EqualTo(school ? "floor-transition-first-day" : "floor-transition-family-portrait"));
            }
            finally
            {
                Object.DestroyImmediate(clone);
            }
        }
    }
}
