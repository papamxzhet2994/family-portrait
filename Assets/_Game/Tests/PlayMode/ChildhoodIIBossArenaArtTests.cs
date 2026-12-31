#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEngine.Rendering;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIBossArenaArtTests
    {
        private static readonly Type Art = Type.GetType(
            "FamilyPortrait.Floors.ChildhoodIIBossArenaArt, Assembly-CSharp", true);
        private static readonly MethodInfo Dress = Art.GetMethod("Dress", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly string[] Arenas = { "ch2-puppet-master", "ch2-other-me", "ch2-uninvited" };

        [Test]
        public void MissingDetailedResourceNeverCreatesAInvisibleOrBlockingObject()
        {
            var parent=new GameObject("Fallback fixture");
            try
            {
                var owned=new List<Material>();
                var install=Art.GetMethod("InstallDetailed",BindingFlags.Static|BindingFlags.NonPublic);
                object[] args={parent.transform,"AbsentArenaAsset",Vector3.zero,Quaternion.identity,Shader.Find("Universal Render Pipeline/Lit"),owned,null};
                Assert.That(install.Invoke(null,args),Is.EqualTo(false));
                Assert.That(args[6],Is.Null);
                Assert.That(parent.transform.childCount,Is.Zero);
                Assert.That(owned,Is.Empty);
            }
            finally {Object.DestroyImmediate(parent);}
        }

        [Test]
        public void NativeApprovedModelsRetainMeshesAndMaterials()
        {
            foreach(string name in new[]{"PuppetTheatre","MirrorGallery","EmptySupper","DrawingHouse"})
            {
                var asset=Resources.Load<GameObject>($"ChildhoodIIBossArt/{name}/{name}_Static");Assert.That(asset,Is.Not.Null);
                var mf=asset.GetComponentsInChildren<MeshFilter>(true).Single();var mesh=mf.sharedMesh;
                var r=asset.GetComponentsInChildren<MeshRenderer>(true).Single();
                Debug.Log($"FP_ARENA_NATIVE {name} tris={Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(long)mesh.GetIndexCount(i)/3)} bounds={mesh.bounds} materials={string.Join(",",r.sharedMaterials.Select(m=>m.name))}");
                Assert.That(asset.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(asset.GetComponentsInChildren<Rigidbody>(true),Is.Empty);
                Assert.That(r.sharedMaterials.Length,Is.EqualTo(mesh.subMeshCount));
                Assert.That(mesh.HasVertexAttribute(VertexAttribute.TexCoord0),Is.True);
                // Native Unity removes 138 theatre and 90 supper exact zero-area FBX faces, verified independently in Blender.
                int expected=name switch {"PuppetTheatre"=>11030,"MirrorGallery"=>4101,"EmptySupper"=>8112,_=>2828};
                Assert.That(Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(long)mesh.GetIndexCount(i)/3),Is.EqualTo(expected));
            }
        }

        [Test]
        public void NewArenaDressingIsDistinctBatchedAndNeverBlocksTheFourApproaches()
        {
            var silhouettes = new HashSet<int>();
            foreach (string arena in Arenas)
            {
                var room = new GameObject("Test arena at an arbitrary floor cell");
                room.transform.position = new Vector3(88f, 0f, -20f);
                try
                {
                    Vector2 interior = new(16f, 12f);
                    Dress.Invoke(null, new object[] { room.transform, arena, interior, Vector3.zero });
                    Dress.Invoke(null, new object[] { room.transform, arena, interior, Vector3.zero });
                    Assert.That(room.transform.childCount, Is.EqualTo(1));
                    Assert.That(room.GetComponentsInChildren<Collider>(true), Is.Empty);
                    var meshes = room.GetComponentsInChildren<MeshFilter>(true);
                    Assert.That(meshes.Length, Is.EqualTo(3),arena+" one original peripheral batch plus two detailed rear models");
                    Mesh mesh = meshes[0].sharedMesh;
                    Assert.That(mesh.vertexCount, Is.InRange(100, 3000));
                    Assert.That(mesh.subMeshCount, Is.EqualTo(7));
                    Assert.That(silhouettes.Add(mesh.vertexCount), Is.True, arena);
                    Assert.That(room.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(2));
                    string model=arena==Arenas[0]?"PuppetTheatre":arena==Arenas[1]?"MirrorGallery":"EmptySupper";
                    int triangles=arena==Arenas[0]?11030:arena==Arenas[1]?4101:8112;
                    var details=room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.transform.parent!=null && r.transform.root==room.transform && r.sharedMaterials.Any(m=>m.name.StartsWith(model+" / ",StringComparison.Ordinal))).ToArray();
                    Assert.That(details.Length,Is.EqualTo(2),arena);
                    foreach(var render in details)
                    {
                        var imported=render.GetComponent<MeshFilter>().sharedMesh;
                        Assert.That(Enumerable.Range(0,imported.subMeshCount).Sum(i=>(long)imported.GetIndexCount(i)/3),Is.EqualTo(triangles));
                        Assert.That(render.bounds.min.y,Is.EqualTo(room.transform.position.y).Within(.015f));
                        Bounds box=render.bounds;Vector3 c=room.transform.InverseTransformPoint(box.center);
                        Assert.That(Mathf.Abs(c.x)-box.extents.x,Is.GreaterThan(1.61f));
                        Assert.That(Mathf.Abs(c.z)-box.extents.z,Is.GreaterThan(1.58f));
                        Assert.That(Mathf.Abs(c.x)+box.extents.x,Is.LessThan(interior.x*.5f-.09f));
                        Assert.That(Mathf.Abs(c.z)+box.extents.z,Is.LessThan(interior.y*.5f-.09f));
                        Assert.That(render.sharedMaterials.All(m=>m && m.shader && m.shader.isSupported && !ShaderUtil.ShaderHasError(m.shader)),Is.True);
                        Assert.That(render.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
                        var glass=render.sharedMaterials.Where(m=>m.shader.name=="FamilyPortrait/StaticAntiqueMirror").ToArray();
                        Assert.That(glass.Length,Is.EqualTo(arena==Arenas[1]?1:0));
                        if(glass.Length!=0)
                        {
                            Assert.That(glass[0].GetTexture("_StaticReflection"),Is.SameAs(Resources.Load<Texture2D>("ChildhoodIIBossArt/MirrorGallery/NeutralReflection")));
                            Assert.That(glass[0].GetFloat("_Reflectivity"),Is.EqualTo(.92f));
                            // Active URP pass is checked after rendering the real room camera in FloorPreviewTests.
                        }
                    }
                    Assert.That(room.GetComponentsInChildren<Camera>(true),Is.Empty);
                    Assert.That(room.GetComponentsInChildren<ReflectionProbe>(true),Is.Empty);
                    foreach (Vector3 v in mesh.vertices)
                    {
                        Assert.That(Mathf.Abs(v.x), Is.InRange(1.48f, interior.x * .5f));
                        Assert.That(Mathf.Abs(v.z), Is.InRange(1.44f, interior.y * .5f));
                        Assert.That(v.y, Is.LessThan(1.85f));
                    }
                }
                finally
                {
                    Object.DestroyImmediate(room);
                }
            }
        }

        [Test]
        public void RewardPocketStaysEmptyAndOldArenaIdsGetNoDressing()
        {
            var room = new GameObject("Reward and legacy coverage");
            try
            {
                Vector2 dimensions = new(16f, 12f);
                Vector3 reward = new(4.72f, 0f, 5.08f); // Same corner as the normal set.
                Dress.Invoke(null, new object[] { room.transform, "big-mouth-arena", dimensions, reward });
                Assert.That(room.transform.childCount, Is.Zero);
                Dress.Invoke(null, new object[] { room.transform, Arenas[0], dimensions, reward });
                var all=room.GetComponentsInChildren<MeshFilter>();
                Assert.That(all.Length,Is.EqualTo(2),"Reward corner omits only the overlapping set; other corner stays detailed.");
                Mesh mesh=all[0].sharedMesh;
                foreach (Vector3 v in mesh.vertices)
                    Assert.That(Vector2.Distance(new Vector2(v.x, v.z), new Vector2(reward.x, reward.z)),
                        Is.GreaterThan(.86f));
                Assert.That(room.GetComponentsInChildren<Collider>(true), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(room);
            }
        }
    }
}
#endif
