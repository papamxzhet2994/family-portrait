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
        public void LooseLeadsLightExactlyTheTwoAuthoredAmberDiscs()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Loose leads.prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var oldRenderer = instance.GetComponent<MeshRenderer>();
                var oldMesh = instance.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(oldMesh.vertexCount, Is.EqualTo(3744));
                // Inspect actual visible UV geometry, not just prefab name.
                var amber = oldMesh.vertices.Zip(oldMesh.uv, (p, uv) => (p, uv))
                    .Where(v => v.uv.x > .005f && v.uv.x < .245f && v.uv.y > .755f && v.uv.y < .995f)
                    .Select(v => v.p).ToArray();
                Assert.That(amber.Length, Is.EqualTo(56));
                foreach (int side in new[] {-1,1})
                {
                    var disc = amber.Where(p => p.x * side > 0).ToArray();
                    Assert.That(disc.Length, Is.EqualTo(28));
                    Assert.That(disc.All(p => Mathf.Abs(p.z + .82f) < .001f), Is.True);
                    Assert.That(disc.Min(p => p.x), Is.EqualTo(side * 3.48f - .12f).Within(.0001f));
                    Assert.That(disc.Max(p => p.x), Is.EqualTo(side * 3.48f + .12f).Within(.0001f));
                }
                TypeOf.GetMethod("Install", Members).Invoke(null,new object[]{instance.transform,prefab});
                TypeOf.GetMethod("Install", Members).Invoke(null,new object[]{instance.transform,prefab});
                Assert.That(instance.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(oldMesh));
                Assert.That(oldRenderer.enabled,Is.True);
                var glass=instance.transform.Find("Loose lead bulbs");
                Assert.That(glass,Is.Not.Null);
                Assert.That(instance.transform.Find("Garland bulbs"),Is.Null);
                var mesh=glass.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.subMeshCount,Is.EqualTo(2));
                Assert.That(mesh.vertexCount,Is.EqualTo(2*(2+7*14)));
                Assert.That(mesh.GetIndexCount(0)+mesh.GetIndexCount(1),Is.EqualTo(2u*14u*14u*3u));
                var halo=instance.transform.Find("Loose lead soft halos").GetComponent<MeshRenderer>();
                Assert.That(halo.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.EqualTo(8));
                Assert.That(halo.GetComponent<MeshFilter>().sharedMesh.subMeshCount,Is.EqualTo(2));
                var lights=instance.GetComponentsInChildren<Light>(true).OrderBy(l=>l.transform.localPosition.x).ToArray();
                Assert.That(lights.Length,Is.EqualTo(2));
                Assert.That(lights.All(l=>l.type==LightType.Point&&l.shadows==LightShadows.None&&
                    l.intensity>0f&&l.intensity<=.65f&&l.range<=2.2f),Is.True);
                Assert.That(instance.GetComponentsInChildren<Collider>(true),Is.Empty);
                var renderer=glass.GetComponent<MeshRenderer>();
                var block=new MaterialPropertyBlock();
                void AssertGlow(int i,bool on)
                {
                    renderer.GetPropertyBlock(block,i);
                    if(on) Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.GreaterThan(2f));
                    else Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.EqualTo(0f));
                    halo.GetPropertyBlock(block,i);
                    if(on) Assert.That(block.GetColor("_Warmth").a,Is.GreaterThan(0f));
                    else Assert.That(block.GetColor("_Warmth").a,Is.EqualTo(0f));
                }
                AssertGlow(0,true);
                AssertGlow(1,true);
                var effect=instance.GetComponent(TypeOf);
                var refresh=TypeOf.GetMethod("Refresh",Members);
                lights[0].enabled=false;
                refresh.Invoke(effect,null);
                AssertGlow(0,false);
                AssertGlow(1,true);
                Assert.That(lights[0].enabled,Is.False);
                Assert.That(lights[0].intensity,Is.EqualTo(0f));
                oldRenderer.enabled=false;
                refresh.Invoke(effect,null);
                Assert.That(renderer.enabled,Is.False);
                Assert.That(halo.enabled,Is.False);
                Assert.That(lights.All(l=>l.intensity==0f),Is.True);
                oldRenderer.enabled=true;
                refresh.Invoke(effect,null);
                Assert.That(renderer.enabled,Is.True);
                AssertGlow(0,false); // Do not re-enable a separately disabled source.
                AssertGlow(1,true);
            }
            finally {Object.DestroyImmediate(instance);}
        }

        [TestCase("High library")]
        [TestCase("Dead channel")]
        public void OrdinaryFurnitureAndWireOnlyFixturesAreNotModified(string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+name+".prefab");
            Assert.That(prefab,Is.Not.Null);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                int count=instance.GetComponentsInChildren<Light>(true).Length;
                TypeOf.GetMethod("Install",Members).Invoke(null,new object[]{instance.transform,prefab});
                Assert.That(instance.transform.Find("Garland bulbs"),Is.Null);
                Assert.That(instance.transform.Find("Loose lead bulbs"),Is.Null);
                Assert.That(instance.GetComponentsInChildren<Light>(true).Length,Is.EqualTo(count));
            }
            finally {Object.DestroyImmediate(instance);}
        }

        [Test]
        public void SameNamedCableWithoutActualDiscsAndDisabledAuthoredLineAreNotLit()
        {
            var fake=new GameObject("Loose leads",typeof(MeshFilter),typeof(MeshRenderer));
            var mesh=new Mesh();
            mesh.vertices=new[]{Vector3.zero,Vector3.one,Vector3.right};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up};
            mesh.triangles=new[]{0,1,2};
            fake.GetComponent<MeshFilter>().sharedMesh=mesh;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Loose leads.prefab");
            var inactive=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inactive.GetComponent<MeshRenderer>().enabled=false;
            try
            {
                TypeOf.GetMethod("Install",Members).Invoke(null,new object[]{fake.transform,fake});
                Assert.That(fake.GetComponentsInChildren<Light>(true),Is.Empty);
                TypeOf.GetMethod("Install",Members).Invoke(null,new object[]{inactive.transform,prefab});
                Assert.That(inactive.GetComponentsInChildren<Light>(true),Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(fake);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(inactive);
            }
        }
    }
}
#endif
