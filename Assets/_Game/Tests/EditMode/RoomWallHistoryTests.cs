using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class RoomWallHistoryTests
    {
        private delegate void BuildHistory(Transform parent,string id,Vector2 size,ReadOnlySpan<Vector4> cutouts);

        [Test]
        public void RealWallProbeSurvivesInactiveRootRebuildAndCutouts()
        {
            var type=Type.GetType("FamilyPortrait.Environment.RoomWallHistory, Assembly-CSharp",true);
            var build=(BuildHistory)type.GetMethod("Build",BindingFlags.Static|BindingFlags.NonPublic)
                .CreateDelegate(typeof(BuildHistory));
            var room=new GameObject("Synthetic room");
            room.SetActive(false);
            var rig=new GameObject("Rig").transform;
            rig.SetParent(room.transform,false);
            var wall=new GameObject("Full height north and west walls",typeof(MeshFilter),typeof(MeshRenderer));
            wall.transform.SetParent(room.transform,false);
            var surface=new Mesh {name="Test solid wall mesh"};
            surface.vertices=new[]
            {
                new Vector3(-7.88f,0,5.88f),new Vector3(7.88f,0,5.88f),new Vector3(7.88f,3,5.88f),new Vector3(-7.88f,3,5.88f),
                new Vector3(-7.88f,0,-6),new Vector3(-7.88f,0,6),new Vector3(-7.88f,3,6),new Vector3(-7.88f,3,-6)
            };
            surface.triangles=new[]{0,2,1,0,3,2,4,6,5,4,7,6};
            wall.GetComponent<MeshFilter>().sharedMesh=surface;
            Mesh generated=null;
            try
            {
                var size=new Vector2(16,12);
                build(rig,"playroom-rabbit",size,Array.Empty<Vector4>());
                var node=rig.Find("Room wall history");
                Assert.That(node,Is.Not.Null);
                generated=node.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(generated.vertexCount,Is.InRange(20,2500));
                Assert.That(node.GetComponent<MeshRenderer>().sharedMaterial,Is.SameAs(Resources.Load<Material>("RoomWallHistory")));
                Assert.That(node.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(node.GetComponentsInChildren<Light>(true),Is.Empty);
                var first=generated.vertices;
                build(rig,"playroom-rabbit",size,Array.Empty<Vector4>());
                Assert.That(node.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(generated));
                Assert.That(generated.vertices,Is.EqualTo(first));
                Assert.That(rig.childCount,Is.EqualTo(1));
                var cut=new Vector4(-8,2.7f,-4,6);
                build(rig,"ch2-drawing-wall",size,new[]{cut});
                Assert.That(node.gameObject.activeSelf,Is.True);
                Assert.That(node.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(generated));
                foreach(var p in generated.vertices)
                {
                    Assert.That(Mathf.Abs(p.z-5.88f)<.14f || Mathf.Abs(p.x+7.88f)<.14f,Is.True);
                    Assert.That(p.x>cut.x && p.x<cut.z && p.z>cut.y&&p.z<cut.w,Is.False);
                    Assert.That((p.z>5.5f&&Mathf.Abs(p.x)<1.1f)||(p.x< -7.5f&&Mathf.Abs(p.z)<1.1f),Is.False);
                }
                build(rig,"dinner-arena",size,Array.Empty<Vector4>());
                Assert.That(node.gameObject.activeSelf,Is.False);
            }
            finally
            {
                Object.DestroyImmediate(room);
                if(generated)Object.DestroyImmediate(generated);
                Object.DestroyImmediate(surface);
            }
        }

        [Test]
        public void MissingOrObstructedWallCreatesNoFloatingDecal()
        {
            var type=Type.GetType("FamilyPortrait.Environment.RoomWallHistory, Assembly-CSharp",true);
            var build=(BuildHistory)type.GetMethod("Build",BindingFlags.Static|BindingFlags.NonPublic)
                .CreateDelegate(typeof(BuildHistory));
            var room=new GameObject("Missing walls");
            var rig=new GameObject("Rig").transform;
            rig.SetParent(room.transform,false);
            try
            {
                build(rig,"school1-classroom",new Vector2(16,12),Array.Empty<Vector4>());
                Assert.That(rig.Find("Room wall history"),Is.Null);
            }
            finally {Object.DestroyImmediate(room);}
        }
        [TestCase("SchoolI","school1-classroom")]
        [TestCase("SchoolI","school1-reading-room")]
        [TestCase("SchoolI","school1-long-corridor")]
        [TestCase("ChildhoodI","playroom-rabbit")]
        [TestCase("ChildhoodII","ch2-drawing-wall")]
        public void ActualAuthoredPrefabProvidesVisibleWallHistory(string floor,string id)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Floors/"+floor+"/Rooms/"+id+".prefab");
            Assert.That(prefab,Is.Not.Null,id);
            var room=Object.Instantiate(prefab);
            room.SetActive(false);
            Mesh generated=null;
            try
            {
                var look=AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
                Assert.That(look,Is.Not.Null);
                var fill=new GameObject("Test fill").AddComponent<Light>();
                fill.transform.SetParent(room.transform,false);
                fill.type=LightType.Point;
                fill.intensity=10f;fill.range=15f;
                var apply=look.GetType().GetMethod("Apply");
                var rig=(Component)apply.Invoke(look,new object[]{room.transform,id,new Vector2(16,12),fill,null});
                Assert.That(rig,Is.Not.Null,id);
                var node=rig.transform.Find("Room wall history");
                Assert.That(node,Is.Not.Null,id+" did not generate any wall traces");
                Assert.That(node.gameObject.activeSelf,Is.True,id);
                generated=node.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(generated.vertexCount,Is.GreaterThanOrEqualTo(20),id);
                Assert.That(generated.vertices.All(p=> (p.z>5.5f&&Mathf.Abs(p.x)>1.1f) ||
                    (p.x< -7.5f&&Mathf.Abs(p.z)>1.1f)),Is.True,id);
                Assert.That(node.GetComponentsInChildren<Collider>(true),Is.Empty,id);
            }
            finally
            {
                Object.DestroyImmediate(room);
                if(generated)Object.DestroyImmediate(generated);
            }
        }
    }
}
