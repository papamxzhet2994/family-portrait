using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIFloorBodyArtTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string VisualName = "Authored floor body visual";
        private static Type Art => Type.GetType("FamilyPortrait.Environment.ChildhoodIFurnitureArt, Assembly-CSharp",true);
        private static bool Target(string name) =>
            name is "KenneyFicus" or "KenneyWasteBasket" or "RockingHorse" or "EnamelBucket";

        // Every authored placement in both regular and shape prefabs.
        [TestCase("hall-shoes",1,1,0,0)]
        [TestCase("hall-shoes-shape",1,1,0,0)]
        [TestCase("hall-clock",2,1,0,0)]
        [TestCase("hall-clock-shape",2,1,0,0)]
        [TestCase("playroom-truck",0,0,1,0)]
        [TestCase("playroom-rabbit",0,0,1,0)]
        [TestCase("toys-corner",0,0,2,0)]
        [TestCase("storage-stacks",0,1,0,3)]
        [TestCase("storage-paper",0,0,0,2)]
        [TestCase("living-set",1,0,0,0)]
        [TestCase("living-after",0,1,0,0)]
        [TestCase("sonya-window",1,0,0,0)]
        [TestCase("photographs-wall",1,0,0,0)]
        [TestCase("televisions-single",1,1,0,0)]
        [TestCase("televisions-twins",1,1,0,0)]
        [TestCase("keepsake-room",1,0,0,0)]
        [TestCase("exchange",0,1,0,1)]
        public void ApprovedVisualsKeepEveryAuthoredPlacementAndProxy(string room,int ficus,int basket,int horse,int bucket)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Floors/ChildhoodI/Rooms/"+room+".prefab");
            Assert.That(prefab,Is.Not.Null,room);
            var holder=new GameObject("Inactive room fixture");
            holder.SetActive(false);
            try
            {
                var layout=Object.Instantiate(prefab,holder.transform);
                Type dressingType=Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing",true);
                var dressing=layout.GetComponentInChildren(dressingType,true);
                Assert.That(dressing,Is.Not.Null);
                var apply=dressingType.GetMethod("Apply");
                var install=dressingType.GetMethod("InstallChildhoodIFurniture",Internal);
                var collisions=dressingType.GetMethod("InstallChildhoodICollisions",Internal);
                var bounds=Art.GetMethod("TryBounds",BindingFlags.Static|BindingFlags.NonPublic);
                apply.Invoke(dressing,new object[]{42,null});
                var props=layout.GetComponentsInChildren<Transform>(true).Where(t=>Target(t.name)&&t.gameObject.activeSelf).ToArray();
                Assert.That(props.Count(t=>t.name=="KenneyFicus"),Is.EqualTo(ficus));
                Assert.That(props.Count(t=>t.name=="KenneyWasteBasket"),Is.EqualTo(basket));
                Assert.That(props.Count(t=>t.name=="RockingHorse"),Is.EqualTo(horse));
                Assert.That(props.Count(t=>t.name=="EnamelBucket"),Is.EqualTo(bucket));
                var original=props.ToDictionary(t=>t,t=>t.GetComponentsInChildren<MeshRenderer>(true));
                var poses=props.ToDictionary(t=>t,t=>(t.localPosition,t.localScale,t.localRotation));
                var legacyBounds=props.ToDictionary(t=>t,t=>GetBounds(bounds,t));

                // Measure the exact pre-existing collision algorithm on the original
                // mesh first, then compare the same slot's fitted authored geometry.
                var oldGroups=new List<GameObject>();
                collisions.Invoke(dressing,new object[]{oldGroups,false});
                var before=ProxyBounds(oldGroups);
                foreach(var group in oldGroups) Object.DestroyImmediate(group);
                int physicalBefore=layout.GetComponentsInChildren<Collider>(true).Length;

                install.Invoke(dressing,null);
                install.Invoke(dressing,null);
                foreach(var prop in props)
                {
                    Assert.That((prop.localPosition,prop.localScale,prop.localRotation),Is.EqualTo(poses[prop]));
                    var visual=prop.Find(VisualName);
                    Assert.That(visual,Is.Not.Null,room+"/"+prop.name);
                    Assert.That(prop.GetComponentsInChildren<Transform>(true).Count(t=>t.name==VisualName),Is.EqualTo(1));
                    Assert.That(original[prop].All(r=>!r.enabled),Is.True);
                    Assert.That(visual.GetComponentsInChildren<Collider>(true),Is.Empty);
                    var renderers=visual.GetComponentsInChildren<MeshRenderer>(true);
                    Assert.That(renderers,Is.Not.Empty);
                    Assert.That(renderers.All(r=>r.enabled&&r.sharedMaterials.All(m=>m&&m.shader&&
                        m.shader.name!="Hidden/InternalErrorShader"&&m.name.Contains(prop.name))),Is.True,prop.name);
                    var after=GetBounds(bounds,prop);
                    Assert.That(Vector3.Distance(after.center,legacyBounds[prop].center),Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(after.size,legacyBounds[prop].size),Is.LessThan(.001f));
                }
                Assert.That(layout.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(physicalBefore));
                var newGroups=new List<GameObject>();
                collisions.Invoke(dressing,new object[]{newGroups,false});
                var actual=ProxyBounds(newGroups);
                Assert.That(actual.Length,Is.EqualTo(before.Length),room);
                for(int i=0;i<actual.Length;i++)
                {
                    Assert.That(actual[i].name,Is.EqualTo(before[i].name));
                    Assert.That(Vector3.Distance(actual[i].center,before[i].center),Is.LessThan(.002f));
                    Assert.That(Vector3.Distance(actual[i].size,before[i].size),Is.LessThan(.002f));
                }
                foreach(var prop in props)
                {
                    // The proxy remains on the existing slot (never the model's
                    // leaf canopy or wire handle). Its shape is unchanged.
                    var proxy=prop.parent.GetComponentsInChildren<BoxCollider>(true).SingleOrDefault(c=>
                        c.name.StartsWith("Physical footprint",StringComparison.Ordinal)&&c.name.EndsWith(prop.name,StringComparison.Ordinal));
                    Assert.That(proxy,Is.Not.Null,room+"/"+prop.name);
                    Assert.That(proxy.isTrigger,Is.False);
                    Assert.That(proxy.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                    var legacy=legacyBounds[prop];
                    if(prop.name=="KenneyFicus")Assert.That(proxy.size.y,Is.EqualTo(Mathf.Min(.36f,legacy.size.z*.32f)).Within(.002f));
                    if(prop.name=="EnamelBucket")Assert.That(proxy.size.y,Is.EqualTo(legacy.size.z*.65f).Within(.002f));
                    if(prop.name=="KenneyWasteBasket")Assert.That(proxy.size.y,Is.EqualTo(legacy.size.z*.78f).Within(.002f));
                }
            }
            finally {Object.DestroyImmediate(holder);}
        }

        private static Bounds GetBounds(MethodInfo method,Transform root)
        {
            object[] args={root,default(Bounds)};
            Assert.That(method.Invoke(null,args),Is.EqualTo(true),root.name);
            return (Bounds)args[1];
        }

        private static (string name,Vector3 center,Vector3 size)[] ProxyBounds(IEnumerable<GameObject> groups) =>
            groups.Where(g=>Target(g.name.Substring(g.name.LastIndexOf(' ')+1)))
                .SelectMany(g=>g.GetComponents<BoxCollider>()).Select(c=>(c.name,c.center,c.size)).ToArray();
    }
}
