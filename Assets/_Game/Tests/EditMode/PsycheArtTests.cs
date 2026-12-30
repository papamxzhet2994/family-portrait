using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class PsycheArtTests
    {
        [Test]
        public void SecondFloorStationShadowPassIsOptInAndSharedToysHaveNoPhysics()
        {
            var surface=Resources.Load<Material>("PsycheRooms/Keepsake");
            Assert.That(surface,Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(surface.shader),Is.False);
            Assert.That(surface.FindPass("ShadowCaster"),Is.GreaterThanOrEqualTo(0));
            Assert.That(surface.GetFloat("_WorldShadow"),Is.EqualTo(0f),"Legacy/portal art remains shadowless by default.");
            foreach(string toy in new[]{"SockRabbit","WoodToyTrain"})
            {
                var asset=Resources.Load<GameObject>("ChildhoodIFurniture/"+toy+"/Model");
                Assert.That(asset,Is.Not.Null);
                Assert.That(asset.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(asset.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
                Assert.That(asset.GetComponentsInChildren<Light>(true),Is.Empty);
                Assert.That(asset.GetComponentsInChildren<MeshRenderer>(true).Length,Is.EqualTo(1));
            }
        }

        [Test]
        public void BlenderImportsHavePatinaAndDoNotChangeCollision()
        {
            var surface = Resources.Load<Material>("PsycheRooms/Keepsake");
            var glow = Resources.Load<Material>("PsycheRooms/LampSpill");
            foreach (var m in new[] { surface, glow })
            {
                Assert.That(m, Is.Not.Null);
                Assert.That(ShaderUtil.ShaderHasError(m.shader), Is.False, m.name);
            }
            foreach (string id in new[] { "QuiltPortal", "TapePortal", "QuiltLeaf", "TapeLeaf", "QuiltRest",
                "QuiltCanopy", "QuiltSill", "TapeSill", "TapeDeck", "TapeWheel", "Snarl", "Rabbit", "ToyTrain",
                "Unwound", "Cassette", "DeepBreath", "Braid", "Exposure", "Garland", "Darkroom" })
            {
                var asset = Resources.Load<GameObject>("PsycheRooms/" + id);
                Assert.That(asset, Is.Not.Null, id);
                Assert.That(asset.GetComponentsInChildren<Collider>(true), Is.Empty, id);
                var filters = asset.GetComponentsInChildren<MeshFilter>(true);
                Assert.That(filters.Length, Is.EqualTo(1), id);
                var mesh = filters[0].sharedMesh;
                Assert.That(mesh && mesh.vertexCount > 100 && mesh.HasVertexAttribute(VertexAttribute.Color), Is.True, id);
                var renderer = filters[0].GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterial, Is.EqualTo(surface), id);
                if (id.EndsWith("Portal"))
                    Assert.That(renderer.bounds.size.y, Is.InRange(2.8f, 3.2f), id);
                if (id.EndsWith("Sill"))
                    Assert.That(renderer.bounds.size.y, Is.LessThan(.2f), id);
                if (id == "DeepBreath")
                {
                    Assert.That(mesh.isReadable, Is.True, "The same mesh is rasterized for the album");
                    Assert.That(mesh.bounds.size.y, Is.InRange(.6f, .82f));
                }
            }
        }
    }
}
