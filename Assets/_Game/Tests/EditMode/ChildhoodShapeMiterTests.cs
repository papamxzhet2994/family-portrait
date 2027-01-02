#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodShapeMiterTests
    {
        private delegate void ApplyShell(Transform environment, ReadOnlySpan<Vector4> cuts, bool mitre);
        private const BindingFlags Methods=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        private static ApplyShell Apply => (ApplyShell)Delegate.CreateDelegate(typeof(ApplyShell),
            Type.GetType("FamilyPortrait.Floors.RoomShapeShell, Assembly-CSharp",true).GetMethod("Apply",Methods));
        private static Transform Walls(Transform environment)=>environment.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Walls and openings");
        private static string Path(Transform t,Transform root)=>t==root?t.name:Path(t.parent,root)+"/"+t.name;
        private static string[] Physical(Transform root)=>root.GetComponentsInChildren<BoxCollider>(true).Select(c=>
            $"{Path(c.transform,root)} {c.gameObject.layer} {c.enabled} {c.isTrigger} {c.gameObject.activeSelf} {c.center.ToString("F6")} {c.size.ToString("F6")} {(root.worldToLocalMatrix*c.transform.localToWorldMatrix).ToString("F6")}").ToArray();
        private static bool Finite(Vector3 v)=>!float.IsNaN(v.x)&&!float.IsInfinity(v.x)&&!float.IsNaN(v.y)&&!float.IsInfinity(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.z);
        [TestCase("hall-shoes")]
        [TestCase("hall-clock")]
        [TestCase("ch2-stretched-hall")]
        [TestCase("ch2-unwound-toyroom")]
        public void MiteredVisibleEndsJoinWithoutChangingPhysicsOrUv(string id)
        {
            string chapter=id.StartsWith("ch2-",StringComparison.Ordinal)?"ChildhoodII":"ChildhoodI";
            var template=AssetDatabase.LoadAssetAtPath<RoomTemplate>($"Assets/_Game/Floors/{chapter}/Layout/{id}.asset");
            var before=Object.Instantiate(template.ShapeEnvironment);
            var after=Object.Instantiate(template.ShapeEnvironment);
            try
            {
                Apply(before.transform,template.ShapeCutouts,false);
                Apply(after.transform,template.ShapeCutouts,true);
                Assert.That(Physical(after.transform),Is.EqualTo(Physical(before.transform)),"All floor/wall/door collider boxes preserve exact local matrices, dimensions and active flags.");
                Transform oldWalls=Walls(before.transform),walls=Walls(after.transform);
                var oldMeshes=oldWalls.GetComponentsInChildren<MeshFilter>(true);
                var meshes=walls.GetComponentsInChildren<MeshFilter>(true);
                Assert.That(meshes.Length,Is.EqualTo(oldMeshes.Length),"No hierarchy or door mesh alterations.");
                int changed=0;
                for(int i=0;i<meshes.Length;i++)
                {
                    Assert.That(Path(meshes[i].transform,walls),Is.EqualTo(Path(oldMeshes[i].transform,oldWalls)));
                    Mesh a=oldMeshes[i].sharedMesh,b=meshes[i].sharedMesh;
                    if(a==b)continue;
                    Assert.That(b.name,Does.EndWith("mitred junction"));
                    Assert.That(b.vertexCount,Is.EqualTo(a.vertexCount));
                    Assert.That(b.subMeshCount,Is.EqualTo(a.subMeshCount));
                    for(int sm=0;sm<a.subMeshCount;sm++)Assert.That(b.GetTriangles(sm),Is.EqualTo(a.GetTriangles(sm)));
                    Assert.That(b.uv,Is.EqualTo(a.uv),"Original albedo UVs, no material replacement.");
                    Assert.That(b.uv2,Is.EqualTo(a.uv2),"Secondary UV retained.");
                    Assert.That(meshes[i].GetComponent<Renderer>().sharedMaterials,Is.EqualTo(oldMeshes[i].GetComponent<Renderer>().sharedMaterials));
                    Assert.That(b.normals.Length,Is.EqualTo(b.vertexCount));
                    Assert.That(b.normals.All(n=>Finite(n)&&Mathf.Abs(n.magnitude-1)<.01f),Is.True,"Original normals correctly transformed.");
                    if(a.tangents.Length==a.vertexCount)
                    {
                        Assert.That(b.tangents.Length,Is.EqualTo(a.tangents.Length));
                        for(int v=0;v<b.vertexCount;v++)
                        {
                            Vector4 tangent=b.tangents[v];Vector3 t=new(tangent.x,tangent.y,tangent.z);
                            Assert.That(Finite(t)&&Mathf.Abs(t.magnitude-1)<.01f&&Mathf.Abs(Vector3.Dot(t,b.normals[v]))<.01f,Is.True);
                            Assert.That(tangent.w,Is.EqualTo(a.tangents[v].w));
                        }
                    }
                    changed++;
                }
                Assert.That(changed,Is.GreaterThanOrEqualTo(template.ShapeCutouts.Length*10),"Both plinth and wall/baseboard terminal pieces modified.");
                const float h=.11f;
                foreach(Vector4 cut in template.ShapeCutouts)
                {
                    bool west=cut.x<0,north=cut.y>0;
                    var ox=west?Vector3.left:Vector3.right;var oz=north?Vector3.forward:Vector3.back;
                    float ix=(west?cut.z:cut.x)+ox.x*h,iz=(north?cut.y:cut.w)+oz.z*h;
                    float ex=ox.x*8.11f,ez=oz.z*6.11f;
                    Check(new Vector3(ix,0,iz),ox,oz);
                    Check(new Vector3(ex,0,iz),-ox,-oz);
                    Check(new Vector3(ix,0,ez),-oz,-ox);
                }
                void Check(Vector3 point,Vector3 a,Vector3 b)
                {
                    CheckSide(a,b);CheckSide(b,a);
                    void CheckSide(Vector3 along,Vector3 other)
                    {
                        int matched=0;
                        foreach(var filter in meshes.Where(f=>f.sharedMesh&&f.sharedMesh.name.EndsWith("mitred junction")))
                        {
                            Transform module=filter.transform;
                            while(module!=walls&&!module.TryGetComponent<BoxCollider>(out _))module=module.parent;
                            if(module==walls||!module.TryGetComponent<BoxCollider>(out var box))continue;
                            Vector3 axis=walls.InverseTransformVector(module.TransformVector(Vector3.right));
                            Vector3 delta=walls.InverseTransformPoint(module.TransformPoint(box.center))-point;delta.y=0f;
                            float d=Vector3.Dot(delta,along);
                            if(Mathf.Abs(Vector3.Dot(axis.normalized,along))<.999f || d<=0f ||
                                (delta-along*d).sqrMagnitude>.0009f || Mathf.Abs(d-axis.magnitude*box.size.x*.5f)>.45f)continue;
                            var matrix=walls.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                            var signed=filter.sharedMesh.vertices.Select(v=>Vector3.Dot(matrix.MultiplyPoint3x4(v)-point,along-other)).ToArray();
                            Assert.That(signed.Min(),Is.GreaterThanOrEqualTo(-.003f),$"{id} {point}, crossing plane: {filter.name}");
                            Assert.That(signed.Count(x=>Mathf.Abs(x)<.003f),Is.GreaterThanOrEqualTo(3),$"{id} {point}, unsealed cap: {filter.name}");
                            matched++;
                        }
                        Assert.That(matched,Is.GreaterThanOrEqualTo(2),$"{id} {point} both plinth/baseboard terminate on shared plane.");
                    }
                }
            }
            finally{Object.DestroyImmediate(before);Object.DestroyImmediate(after);}
        }
    }
}
#endif
