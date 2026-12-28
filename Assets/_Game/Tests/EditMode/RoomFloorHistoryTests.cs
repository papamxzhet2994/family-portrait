using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class RoomFloorHistoryTests
    {
        private delegate void BuildDelegate(Transform parent,string id,Vector2 size,ReadOnlySpan<Vector4> cutouts);
        private static BuildDelegate Build =>
            (BuildDelegate)Type.GetType("FamilyPortrait.Environment.RoomFloorHistory, Assembly-CSharp",true)
                .GetMethod("Build",BindingFlags.NonPublic|BindingFlags.Static)
                .CreateDelegate(typeof(BuildDelegate));

        [TestCase("hall-clock",16,12,.015f)]
        [TestCase("ch2-missing-water",16,12,.015f)]
        [TestCase("school1-vestibule",16,12,.066f)]
        [TestCase("school1-long-corridor",20,8.5f,.066f)]
        [TestCase("school1-back-stairs",10,16,.066f)]
        public void SingleDeterministicBatchSurvivesInactiveDressingAndRepeatedBuild(
            string id,float width,float depth,float height)
        {
            var room=new GameObject("Test history room");
            room.SetActive(false);
            var rig=new GameObject("Test history rig");
            rig.transform.SetParent(room.transform,false);
            Mesh mesh=null;
            try
            {
                Build(rig.transform,id,new Vector2(width,depth),default);
                var node=rig.transform.Find("Room floor history");
                Assert.That(node,Is.Not.Null);
                var filter=node.GetComponent<MeshFilter>();
                mesh=filter.sharedMesh;
                Assert.That(mesh,Is.Not.Null);
                Assert.That(mesh.subMeshCount,Is.EqualTo(1));
                Assert.That(mesh.vertexCount,Is.InRange(4,88));
                var before=mesh.vertices;
                var attributes=new List<Vector4>();
                mesh.GetUVs(1,attributes);
                Assert.That(attributes.Count,Is.EqualTo(before.Length));
                Assert.That(attributes.All(a=>a.z>0 && a.z<=.34f && a.x>=0 && a.x<=4),Is.True);
                Assert.That(before.All(v=>Mathf.Abs(v.y-height)<.00001f &&
                    Mathf.Abs(v.x)<=width*.5f-.179f && Mathf.Abs(v.z)<=depth*.5f-.179f &&
                    Mathf.Abs(v.x)>=1.379f && Mathf.Abs(v.z)>=1.379f),Is.True);
                var renderer=node.GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterial,Is.SameAs(Resources.Load<Material>("RoomFloorHistory")));
                Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader),Is.False);
                Assert.That(renderer.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(renderer.receiveShadows,Is.False);
                Assert.That(room.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(room.GetComponentsInChildren<Light>(true),Is.Empty);

                Build(rig.transform,id,new Vector2(width,depth),default);
                Assert.That(rig.transform.childCount,Is.EqualTo(1));
                Assert.That(filter.sharedMesh,Is.SameAs(mesh));
                Assert.That(mesh.vertices,Is.EqualTo(before));
                // Repeated Build can receive the actual shape after warmup.
                Vector4[] hole={new(1.38f,1.38f,width*.5f,depth*.5f)};
                Build(rig.transform,id,new Vector2(width,depth),hole);
                Assert.That(filter.sharedMesh,Is.SameAs(mesh));
                Assert.That(mesh.vertices.All(v=>!(v.x>1.38f && v.z>1.38f)),Is.True);
            }
            finally
            {
                // A real visited room is enabled before retirement; verify
                // generated meshes are released rather than left behind.
                room.SetActive(true);
                UnityEngine.Object.DestroyImmediate(room);
            }
            Assert.That(!mesh,Is.True);
        }

        [TestCase("school1-classroom",true)]
        [TestCase("hall-clock",true)]
        [TestCase("school1-assembly-hall",false)]
        public void BroadWearStaysInPerimeterAndOutOfBossArena(string id,bool expected)
        {
            var room=new GameObject("Floor wear composition");
            try
            {
                Build(room.transform,id,new Vector2(16,12),default);
                var mesh=room.transform.Find("Room floor history").GetComponent<MeshFilter>().sharedMesh;
                var attrs=new List<Vector4>(); mesh.GetUVs(1,attrs);
                var broad=Enumerable.Range(0,attrs.Count).Where(i=>attrs[i].x==4).ToArray();
                Assert.That(broad.Length>0,Is.EqualTo(expected));
                Assert.That(broad.Length,Is.LessThanOrEqualTo(8));
                var vertices=mesh.vertices;
                foreach(int i in broad)
                {
                    Assert.That(Mathf.Abs(vertices[i].x),Is.GreaterThanOrEqualTo(1.379f));
                    Assert.That(Mathf.Abs(vertices[i].z),Is.GreaterThanOrEqualTo(1.379f));
                    Assert.That(attrs[i].z,Is.InRange(.12f,.24f));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [TestCase("school1-vestibule",16,12,true)]
        [TestCase("school1-long-corridor",20,8.5f,false)]
        [TestCase("school1-service-closet",12,10,true)]
        [TestCase("school1-toilets",16,12,true)]
        public void RadiatorStainsOnlyFollowActualBakedRoomFixtures(string id,float w,float h,bool expected)
        {
            var room=new GameObject("History fixture test");
            try
            {
                Build(room.transform,id,new Vector2(w,h),default);
                var mesh=room.transform.Find("Room floor history").GetComponent<MeshFilter>().sharedMesh;
                var attrs=new List<Vector4>(); mesh.GetUVs(1,attrs);
                Assert.That(attrs.Any(a=>a.x==3),Is.EqualTo(expected));
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }
    }
}
