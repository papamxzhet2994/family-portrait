#if UNITY_EDITOR
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIMirrorSlideOilclothTests
    {
        private const string Art="Assets/_Game/Art/Environment/ChildhoodII/MirrorSlideAndOilcloth/";
        private static GameObject Open(string room)=>Object.Instantiate(Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor").Templates.Single(t=>t.Identifier==room).Environment);
        private static Transform[] Named(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).Where(t=>t.name==name).OrderBy(t=>t.localPosition.x).ThenBy(t=>t.localPosition.z).ToArray();
        private static void Native(Transform t,string name,string kind,int triangles,float groundTolerance)
        {
            var mesh=t.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh,Is.SameAs(AssetDatabase.LoadAssetAtPath<Mesh>(Art+name+"Native.asset")));
            Assert.That(mesh.subMeshCount,Is.EqualTo(1));
            Assert.That(mesh.GetIndexCount(0)/3,Is.EqualTo(triangles));
            Assert.That(mesh.uv.Length,Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.uv.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1),Is.True);
            Assert.That(mesh.uv.Distinct().Count(),Is.GreaterThan(15));
            var material=t.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(material,Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_Remnant"+kind+".mat")));
            Assert.That(material.GetTexture("_BaseMap"),Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Remnants_Albedo.png")));
            Assert.That(t.GetComponent<MeshRenderer>().bounds.min.y,Is.InRange(-.002f,groundTolerance),t.name+" actual ground");
        }
        [Test]
        public void FiveSilveredShardsAlternateRealShapesAndDoNotBlockPlayer()
        {
            var room=Open("ch2-mirror-seam");
            try
            {
                var shards=Named(room,"Splintered reflection");Assert.That(shards.Length,Is.EqualTo(5));
                for(int i=0;i<shards.Length;i++)
                {
                    var t=shards[i];Native(t,"MirrorShard"+(i%2==0?"A":"B"),"Glass",98,.006f);
                    Assert.That(t.localPosition.y,Is.EqualTo(.012f));
                    Assert.That(t.GetComponentsInChildren<Collider>(),Is.Empty);
                    var mat=t.GetComponent<MeshRenderer>().sharedMaterial;
                    Assert.That(mat.GetFloat("_Metallic"),Is.EqualTo(.57f).Within(.001f));
                    Assert.That(mat.GetFloat("_Smoothness"),Is.EqualTo(.79f).Within(.001f));
                }
            }
            finally{Object.DestroyImmediate(room);}
        }
        [Test]
        public void SevenFamilySlidesHavePhysicalMountAndNoFloorObstacle()
        {
            var room=Open("ch2-faded-projection");
            try
            {
                var slides=Named(room,"Broken slide in its tray");Assert.That(slides.Length,Is.EqualTo(7));
                foreach(var t in slides)
                {
                    Native(t,"BrokenFamilySlide","Slide",150,.007f);
                    Assert.That(t.localPosition.y,Is.EqualTo(.007f));
                    Assert.That(t.GetComponentsInChildren<Collider>(),Is.Empty);
                    var mesh=t.GetComponent<MeshFilter>().sharedMesh;
                    // Atlas tile 2 is the frame and tile 3 contains the supplied family photo negative.
                    Assert.That(mesh.uv.Any(u=>u.x>.75f&&u.y<.5f),Is.True);
                    Assert.That(mesh.uv.Any(u=>u.x>.50f&&u.x<.75f&&u.y<.5f),Is.True);
                }
            }
            finally{Object.DestroyImmediate(room);}
        }
        [Test]
        public void FourGroundedOilclothRemnantsHaveTornFoldedGeometryWithoutCollider()
        {
            var room=Open("ch2-sideways-kitchen");
            try
            {
                var cloth=Named(room,"Oil cloth remnant");Assert.That(cloth.Length,Is.EqualTo(4));
                foreach(var t in cloth)
                {
                    Native(t,"TornOilcloth","Cloth",3500,.006f);
                    Assert.That(t.GetComponent<MeshRenderer>().bounds.size.y,Is.GreaterThan(.025f));
                    Assert.That(t.GetComponentsInChildren<Collider>(),Is.Empty);
                }
            }
            finally{Object.DestroyImmediate(room);}
        }
        [Test]
        public void FiveStrippedBoardsAreGroundedWithPreciselyFittedSolidColliders()
        {
            var room=Open("ch2-mirror-seam");
            try
            {
                var boards=Named(room,"Stripped backboard");Assert.That(boards.Length,Is.EqualTo(5));
                for(int i=0;i<boards.Length;i++)
                {
                    var t=boards[i];Native(t,"StrippedMirrorBackboard"+(i%2==0?"A":"B"),"Wood",152,.002f);
                    var boxes=t.GetComponentsInChildren<BoxCollider>();Assert.That(boxes.Length,Is.EqualTo(1));
                    var box=boxes[0];var mesh=t.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(box.center,Is.EqualTo(mesh.bounds.center));Assert.That(box.size,Is.EqualTo(mesh.bounds.size));
                    Assert.That(box.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                    Assert.That(box.enabled&&!box.isTrigger,Is.True);
                    Physics.SyncTransforms();
                    var center=box.transform.TransformPoint(box.center);var dir=box.transform.forward;
                    Assert.That(box.Raycast(new Ray(center+dir*.50f,-dir),out _,1f),Is.True);
                }
            }
            finally{Object.DestroyImmediate(room);}
        }
    }
}
#endif
