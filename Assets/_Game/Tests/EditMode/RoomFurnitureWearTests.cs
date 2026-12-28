using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class RoomFurnitureWearTests
    {
        private delegate void BuildWear(Transform rig,string id,Vector2 size,ReadOnlySpan<Vector4> holes);
        [Test]
        public void ClassroomCreatesOneSmallDeterministicWearBatchWithoutColliders()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Floors/SchoolI/Rooms/school1-classroom.prefab");
            Assert.That(prefab,Is.Not.Null);
            var room=UnityEngine.Object.Instantiate(prefab);
            try
            {
                var rig=new GameObject("Test rig"); rig.transform.SetParent(room.transform,false);
                var type=Type.GetType("FamilyPortrait.Environment.RoomFurnitureWear, Assembly-CSharp",true);
                var build=(BuildWear)type.GetMethod("Build",BindingFlags.Static|BindingFlags.NonPublic)
                    .CreateDelegate(typeof(BuildWear));
                int colliders=room.GetComponentsInChildren<Collider>(true).Length;
                build(rig.transform,"school1-classroom",new Vector2(16,12),Array.Empty<Vector4>());
                var node=rig.transform.Find("Room furniture wear");
                Assert.That(node,Is.Not.Null);
                var mesh=node.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount,Is.InRange(6,360));
                Assert.That(node.GetComponent<MeshRenderer>().sharedMaterial.name,Is.EqualTo("Furniture exposed veneer"));
                foreach(var p in mesh.vertices)
                { Assert.That(p.y,Is.GreaterThan(.20f)); Assert.That(Mathf.Abs(p.x),Is.LessThan(8.01f)); Assert.That(Mathf.Abs(p.z),Is.LessThan(6.01f)); }
                var verts=mesh.vertices;
                build(rig.transform,"school1-classroom",new Vector2(16,12),Array.Empty<Vector4>());
                Assert.That(rig.transform.childCount,Is.EqualTo(1));
                Assert.That(mesh.vertices,Is.EqualTo(verts));
                Assert.That(room.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(colliders));
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }
    }
}
