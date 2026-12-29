#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodFairyLightsTests
    {
        private const BindingFlags Members = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Root = "Assets/_Game/Art/Environment/ChildhoodRooms/";
        private static Type TypeOf => Type.GetType("FamilyPortrait.Environment.ChildhoodFairyLights, Assembly-CSharp", true);

        [TestCase("Contact prints")]
        [TestCase("Faded bunting")]
        public void EveryAuthoredBulbHasWarmGlassAndOnlyTwoSpillLights(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                TypeOf.GetMethod("Install", Members).Invoke(null, new object[] { instance.transform, prefab });
                var glass = instance.transform.Find("Garland bulbs");
                Assert.That(glass, Is.Not.Null);
                var mesh = glass.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.subMeshCount, Is.EqualTo(2));
                Assert.That(mesh.vertexCount, Is.EqualTo(14 * (2 + 7 * 14)));
                Assert.That(mesh.GetIndexCount(0) + mesh.GetIndexCount(1), Is.EqualTo(14u * 14u * 14u * 3u));
                var renderer = glass.GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(2));
                Assert.That(renderer.sharedMaterials.All(m => m.IsKeywordEnabled("_EMISSION")), Is.True);
                for (int i = 0; i < 2; i++)
                {
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block, i);
                    Assert.That(block.GetColor("_EmissionColor").maxColorComponent, Is.GreaterThan(2f));
                }
                var halo = instance.transform.Find("Garland soft halos");
                Assert.That(halo, Is.Not.Null);
                Assert.That(halo.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(56));
                Assert.That(ShaderUtil.ShaderHasError(halo.GetComponent<MeshRenderer>().sharedMaterial.shader), Is.False);
                var lights = instance.GetComponentsInChildren<Light>(true);
                Assert.That(lights.Length, Is.EqualTo(2));
                Assert.That(lights.All(l => l.type == LightType.Point && l.shadows == LightShadows.None &&
                    l.intensity > 0f && l.range <= 3.2f), Is.True);
                Assert.That(instance.GetComponentsInChildren<Collider>(true), Is.Empty);
                TypeOf.GetMethod("Install", Members).Invoke(null, new object[] { instance.transform, prefab });
                Assert.That(instance.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(2), "Installation must be idempotent.");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void DisconnectedLeadsAndOrdinaryFurnitureAreNotModified()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Loose leads.prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                TypeOf.GetMethod("Install", Members).Invoke(null, new object[] { instance.transform, prefab });
                Assert.That(instance.transform.Find("Garland bulbs"), Is.Null);
                Assert.That(instance.GetComponentsInChildren<Light>(true), Is.Empty);
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
#endif
