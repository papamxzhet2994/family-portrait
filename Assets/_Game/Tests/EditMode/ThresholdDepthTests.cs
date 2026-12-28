using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class ThresholdDepthTests
    {
        private const string MaterialPath =
            "Assets/_Game/Art/Environment/Childhood/Materials/Door Recess.mat";

        [Test]
        public void OpticalDepthUsesAnOpaqueShaderAndKeepsDoorwayStops()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo("FamilyPortrait/Threshold Depth"));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
            // URP may not be instantiated in EditMode; the PlayMode capture
            // checks the actual named pass after loading the gameplay camera.
            Assert.That(material.renderQueue, Is.EqualTo((int)RenderQueue.Geometry));

            foreach (var cutaway in new[] { false, true })
            {
                string module = cutaway ? "DoorRecessCut" : "DoorRecess";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Game/Prefabs/Environment/Modules/" + module + ".prefab");
                Assert.That(prefab, Is.Not.Null, module);
                var solid = prefab.GetComponent<BoxCollider>();
                var backing = prefab.transform.Find("Opaque passage end");
                Assert.That(solid, Is.Not.Null, module);
                Assert.That(backing, Is.Not.Null, module);
                var renderer = backing.GetComponent<MeshRenderer>();
                Assert.That(renderer.enabled && backing.gameObject.activeSelf, Is.True, module);
                Assert.That(renderer.sharedMaterial, Is.SameAs(material), module);
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(solid.enabled && !solid.isTrigger, Is.True, module);
                float height = cutaway ? .431f : 2.56f;
                Assert.That(solid.size, Is.EqualTo(new Vector3(1.69f, height, .17f)));
                Assert.That(solid.center, Is.EqualTo(new Vector3(0, height*.5f, .149f)));
                Assert.That(backing.localScale, Is.EqualTo(solid.size));
                Assert.That(backing.localPosition, Is.EqualTo(solid.center));
            }
        }
    }
}
