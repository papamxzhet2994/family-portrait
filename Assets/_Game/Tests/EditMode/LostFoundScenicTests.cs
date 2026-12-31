using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class LostFoundScenicTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Path = "ChildhoodIISpecialArt/LostFoundScenery/";
        private GameObject host, authored;
        private object art;
        private Type scenic;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Lost and found scenery");
            authored = new GameObject("Existing authored room");
            scenic = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp",true)
                .GetNestedType("SpecialInterior",BindingFlags.NonPublic);
            var ctor = scenic.GetConstructors(Flags)[0];
            var kind = Enum.Parse(ctor.GetParameters()[7].ParameterType,"LostAndFound");
            art = ctor.Invoke(new object[]{host.transform, authored.transform,new Vector2(6f,4f),
                42, Array.Empty<Vector3>(),Vector3.zero,null,kind});
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(authored);
        }

        [Test]
        public void CabinetHasSolidBodiesAndFitsExistingReservedArea()
        {
            var p = new Vector3(3f,0f,2f);
            scenic.GetMethod("PigeonholeParcels",Flags).Invoke(art,new object[]{p});
            var mesh = Check("PigeonholeParcels","PigeonholeParcels",p,8, new Vector2(.62f,.46f));
            Assert.That(mesh.bounds.max.y,Is.LessThan(1.37f));
            var obj = host.transform.Find("PigeonholeParcels");
            var boxes = obj.GetComponents<BoxCollider>();
            Assert.That(boxes,Has.Length.EqualTo(3));
            Assert.That(obj.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
            Physics.SyncTransforms();
            foreach (BoxCollider box in boxes)
            {
                Assert.That(box.isTrigger,Is.False);
                Assert.That(box.center.x-box.size.x/2,Is.GreaterThan(-.62f));
                Assert.That(box.center.x+box.size.x/2,Is.LessThan(.62f));
                Assert.That(box.center.z-box.size.z/2,Is.GreaterThan(-.46f));
                Assert.That(box.center.z+box.size.z/2,Is.LessThan(.46f));
                Vector3 center=obj.TransformPoint(box.center);
                Assert.That(box.Raycast(new Ray(center+Vector3.back*2f,Vector3.forward),out _,3f),Is.True);
            }
        }

        [TestCase(false,"ClaimStubs")]
        [TestCase(true,"CollectionStubs")]
        public void PrintedReceiptsHaveCorrectUvAndRemainWalkable(bool collection,string name)
        {
            var p = new Vector3(-3f,0f,-2f);
            scenic.GetMethod("ClaimStubs",Flags).Invoke(art,new object[]{p,collection});
            var mesh=Check(name,"ClaimStubs",p,7,new Vector2(.51f,.30f));
            Assert.That(mesh.bounds.max.y,Is.LessThan(.035f));
            Assert.That(host.transform.Find(name).GetComponentsInChildren<Collider>(),Is.Empty);
            for (int i=0;i<mesh.subMeshCount;i++)
            {
                var coords=mesh.GetTriangles(i).Select(j=>mesh.uv[j]).ToArray();
                Assert.That(coords.Max(v=>v.x)-coords.Min(v=>v.x),Is.GreaterThan(.85f));
                Assert.That(coords.Max(v=>v.y)-coords.Min(v=>v.y),Is.GreaterThan(.85f));
            }
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(7)]
        public void FloorWearIsFlatDeterministicAndNeverBlocksMovement(int pattern)
        {
            var p=new Vector3(3f,0f,-2f);
            host.AddComponent(Type.GetType("FamilyPortrait.Childhood.Stage04BossMeshLease, Assembly-CSharp",true));
            scenic.GetMethod("Footmark",Flags).Invoke(art,new object[]{p,pattern});
            var first=host.transform.Find("Floor wear · scuffed surface");
            Assert.That(first,Is.Not.Null);
            var mesh=first.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount,Is.GreaterThan(30));
            Assert.That(mesh.bounds.size.y,Is.LessThan(.0001f));
            Assert.That(first.localPosition.y,Is.EqualTo(.008f).Within(.0001f));
            Assert.That(mesh.colors.All(c=>c.a>=0&&c.a<=.28f&&c.r<1f&&c.g<1f&&c.b<1f),Is.True);
            Assert.That(mesh.colors.Any(c=>c.a==0f),Is.True,"Feathered edge is essential.");
            Assert.That(first.GetComponentsInChildren<Collider>(),Is.Empty);
            Assert.That(first.GetComponentsInChildren<Light>(),Is.Empty);
            var renderer=first.GetComponent<MeshRenderer>();
            Assert.That(renderer.sharedMaterial.shader.name,Is.EqualTo("FamilyPortrait/ChildhoodIIFloorWear"));
            Assert.That(renderer.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
            scenic.GetMethod("Footmark",Flags).Invoke(art,new object[]{p,pattern});
            CollectionAssert.AreEqual(mesh.vertices,host.transform.GetChild(1).GetComponent<MeshFilter>().sharedMesh.vertices);
            CollectionAssert.AreEqual(mesh.colors,host.transform.GetChild(1).GetComponent<MeshFilter>().sharedMesh.colors);
        }

        private Mesh Check(string name,string source,Vector3 p,int slots,Vector2 extent)
        {
            var child=host.transform.Find(name);
            Assert.That(child,Is.Not.Null);
            Assert.That(child.localPosition,Is.EqualTo(p));
            Assert.That(child.localScale,Is.EqualTo(Vector3.one));
            Assert.That(child.localRotation,Is.EqualTo(Quaternion.identity));
            var m=child.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(m,Is.SameAs(Resources.Load<Mesh>(Path+source+"Native")));
            Assert.That(m.subMeshCount,Is.EqualTo(slots));
            Assert.That(m.bounds.min.x,Is.GreaterThanOrEqualTo(-extent.x));
            Assert.That(m.bounds.max.x,Is.LessThanOrEqualTo(extent.x));
            Assert.That(m.bounds.min.z,Is.GreaterThanOrEqualTo(-extent.y));
            Assert.That(m.bounds.max.z,Is.LessThanOrEqualTo(extent.y));
            Assert.That(m.bounds.min.y,Is.GreaterThan(-.004f));
            var r=child.GetComponent<MeshRenderer>();
            Assert.That(r.sharedMaterials,Has.Length.EqualTo(slots));
            Assert.That(r.sharedMaterials.All(x=>x!=null&&x.GetTexture("_BaseMap")!=null),Is.True);
            Assert.That(r.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
            for(int i=0;i<slots;i++) Assert.That(m.GetIndexCount(i),Is.Positive);
            return m;
        }
    }
}
