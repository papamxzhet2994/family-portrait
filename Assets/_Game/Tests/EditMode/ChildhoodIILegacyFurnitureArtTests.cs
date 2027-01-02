#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIILegacyFurnitureArtTests
    {
        private const BindingFlags Members=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        private const string Visual="Childhood II approved furniture visual";
        private static readonly Type Art=Type.GetType("FamilyPortrait.Environment.ChildhoodIILegacyFurnitureArt, Assembly-CSharp",true);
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
            "Chair turned away" or "Over-tall side chair" or "Chair with the wrong proportions" or
            "Chair at the far end of the ceiling" or "Waiting chair" or "Child chair alone" => "KitchenSpindleChair",
            "Swollen wardrobe"=>"TallWardrobe",
            "Narrow and too long"=>"IronChildBed",
            "Shelf under a swollen television" or "Split level shelf"=>"TelevisionStand",
            "Tall CRT" or "Smaller set facing the wall"=>"FamilyCRT",
            _=>null
        };

        [TestCase("ch2-disconnected-room", "IronChildBed", .925f)]
        [TestCase("ch2-supply-counter", "KitchenRoundTable", .79f)]
        [TestCase("ch2-folded-luggage", "HardshellSuitcase", .552f)]
        [TestCase("ch2-negative-darkroom", "HardshellSuitcase", .552f)]
        public void QuietFurnitureRestsOnItsBaseAndRetainsInteraction(string id, string name, float height)
        {
            var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var room = Object.Instantiate(config.Templates.Single(t => t.Identifier == id).Environment);
            try
            {
                var anchor = room.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
                var box = anchor.GetComponent<BoxCollider>();
                var before = (anchor.position, anchor.rotation, box.center, box.size);
                Assert.That(Vector3.Dot(anchor.forward, Vector3.up), Is.GreaterThan(.999f));
                Assert.That(Install(room.transform, id), Is.EqualTo(1));
                Assert.That(Install(room.transform, id), Is.EqualTo(1));
                Assert.That((anchor.position, anchor.rotation, box.center, box.size), Is.EqualTo(before));
                Assert.That(anchor.GetComponentsInChildren<Collider>(true), Is.EquivalentTo(new[] { box }));
                Assert.That(anchor.GetComponent<MeshRenderer>().enabled, Is.False);
                var bounds = BoundsOf(anchor);
                Assert.That(anchor.TransformPoint(bounds.min).y, Is.EqualTo(0f).Within(.002f));
                Assert.That(bounds.size.z, Is.EqualTo(height).Within(.002f));
                Assert.That(Vector3.Distance(bounds.size, box.size), Is.LessThan(.002f));
                Assert.That(Vector3.Distance(bounds.center, box.center), Is.LessThan(.002f));
            }
            finally { Object.DestroyImmediate(room); }
        }

        [TestCase("ch2-landing",1)]
        [TestCase("ch2-crooked-gallery",1)]
        [TestCase("ch2-nursery-after",1)]
        [TestCase("ch2-linen-canyon",4)]
        [TestCase("ch2-sideways-kitchen",2)]
        [TestCase("ch2-television-tide",5)]
        [TestCase("ch2-unclaimed-gifts",1)]
        public void ExactLegacyRoomPropsRetainTransformsAndPhysicalParts(string id,int expected)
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
                    var originals=Enumerable.Range(0,group.childCount).Select(group.GetChild)
                        .Where(t=>ModelName(t.name)!=null).ToArray();
                    Assert.That(originals.Length,Is.EqualTo(expected),id);
                    var oldBounds=originals.ToDictionary(t=>t,BoundsOf);
                    var originalRenderers=originals.ToDictionary(t=>t,t=>t.GetComponentsInChildren<MeshRenderer>(true));
                    var transforms=room.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>
                        (position:t.localPosition,rotation:t.localRotation,scale:t.localScale,active:t.gameObject.activeSelf,name:t.name,layer:t.gameObject.layer));
                    var colliders=room.GetComponentsInChildren<Collider>(true);
                    var colliderState=colliders.ToDictionary(c=>c,c=>(enabled:c.enabled,trigger:c.isTrigger,layer:c.gameObject.layer));
                    var boxes=colliders.OfType<BoxCollider>().ToDictionary(c=>c,c=>(center:c.center,size:c.size));
                    var lights=room.GetComponentsInChildren<Light>(true);
                    var behaviours=room.GetComponentsInChildren<MonoBehaviour>(true);

                    Assert.That(Install(room.transform,"ch2-other-me"),Is.Zero,"No global renderer replacement.");
                    Assert.That(Install(room.transform,id),Is.EqualTo(expected),id);
                    Assert.That(Install(room.transform,id),Is.EqualTo(expected),"Repeat install reuses the same holder.");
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
                        var holder=prop.Find(Visual);
                        Assert.That(holder,Is.Not.Null,id+"/"+prop.name);
                        Assert.That(originalRenderers[prop].All(r=>!r.enabled),Is.True);
                        Assert.That(holder.GetComponentsInChildren<Collider>(true),Is.Empty);
                        Assert.That(holder.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
                        Assert.That(holder.GetComponentsInChildren<Light>(true),Is.Empty);
                        string model=ModelName(prop.name);
                        var approved=Resources.Load<GameObject>("ChildhoodIFurniture/"+model+"/Model");
                        Assert.That(approved,Is.Not.Null);
                        var expectedMeshes=approved.GetComponentsInChildren<MeshFilter>(true).Select(x=>x.sharedMesh).ToArray();
                        var actualMeshes=holder.GetComponentsInChildren<MeshFilter>(true).Select(x=>x.sharedMesh).ToArray();
                        CollectionAssert.AreEquivalent(expectedMeshes,actualMeshes);
                        Bounds before=oldBounds[prop],after=BoundsOf(prop);
                        if(model!="FamilyCRT")
                        {
                            Assert.That(Vector3.Distance(before.center,after.center),Is.LessThan(.005f),prop.name);
                            Assert.That(Vector3.Distance(before.size,after.size),Is.LessThan(.005f),prop.name);
                        }
                        else
                        {
                            var stand=group.Find(prop.name=="Tall CRT"?"Shelf under a swollen television":"Split level shelf");
                            float top=stand.TransformPoint(new Vector3(0,BoundsOf(stand).max.y,0)).y;
                            float bottom=prop.TransformPoint(new Vector3(0,after.min.y,0)).y;
                            Assert.That(bottom,Is.EqualTo(top).Within(.003f),"The TV feet contact the real upper plank.");
                            Assert.That(after.max.y,Is.LessThanOrEqualTo(before.max.y+.005f));
                            Assert.That(after.max.x,Is.LessThanOrEqualTo(before.max.x+.005f));
                            Assert.That(after.min.x,Is.GreaterThanOrEqualTo(before.min.x-.005f));
                            Assert.That(after.max.z,Is.LessThanOrEqualTo(before.max.z+.005f));
                            Assert.That(after.min.z,Is.GreaterThanOrEqualTo(before.min.z-.005f));
                            var parts=holder.GetComponentsInChildren<MeshFilter>(true);
                            var screen=parts.Single(x=>x.name=="ScreenGlass");var body=parts.Single(x=>x.name=="Cabinet");
                            Assert.That(prop.InverseTransformPoint(screen.transform.TransformPoint(screen.sharedMesh.bounds.center)).z,
                                Is.LessThan(prop.InverseTransformPoint(body.transform.TransformPoint(body.sharedMesh.bounds.center)).z));
                        }
                        Debug.Log($"FP_CH2_LEGACY_FURNITURE {id}/{prop.name} model={model} old={before.size} new={after.size}");
                    }
                }
                finally{Object.DestroyImmediate(room);}
            }
        }
    }
}
#endif
