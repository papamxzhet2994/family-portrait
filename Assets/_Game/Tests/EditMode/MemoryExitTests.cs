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

        [TestCase(960f, 540f)]
        [TestCase(720f, 540f)]
        [TestCase(1280f, 720f)]
        [TestCase(480f, 270f)]
        public void GuidanceStaysInsideViewportWhenExitIsOffscreen(float width, float height)
        {
            var type = Type.GetType("FamilyPortrait.Childhood.MemoryExitGuidance, Assembly-CSharp", true);
            var place = type.GetMethod("Place", Hidden);
            var rectangle = new Rect(-width * .5f, -height * .5f, width, height);
            foreach (float x in new[] { -width * 2f, 0f, width * 2f })
            foreach (float y in new[] { -height * 2f, 0f, height * 2f })
            {
                var position = (Vector2)place.Invoke(null, new object[] { new Vector2(x, y), rectangle });
                // Include the outward arrow as well as the 72 x 28 label.
                Assert.That(Mathf.Abs(position.x) + 52f, Is.LessThanOrEqualTo(width * .5f));
                Assert.That(Mathf.Abs(position.y) + 30f, Is.LessThanOrEqualTo(height * .5f));
                if (y > rectangle.yMax) Assert.That(position.y, Is.GreaterThan(0));
                if (x != 0f) Assert.That(Mathf.Sign(position.x), Is.EqualTo(Mathf.Sign(x)));
            }
        }

        [TestCase("ChildhoodI/dinner-arena", false)]
        [TestCase("ChildhoodI/mr-cuddles-arena", false)]
        [TestCase("ChildhoodI/no-signal-arena", false)]
        [TestCase("ChildhoodII/ch2-puppet-master", true)]
        [TestCase("ChildhoodII/ch2-other-me", true)]
        [TestCase("ChildhoodII/ch2-uninvited", true)]
        public void SharedExitCentresAndFacesEachAuthoredMarker(string id, bool school)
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
                float originalHeight = clone.transform.localPosition.y;
                var rotation = clone.transform.rotation;
                var scale = clone.transform.localScale;
                var oldChildren = Enumerable.Range(0, clone.transform.childCount)
                    .Select(i => clone.transform.GetChild(i)).ToArray();
                var install = Presentation.GetMethod("Install", Hidden);
                var first = (Component)install.Invoke(null, new object[] { clone, school });
                Assert.That(first, Is.Not.Null);
                Assert.That(clone.activeSelf, Is.False);
                Assert.That(oldChildren.All(child => !child.gameObject.activeSelf), Is.True);
                Assert.That(clone.transform.localPosition.x, Is.EqualTo(0f).Within(.0001f));
                Assert.That(clone.transform.localPosition.y, Is.EqualTo(originalHeight).Within(.0001f));
                Assert.That(clone.transform.localPosition.z, Is.EqualTo(3.25f).Within(.0001f));
                var screen = clone.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "MemoryScreen");
                var lens = clone.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "ProjectorLens");
                var beam = clone.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "ProjectorBeam");
                var properties = new MaterialPropertyBlock();
                beam.GetPropertyBlock(properties);
                var toBeam = properties.GetMatrix("_ObjectToBeam") * beam.worldToLocalMatrix;
                Vector3 Centre(Renderer r) => r.transform.TransformPoint(r.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                Assert.That(toBeam.MultiplyPoint3x4(Centre(lens)).magnitude, Is.LessThan(.001f));
                Assert.That(Vector3.Distance(toBeam.MultiplyPoint3x4(Centre(screen)), Vector3.forward), Is.LessThan(.001f));
                Assert.That(ShaderUtil.ShaderHasError(beam.sharedMaterial.shader), Is.False);
                Assert.That(ShaderUtil.ShaderHasError(screen.sharedMaterial.shader), Is.False);
                var normal = (Vector3)Presentation.GetMethod("ScreenFront", Hidden).Invoke(null, new object[] { screen, lens });
                Assert.That(Vector3.Dot(normal, Vector3.back), Is.GreaterThan(.96f));
                // The photograph must face the projector and the gameplay camera,
                // and the whole object must stay well inside the upper wall.
                foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true).Where(r => r.name ==
                    "MemoryProjectorAssembly" || r.name == "MemoryScreen" || r.name == "ProjectorLens"))
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    Bounds b = mesh.bounds;
                    foreach (float x in new[] { b.min.x, b.max.x })
                    foreach (float y in new[] { b.min.y, b.max.y })
                    foreach (float z in new[] { b.min.z, b.max.z })
                    {
                        Vector3 corner = renderer.transform.TransformPoint(new Vector3(x, y, z));
                        Assert.That(Mathf.Abs(corner.x), Is.LessThan(1.65f));
                        Assert.That(corner.z, Is.InRange(1.65f, 4.65f));
                    }
                }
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
