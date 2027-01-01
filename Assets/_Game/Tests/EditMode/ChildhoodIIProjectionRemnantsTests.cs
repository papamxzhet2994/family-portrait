#if UNITY_EDITOR
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIProjectionRemnantsTests
    {
        private const string Art="Assets/_Game/Art/Environment/ChildhoodII/ProjectionScreenAndRemnants/";
        private static GameObject Open(string room)=>Object.Instantiate(Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor").Templates.Single(t=>t.Identifier==room).Environment);
        private static Transform[] Named(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).Where(t=>t.name==name).ToArray();
        private static Mesh AssertNative(Transform t,string name,int tris)
        {
            var mesh=t.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh,Is.SameAs(AssetDatabase.LoadAssetAtPath<Mesh>(Art+name+"Native.asset")));
            Assert.That(mesh.subMeshCount,Is.EqualTo(1));
            Assert.That(mesh.GetIndexCount(0)/3,Is.EqualTo(tris));
            Assert.That(mesh.uv.Length,Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.uv.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1),Is.True);
            Assert.That(mesh.uv.Distinct().Count(),Is.GreaterThan(30));
            var material=t.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(material,Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_CH2_ProjectionRemnants.mat")));
            Assert.That(material.GetTexture("_BaseMap"),Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"ScreenRemnants_Albedo.png")));
            return mesh;
        }
        [Test]
        public void FreestandingScreenIsGroundedAndOldOpticalTargetHitsCloth()
        {
            var room=Open("ch2-faded-projection");
            try
            {
                var screen=Named(room,"Blank projection patch").Single();
                var mesh=AssertNative(screen,"FadedProjectionScreen",5328);
                Assert.That(screen.localPosition,Is.EqualTo(new Vector3(3.9f,1.25f,5.04f)));
                Assert.That(screen.localScale,Is.EqualTo(new Vector3(2.85f,1.62f,.015f)));
                Assert.That(screen.localRotation,Is.EqualTo(Quaternion.identity));
                Assert.That(screen.GetComponent<MeshRenderer>().bounds.min.y,Is.EqualTo(0f).Within(.001f));
                var solids=screen.GetComponentsInChildren<BoxCollider>();
                Assert.That(solids.Length,Is.EqualTo(5));
                Assert.That(solids.All(b=>b.enabled&&!b.isTrigger&&b.gameObject.layer==LayerMask.NameToLayer("EnvironmentSolid")),Is.True);
                Assert.That(screen.GetComponentsInChildren<Light>(),Is.Empty);
                var probe=screen.gameObject.AddComponent<MeshCollider>();probe.sharedMesh=mesh;
                Physics.SyncTransforms();
                var target=screen.TransformPoint(new Vector3(0,0,-.5f));
                var dir=screen.TransformDirection(Vector3.back);
                Assert.That(probe.Raycast(new Ray(target+dir*.14f,-dir),out var hit,.30f),Is.True);
                Assert.That(Vector3.Distance(hit.point,target),Is.LessThan(.004f),"The optical ray still strikes the original canvas center.");
            }
            finally{Object.DestroyImmediate(room);}
        }
        [Test]
        public void FourFoldedPaperScrapsAreGroundedWithoutSolidCollider()
        {
            var room=Open("ch2-unclaimed-gifts");
            try
            {
                var scraps=Named(room,"Gift wrapping folded inward");
                Assert.That(scraps.Length,Is.EqualTo(4));
                foreach(var t in scraps)
                {
                    AssertNative(t,"CrumpledGiftWrap",1560);
                    Assert.That(t.GetComponentsInChildren<Collider>(),Is.Empty);
                    var bounds=t.GetComponent<MeshRenderer>().bounds;
                    Assert.That(bounds.min.y,Is.InRange(-.025f,.045f));
                    Assert.That(bounds.size.y,Is.LessThan(.105f));
                }
            }
            finally{Object.DestroyImmediate(room);}
        }
        [Test]
        public void LegacyKitchenPullsAreInactiveAndFiveApprovedDoorsKeepTheirNativeMeshes()
        {
            var room=Open("ch2-sideways-kitchen");
            try
            {
                var pulls=Named(room,"Pull handle");
                Assert.That(pulls.Length,Is.EqualTo(5));
                Assert.That(pulls.All(t=>!t.gameObject.activeSelf&&t.GetComponentsInChildren<Collider>(true).Length==0),Is.True);
                var doors=Named(room,"Loose enamel door");
                Assert.That(doors.Length,Is.EqualTo(5));
                Assert.That(doors.All(t=>t.gameObject.activeSelf&&t.GetComponent<MeshRenderer>().enabled),Is.True);
                CollectionAssert.AreEquivalent(Enumerable.Range(0,5).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(
                    $"Assets/_Game/Art/Environment/ChildhoodII/SidewaysKitchen/LooseEnamelDoor_{i:00}Native.asset")),
                    doors.Select(t=>t.GetComponent<MeshFilter>().sharedMesh));
            }
            finally{Object.DestroyImmediate(room);}
        }
    }
}
#endif