#if UNITY_EDITOR
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIWornDetailsTests
    {
        const string Art="Assets/_Game/Art/Environment/ChildhoodII/WornDetails/";
        static readonly string[] Rooms={ "ch2-crooked-gallery","ch2-disconnected-room","ch2-folded-luggage","ch2-landing","ch2-linen-canyon","ch2-nursery-after","ch2-nursery-stage","ch2-sideways-kitchen","ch2-supply-counter","ch2-television-tide","ch2-unclaimed-gifts" };
        static Transform[] Named(GameObject root,string n)=>root.GetComponentsInChildren<Transform>(true).Where(t=>t.name==n).ToArray();
        static GameObject Open(string room)=>Object.Instantiate(Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor").Templates.Single(t=>t.Identifier==room).Environment);
        static void Native(Transform t,string prefix,int slots)
        {
            var f=t.GetComponent<MeshFilter>();var m=f.sharedMesh;
            Assert.That(m,Is.Not.Null);
            StringAssert.StartsWith(Art+prefix,AssetDatabase.GetAssetPath(m));
            Assert.That(m.subMeshCount,Is.EqualTo(slots));
            Assert.That(m.vertexCount,Is.GreaterThan(20));
            Assert.That(m.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)),Is.True);
            Assert.That(m.uv.Length,Is.EqualTo(m.vertexCount));
            Assert.That(t.GetComponentsInChildren<Collider>(true),Is.Empty);
            Assert.That(t.GetComponent<MeshRenderer>().sharedMaterials.Length,Is.EqualTo(slots));
        }
        [TestCase("ch2-crooked-gallery",6,33,11,0,0)]
        [TestCase("ch2-disconnected-room",0,3,1,7,0)]
        [TestCase("ch2-folded-luggage",0,3,1,0,0)]
        [TestCase("ch2-landing",5,6,2,0,0)]
        [TestCase("ch2-linen-canyon",5,6,2,0,0)]
        [TestCase("ch2-nursery-after",4,3,1,0,0)]
        [TestCase("ch2-nursery-stage",0,3,1,0,0)]
        [TestCase("ch2-sideways-kitchen",6,3,1,0,0)]
        [TestCase("ch2-supply-counter",0,3,1,0,0)]
        [TestCase("ch2-television-tide",8,6,2,0,4)]
        [TestCase("ch2-unclaimed-gifts",4,15,5,0,0)]
        public void WornDetailsAreRealMeshesAndKeepPassagesClear(string key,int seams,int cracks,int tears,int wires,int boards)
        {
            var root=Open(key);
            try
            {
                var a=Named(root,"Seam in the parquet");Assert.That(a.Length,Is.EqualTo(seams));
                foreach(var t in a){Native(t,"ParquetSplit",1);var r=t.GetComponent<MeshRenderer>();Assert.That(r.bounds.size.y,Is.LessThan(.001f));Assert.That(r.bounds.center.y,Is.EqualTo(.005f).Within(.002f));Assert.That(r.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));}
                var b=Named(root,"Glass fracture");Assert.That(b.Length,Is.EqualTo(cracks));
                foreach(var group in b.GroupBy(t=>t.parent))
                {
                    Assert.That(group.Count(),Is.EqualTo(3));Assert.That(group.Key.Find("Existing family print"),Is.Not.Null);
                    var photo=group.Key.Find("Existing family print");var photoMesh=photo.GetComponent<MeshFilter>().sharedMesh;
                    StringAssert.StartsWith(Art+"FamilyPrint",AssetDatabase.GetAssetPath(photoMesh));
                    Assert.That(photo.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap"),Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/V4 Family Print.jpg")));
                    Assert.That(photoMesh.vertexCount,Is.EqualTo(4));Assert.That(photoMesh.uv[0].y,Is.Zero);Assert.That(photoMesh.uv[1].y,Is.EqualTo(1f));Assert.That(photoMesh.uv[0].x,Is.LessThan(photoMesh.uv[3].x));
                    float uvWidth=Mathf.Abs(photoMesh.uv[0].x-photoMesh.uv[3].x);
                    Assert.That(.56f*photoMesh.bounds.size.x/(.68f*photoMesh.bounds.size.y),Is.EqualTo(640f/300f*uvWidth).Within(.001f));
                    Assert.That(group.Select(t=>t.GetComponent<MeshFilter>().sharedMesh).Distinct().Count(),Is.EqualTo(3));
                    foreach(var t in group){Native(t,"GlassImpact",2);var m=t.GetComponent<MeshFilter>().sharedMesh;Assert.That(m.bounds.min.x,Is.GreaterThan(-.283f));Assert.That(m.bounds.max.x,Is.LessThan(.29f));Assert.That(m.bounds.min.y,Is.GreaterThan(-.32f));Assert.That(m.bounds.max.y,Is.LessThan(.373f));Assert.That(m.bounds.size.z,Is.LessThan(.002f));Assert.That(t.localPosition,Is.EqualTo(Vector3.zero));}
                }
                var c=Named(root,"Tear through the print");Assert.That(c.Length,Is.EqualTo(tears));
                foreach(var t in c){Native(t,"PrintTear",1);Assert.That(t.GetComponent<MeshFilter>().sharedMesh.bounds.size.z,Is.Zero);}
                var d=Named(root,"Cable cut at the baseboard");Assert.That(d.Length,Is.EqualTo(wires));
                foreach(var t in d){Native(t,"CutCable",3);var r=t.GetComponent<MeshRenderer>();Assert.That(r.bounds.min.y,Is.InRange(-.002f,.01f));Assert.That(r.bounds.max.y,Is.LessThan(.04f));Assert.That(r.sharedMaterials[2].name,Is.EqualTo("FP_CableCopper"));}
                var e=Named(root,"Scrap of floor lifted by damp");Assert.That(e.Length,Is.EqualTo(boards));
                foreach(var t in e){Native(t,"DampParquetShard",1);var r=t.GetComponent<MeshRenderer>();Assert.That(r.bounds.min.y,Is.InRange(0,.01f));Assert.That(r.bounds.size.y,Is.InRange(.03f,.065f));Assert.That(r.sharedMaterial.GetTexture("_BaseMap"),Is.Not.Null);}
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
#endif
