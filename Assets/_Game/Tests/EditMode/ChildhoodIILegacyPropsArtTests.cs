#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIILegacyPropsArtTests
    {
        private const BindingFlags Members=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        private const string Visual="Childhood II approved small prop visual";
        private static readonly Type Art=Type.GetType("FamilyPortrait.Environment.ChildhoodIILegacyPropsArt, Assembly-CSharp",true);
        private static readonly MethodInfo BoundsMethod=Type.GetType("FamilyPortrait.Environment.ChildhoodIFurnitureArt, Assembly-CSharp",true)
            .GetMethod("TryBounds",Members);
        private static Bounds BoundsOf(Transform root)
        {
            object[] args={root,null};
            Assert.That(BoundsMethod.Invoke(null,args),Is.EqualTo(true),root.name);
            return (Bounds)args[1];
        }
        private static int Install(Transform env,string room)=>(int)Art.GetMethod("Install",Members).Invoke(null,new object[]{env,room});
        private static string ModelName(string name) => name switch
        {
            "Hooped hall table" or "Table like a high shelf" or "Desk with crooked legs" => "WritingDesk",
            "Truck whose wheels don't touch" or "Left behind at the rug" or "Toy on the high table" => "ToyDumpTruck",
            "Upright toy trunk" or "Closed swollen chest" => "ToyTrunk",
            "Dry radiator" => "WallRadiator",
            "Crushed storage boxes" => "KenneyClosedBox",
            "One toy left on the landing" or "Rag rabbit fallen over" or "Face to the wall" or "Birthday toy under the frame" => "SockRabbit",
            _=>null
        };

        private static List<Vector3> ActualVertices(Transform holder)
        {
            var result=new List<Vector3>();
            foreach(MeshFilter filter in holder.GetComponentsInChildren<MeshFilter>(true))
            {
                using var data=MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var vertices=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp);
                data[0].GetVertices(vertices);
                foreach(Vector3 vertex in vertices)result.Add(filter.transform.TransformPoint(vertex));
            }
            Assert.That(result.Count,Is.Positive,holder.name);
            return result;
        }

        [TestCase("ch2-landing",2)]
        [TestCase("ch2-crooked-gallery",1)]
        [TestCase("ch2-nursery-after",5)]
        [TestCase("ch2-linen-canyon",1)]
        [TestCase("ch2-sideways-kitchen",2)]
        [TestCase("ch2-unclaimed-gifts",3)]
        public void ExactPropsKeepOriginalTransformsAndPhysicsAndReuseApprovedMeshes(string id,int expected)
        {
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(config,Is.Not.Null);
            var variants=config.Templates.Where(t=>t.Identifier==id).Select(t=>t.Environment).Distinct().ToArray();
            Assert.That(variants.Length,Is.Positive);
            foreach(var asset in variants)
            {
                var room=Object.Instantiate(asset);
                try
                {
                    var group=room.transform.Find("Authoring · Distorted furnishings");
                    Assert.That(group,Is.Not.Null);
                    if(id=="ch2-nursery-after")
                    {
                        Type first=Type.GetType("FamilyPortrait.Environment.ChildhoodIILegacyFurnitureArt, Assembly-CSharp",true);
                        Assert.That(first.GetMethod("Install",Members).Invoke(null,new object[]{room.transform,id}),Is.EqualTo(1));
                    }
                    var originals=Enumerable.Range(0,group.childCount).Select(group.GetChild)
                        .Where(t=>ModelName(t.name)!=null).ToArray();
                    Assert.That(originals.Length,Is.EqualTo(expected),id);
                    var oldBounds=originals.ToDictionary(t=>t,BoundsOf);
                    var oldRenderers=originals.ToDictionary(t=>t,t=>t.GetComponentsInChildren<MeshRenderer>(true));
                    var transforms=room.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>
                        (position:t.localPosition,rotation:t.localRotation,scale:t.localScale,active:t.gameObject.activeSelf,name:t.name,layer:t.gameObject.layer));
                    var colliders=room.GetComponentsInChildren<Collider>(true);
                    var colliderState=colliders.ToDictionary(c=>c,c=>(enabled:c.enabled,trigger:c.isTrigger,layer:c.gameObject.layer));
                    var boxes=colliders.OfType<BoxCollider>().ToDictionary(c=>c,c=>(center:c.center,size:c.size));
                    var lights=room.GetComponentsInChildren<Light>(true);
                    var behaviours=room.GetComponentsInChildren<MonoBehaviour>(true);

                    Assert.That(Install(room.transform,"ch2-other-me"),Is.Zero,"No global renderer replacement.");
                    Assert.That(Install(room.transform,id),Is.EqualTo(expected),id);
                    Assert.That(Install(room.transform,id),Is.EqualTo(expected),"Repeat install reuses same holder.");
                    Assert.That(room.GetComponentsInChildren<Transform>(true).Count(t=>t.name==Visual),Is.EqualTo(expected));
                    foreach(var p in transforms)
                    {
                        Assert.That(p.Key.localPosition,Is.EqualTo(p.Value.position),p.Value.name);
                        Assert.That(p.Key.localRotation,Is.EqualTo(p.Value.rotation),p.Value.name);
                        Assert.That(p.Key.localScale,Is.EqualTo(p.Value.scale),p.Value.name);
                        Assert.That(p.Key.gameObject.activeSelf,Is.EqualTo(p.Value.active),p.Value.name);
                        Assert.That(p.Key.name,Is.EqualTo(p.Value.name));
                        Assert.That(p.Key.gameObject.layer,Is.EqualTo(p.Value.layer));
                    }
                    CollectionAssert.AreEquivalent(colliders,room.GetComponentsInChildren<Collider>(true));
                    CollectionAssert.AreEquivalent(lights,room.GetComponentsInChildren<Light>(true));
                    CollectionAssert.AreEquivalent(behaviours,room.GetComponentsInChildren<MonoBehaviour>(true));
                    foreach(var p in colliderState)
                    {
                        Assert.That(p.Key.enabled,Is.EqualTo(p.Value.enabled));
                        Assert.That(p.Key.isTrigger,Is.EqualTo(p.Value.trigger));
                        Assert.That(p.Key.gameObject.layer,Is.EqualTo(p.Value.layer));
                    }
                    foreach(var p in boxes)
                    {
                        Assert.That(p.Key.center,Is.EqualTo(p.Value.center));
                        Assert.That(p.Key.size,Is.EqualTo(p.Value.size));
                    }
                    foreach(var prop in originals)
                    {
                        string model=ModelName(prop.name);
                        var holder=prop.Find(Visual);
                        Assert.That(holder,Is.Not.Null,id+"/"+prop.name);
                        Assert.That(oldRenderers[prop].All(r=>!r.enabled),Is.True);
                        Assert.That(holder.GetComponentsInChildren<Collider>(true),Is.Empty);
                        Assert.That(holder.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
                        Assert.That(holder.GetComponentsInChildren<Light>(true),Is.Empty);
                        var approved=Resources.Load<GameObject>("ChildhoodIFurniture/"+model+"/Model");
                        Assert.That(approved,Is.Not.Null);
                        var expectedMeshes=approved.GetComponentsInChildren<MeshFilter>(true).Select(x=>x.sharedMesh).ToArray();
                        var actualMeshes=holder.GetComponentsInChildren<MeshFilter>(true).Select(x=>x.sharedMesh).ToArray();
                        CollectionAssert.AreEquivalent(model=="KenneyClosedBox"?expectedMeshes.Concat(expectedMeshes):expectedMeshes,actualMeshes);
                        Bounds before=oldBounds[prop],after=BoundsOf(prop);
                        Assert.That(Vector3.Distance(before.size,after.size),Is.LessThan(.005f),prop.name);
                        bool hover=prop.name=="Truck whose wheels don't touch";
                        bool grounded=prop.name is "Rag rabbit fallen over" or "Face to the wall";
                        if(hover||grounded)
                        {
                            var delta=prop.TransformPoint(after.center)-prop.TransformPoint(before.center);
                            Assert.That(Vector3.ProjectOnPlane(delta,Vector3.up).magnitude,Is.LessThan(.004f),prop.name+" no lateral slide");
                            Assert.That(delta.y,Is.GreaterThan(.010f),prop.name+" physically lifted");
                        }
                        else
                        {
                            Assert.That(after.center.x,Is.EqualTo(before.center.x).Within(.005f));
                            Assert.That(after.center.z,Is.EqualTo(before.center.z).Within(.005f));
                        }
                        string supportName=prop.name switch
                        {
                            "Toy on the high table"=>"Table like a high shelf",
                            "Birthday toy under the frame"=>"Desk with crooked legs",
                            _=>null
                        };
                        if(hover)
                        {
                            var bed=group.Find("Narrow and too long");
                            var fitted=bed.Find("Childhood II approved furniture visual");
                            Assert.That(fitted,Is.Not.Null);
                            var truckVertices=ActualVertices(holder);
                            var projected=truckVertices.Select(v=>bed.InverseTransformPoint(v)).ToArray();
                            float minX=projected.Min(x=>x.x)-.02f,maxX=projected.Max(x=>x.x)+.02f;
                            float minZ=projected.Min(x=>x.z)-.02f,maxZ=projected.Max(x=>x.z)+.02f;
                            var surface=ActualVertices(fitted).Where(v=>
                            {
                                Vector3 local=bed.InverseTransformPoint(v);
                                return local.x>=minX&&local.x<=maxX&&local.z>=minZ&&local.z<=maxZ;
                            }).ToArray();
                            Assert.That(surface.Length,Is.Positive,"Actual fitted quilt beneath the truck");
                            float gap=truckVertices.Min(v=>v.y)-surface.Max(v=>v.y);
                            Assert.That(gap,Is.InRange(.025f,.085f),"The tilted memory toy has a small real hover over the quilt, not a headboard or floor AABB.");
                            Debug.Log($"FP_CH2_TRUCK_QUILT_GAP {gap:F4}");
                        }
                        else if(grounded)
                        {
                            float gap=ActualVertices(holder).Min(v=>v.y)-room.transform.position.y;
                            Assert.That(gap,Is.InRange(-.003f,.025f),prop.name+" actual rag doll stands/rests on floor");
                            Debug.Log($"FP_CH2_RABBIT_FLOOR_GAP {prop.name} {gap:F4}");
                        }
                        else if(supportName==null)
                        {
                            Assert.That(after.center.y,Is.EqualTo(before.center.y).Within(.005f),prop.name);
                            Assert.That(holder.localPosition,Is.EqualTo(Vector3.zero),"Unchanged authored visual pose.");
                            if(prop.name=="One toy left on the landing")
                                Assert.That(ActualVertices(holder).Min(v=>v.y)-room.transform.position.y,Is.InRange(-.006f,.035f));
                        }
                        else
                        {
                            var desk=group.Find(supportName);
                            Bounds deskBounds=BoundsOf(desk);
                            // The actual approved mesh vertices, not only AABBs or fake wheel marker points,
                            // must lie on/above the tabletop. Editor mesh access also works for unreadable builds.
                            float minGap=float.PositiveInfinity;
                            foreach(MeshFilter filter in holder.GetComponentsInChildren<MeshFilter>(true))
                            {
                                using var data=MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                                using var vertices=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp);
                                data[0].GetVertices(vertices);
                                foreach(Vector3 vertex in vertices)
                                {
                                    Vector3 local=desk.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                                    minGap=Mathf.Min(minGap,local.y-deskBounds.max.y);
                                }
                            }
                            Assert.That(minGap,Is.GreaterThanOrEqualTo(-.003f),prop.name+" penetrates desk");
                            Assert.That(minGap,Is.LessThan(.012f),prop.name+" floats above desk");
                            Assert.That(after.center.y,Is.GreaterThan(before.center.y+.05f),prop.name+" old intersection corrected");
                        }
                        if(model=="KenneyClosedBox")
                        {
                            var large=holder.Find("Large taped carton");
                            var small=holder.Find("Small taped carton");
                            Assert.That(large,Is.Not.Null);Assert.That(small,Is.Not.Null);
                            Bounds a=BoundsOf(large),b=BoundsOf(small);
                            // BoundsOf returns each fitted child's own coordinates; use world
                            // positions of their rendered mesh bounds projected back into the prop.
                            float MaxX(Transform t,Bounds bounds,bool upper)
                            {
                                float value=upper?float.NegativeInfinity:float.PositiveInfinity;
                                for(int i=0;i<8;i++)
                                {
                                    var v=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,
                                        (i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z);
                                    float x=prop.InverseTransformPoint(t.TransformPoint(v)).x;
                                    value=upper?Mathf.Max(value,x):Mathf.Min(value,x);
                                }
                                return value;
                            }
                            Assert.That(MaxX(small,b,false)-MaxX(large,a,true),Is.GreaterThan(.025f),"Two taped cartons do not intersect.");
                        }
                        // A cab-over truck's front was originally at -X. Approved model
                        // uses +Y Blender / -Z Unity; rotation in its holder must be +90.
                        if(model=="ToyDumpTruck")
                        {
                            var imported=holder.Find("Fitted prop geometry/Imported approved geometry");
                            Assert.That(Quaternion.Angle(imported.localRotation,
                                Quaternion.Euler(0,90,0)*approved.transform.localRotation),Is.LessThan(.01f));
                        }
                        Debug.Log($"FP_CH2_LEGACY_PROP {id}/{prop.name} model={model} old={before.size} new={after.size}");
                    }
                    if(id=="ch2-crooked-gallery")
                    {
                        var clock=group.Find("Stopped wall clock");
                        Assert.That(clock,Is.Not.Null);
                        Assert.That(clock.Find(Visual),Is.Null,"No pendulum replacement for a round wall clock.");
                    }
                }
                finally{Object.DestroyImmediate(room);}
            }
        }
    }
}
#endif
