using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class RoomObjectHistoryTests
    {
        private delegate void BuildHistory(Transform parent,string id,Vector2 size,ReadOnlySpan<Vector4> cutouts);

        [TestCase("living-after")]
        [TestCase("ch2-nursery-after")]
        [TestCase("school1-classroom")]
        public void HistoryIsContextualAndRebuildsWithinRealFloor(string id)
        {
            var method=Type.GetType("FamilyPortrait.Environment.RoomObjectHistory, Assembly-CSharp",true)
                .GetMethod("Build",BindingFlags.NonPublic|BindingFlags.Static);
            var build=(BuildHistory)method.CreateDelegate(typeof(BuildHistory));
            GameObject room=new("History test room");
            GameObject rig=new("Room lighting");
            rig.transform.SetParent(room.transform,false);
            var box=new GameObject("Furniture");
            box.transform.SetParent(room.transform,false);
            box.transform.localPosition=new Vector3(5,0,3.8f);
            var solid=box.AddComponent<BoxCollider>();
            solid.center=new Vector3(0,.4f,0);solid.size=new Vector3(1,.8f,1);
            // Exercise the runtime's intentionally dormant assembly path.
            room.SetActive(false);
            Mesh generated=null;
            try
            {
                build(rig.transform,id,new Vector2(16,12),Array.Empty<Vector4>());
                var node=rig.transform.Find("Room object history");
                Assert.That(node,Is.Not.Null);
                var filter=node.GetComponent<MeshFilter>();
                generated=filter.sharedMesh;
                Assert.That(generated.vertexCount,Is.GreaterThan(80));
                Assert.That(generated.vertexCount,Is.LessThan(12000));
                Assert.That(generated.subMeshCount,Is.InRange(2,6));
                Assert.That(node.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(generated.vertices.All(p=>Mathf.Abs(p.x)>1.65f && Mathf.Abs(p.z)>1.65f),Is.True);
                Assert.That(generated.vertices.All(p=>p.x<4.5f||p.x>5.5f||p.z<3.3f||p.z>4.3f),Is.True);
                build(rig.transform,id,new Vector2(16,12),new [] { new Vector4(2,2,8,6) });
                Assert.That(rig.transform.childCount,Is.EqualTo(1));
                Assert.That(rig.transform.Find("Room object history").GetComponent<MeshFilter>().sharedMesh,Is.SameAs(generated));
                Assert.That(generated.vertices.All(p=>p.x<2f||p.x>8f||p.z<2f||p.z>6f),Is.True);
            }
            finally
            {
                // Activate once to guarantee Unity's OnDestroy on a dormant test object.
                room.SetActive(true);
                UnityEngine.Object.DestroyImmediate(room);
                Assert.That(generated==null,Is.True);
            }
        }
    }
}
