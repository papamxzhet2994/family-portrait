#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIDoorArtTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private static Type Runtime(string name) =>
            Type.GetType("FamilyPortrait.Environment." + name + ", Assembly-CSharp", true);
        private static string Style(RoomKind a, RoomKind b) =>
            Runtime("ChildhoodIDoorArt").GetMethod("ForConnection",Members).Invoke(null,new object[]{a,b}).ToString();
        private static object Call(Component door,string name,params object[] args) =>
            door.GetType().GetMethod(name,Members).Invoke(door,args);

        private static IEnumerable<TestCaseData> DoorCases()
        {
            foreach(string name in new[]{"Ordinary","Boss","Shop","Treasure","Challenge"})
            foreach(bool cut in new[]{false,true})
            foreach(int yaw in new[]{0,90,180,270})
                yield return new TestCaseData(name,cut,yaw).SetName($"Door_{name}_{(cut?"Cut":"Full")}_{yaw}");
        }

        [TestCaseSource(nameof(DoorCases))]
        public void FittedDoorPreservesEveryPhysicalPartAndItsActualSwing(string style,bool cut,int yaw)
        {
            string suffix=cut?"Cut":"";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/_Game/Prefabs/Environment/Modules/Door{suffix}.prefab");
            Assert.That(prefab,Is.Not.Null);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                instance.transform.rotation=Quaternion.Euler(0,yaw,0);
                var door=instance.GetComponent(Runtime("RoomDoor"));
                Assert.That(door,Is.Not.Null);
                var stateType=Runtime("DoorState");
                var closed=Enum.Parse(stateType,"Blocked");
                var open=Enum.Parse(stateType,"Open");
                var setState=door.GetType().GetMethod("SetState",Members,null,new[]{stateType,typeof(bool)},null);
                var leaf=(BoxCollider)door.GetType().GetProperty("Leaf",Members).GetValue(door);
                var lockIndicator=(GameObject)door.GetType().GetField("lockIndicator",Members).GetValue(door);
                var audio=(AudioSource)door.GetType().GetField("hingeSound",Members).GetValue(door);
                var colliders=instance.GetComponentsInChildren<Collider>(true);
                var hinge=leaf.transform;
                var position=hinge.localPosition;
                var scale=hinge.localScale;
                var center=leaf.center;
                var size=leaf.size;
                var renderers=instance.GetComponentsInChildren<MeshRenderer>(true);
                var originalVisuals=instance.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="Door"+suffix+" Mesh"||f.name=="DoorFrame"+suffix+" Mesh").ToDictionary(f=>f.name,f=>(center:Vector3.Scale(f.sharedMesh.bounds.center,f.transform.localScale),size:Vector3.Scale(f.sharedMesh.bounds.size,f.transform.localScale),position:f.transform.localPosition,rotation:f.transform.localRotation));
                var lockMeshes=lockIndicator.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToArray();

                setState.Invoke(door,new object[]{closed,false});
                Call(door,"SetPose",0f);
                Assert.That(lockIndicator.activeSelf,Is.True);
                var skin=Enum.Parse(Runtime("ChildhoodIDoorStyle"),style);
                Assert.That(Runtime("ChildhoodIDoorArt").GetMethod("TryInstall",Members).Invoke(null,
                    new object[]{door,skin}),Is.EqualTo(true),style+" "+suffix);
                Assert.That(hinge.localPosition,Is.EqualTo(position));
                Assert.That(hinge.localScale,Is.EqualTo(scale));
                Assert.That(hinge.localRotation,Is.EqualTo(Quaternion.identity));
                Assert.That(leaf.center,Is.EqualTo(center));
                Assert.That(leaf.size,Is.EqualTo(size));
                Assert.That(size,Is.EqualTo(new Vector3(1.578f,cut ? .452f : 2.506f,.089f)));
                Assert.That(leaf.enabled,Is.True);
                CollectionAssert.AreEqual(colliders,instance.GetComponentsInChildren<Collider>(true));
                CollectionAssert.AreEqual(renderers,instance.GetComponentsInChildren<MeshRenderer>(true));
                Assert.That(door.GetType().GetField("lockIndicator",Members).GetValue(door),Is.SameAs(lockIndicator));
                Assert.That(door.GetType().GetField("hingeSound",Members).GetValue(door),Is.SameAs(audio));
                CollectionAssert.AreEqual(lockMeshes,lockIndicator.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh));
                Assert.That(lockIndicator.activeSelf,Is.True,"Art cannot hide the combat lock.");

                foreach(string part in new[]{"Leaf","Frame"})
                {
                    var model=Resources.Load<GameObject>($"ChildhoodIDoors/{style}/{part}{suffix}");
                    Assert.That(model,Is.Not.Null);
                    var resource=model.GetComponentsInChildren<MeshFilter>(true).Single();
                    string targetName=(part=="Leaf"?"Door":"DoorFrame")+suffix+" Mesh";
                    var actual=instance.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name==targetName);
                    Assert.That(actual.sharedMesh,Is.SameAs(resource.sharedMesh),targetName);
                    var before=originalVisuals[targetName];
                    Assert.That(Vector3.Distance(before.center,Vector3.Scale(actual.sharedMesh.bounds.center,actual.transform.localScale)),Is.LessThan(.0001f));
                    Assert.That(Vector3.Distance(before.size,Vector3.Scale(actual.sharedMesh.bounds.size,actual.transform.localScale)),Is.LessThan(.0001f));
                    Assert.That(actual.transform.localPosition,Is.EqualTo(before.position));
                    Assert.That(actual.transform.localRotation,Is.EqualTo(before.rotation));
                    Assert.That(actual.transform.childCount,Is.Zero);
                    Assert.That(actual.GetComponent<Collider>(),Is.Null);
                    CollectionAssert.AreEqual(resource.GetComponent<MeshRenderer>().sharedMaterials,
                        actual.GetComponent<MeshRenderer>().sharedMaterials);
                    Assert.That(ShaderUtil.ShaderHasError(actual.GetComponent<MeshRenderer>().sharedMaterial.shader),Is.False);
                }

                Vector3 closedCenter=instance.transform.InverseTransformPoint(hinge.TransformPoint(leaf.center));
                setState.Invoke(door,new object[]{open,false});
                Call(door,"SetPose",102f);
                Assert.That((bool)door.GetType().GetProperty("Passable",Members).GetValue(door),Is.True);
                Assert.That(lockIndicator.activeSelf,Is.False);
                Vector3 openedCenter=instance.transform.InverseTransformPoint(hinge.TransformPoint(leaf.center));
                Assert.That(openedCenter.z,Is.LessThan(closedCenter.z-.5f),
                    "Every cardinal facing opens inward, never the opposite way.");
                Call(door,"SetAccessLocked",true);
                Call(door,"SetPose",0f);
                Assert.That((bool)door.GetType().GetProperty("Passable",Members).GetValue(door),Is.False);
                Assert.That(lockIndicator.activeSelf,Is.True);
                Assert.That(hinge.localRotation,Is.EqualTo(Quaternion.identity));
                CollectionAssert.AreEqual(colliders,instance.GetComponentsInChildren<Collider>(true));
            }
            finally { Object.DestroyImmediate(instance); }
        }

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [TestCase("ChildhoodII/ChildhoodIIFloor")]
        [TestCase("ChildhoodII/ChildhoodIIFloorBeforeArt")]
        [TestCase("ChildhoodII/ChildhoodIIFloorLegacy")]
        [TestCase("SchoolI/SchoolIFloor")]
        [TestCase("SchoolI/SchoolIFloorBeforeArt")]
        public void EveryLaterFloorEnvironmentVariantFitsTheSharedDoorModels(string catalog)
        {
            var config=Resources.Load<FloorConfiguration>(catalog);
            Assert.That(config,Is.Not.Null);
            var environments=config.Templates.SelectMany(t=>new[]{t.Environment,t.ShapeEnvironment,t.SchoolFormatEnvironment})
                .Where(e=>e).Distinct().ToArray();
            Assert.That(environments.Length,Is.Positive);
            string[] styles={"Ordinary","Boss","Shop","Treasure"};
            foreach(var environment in environments)
            {
                var openings=environment.GetComponentsInChildren(Runtime("RoomOpening"),true)
                    .OrderBy(o=>o.name,StringComparer.Ordinal).ToArray();
                Assert.That(openings.Length,Is.EqualTo(4),environment.name);
                for(int i=0;i<openings.Length;i++)
                {
                    var authored=(Component)openings[i].GetType().GetProperty("Door",Members).GetValue(openings[i]);
                    Assert.That(authored,Is.Not.Null,environment.name+"/"+openings[i].name);
                    // Clone only the threshold's existing module, not an entire heavy room.
                    var copy=Object.Instantiate(authored.gameObject);
                    try
                    {
                        string context=catalog+"/"+environment.name+"/"+openings[i].name;
                        var door=copy.GetComponent(Runtime("RoomDoor"));
                        var hinge=(BoxCollider)door.GetType().GetProperty("Leaf",Members).GetValue(door);
                        var before=copy.GetComponentsInChildren<BoxCollider>(true).ToDictionary(b=>b,b=>
                            (center:b.center,size:b.size,position:b.transform.localPosition,
                             rotation:b.transform.localRotation,scale:b.transform.localScale,
                             enabled:b.enabled,trigger:b.isTrigger));
                        var skin=Enum.Parse(Runtime("ChildhoodIDoorStyle"),styles[i]);
                        Assert.That(Runtime("ChildhoodIDoorArt").GetMethod("TryInstall",Members).Invoke(null,
                            new object[]{door,skin}),Is.EqualTo(true),context);
                        CollectionAssert.AreEquivalent(before.Keys,copy.GetComponentsInChildren<BoxCollider>(true));
                        foreach(var p in before)
                        {
                            Assert.That(p.Key.center,Is.EqualTo(p.Value.center),context);
                            Assert.That(p.Key.size,Is.EqualTo(p.Value.size),context);
                            Assert.That(p.Key.transform.localPosition,Is.EqualTo(p.Value.position),context);
                            Assert.That(p.Key.transform.localRotation,Is.EqualTo(p.Value.rotation),context);
                            Assert.That(p.Key.transform.localScale,Is.EqualTo(p.Value.scale),context);
                            Assert.That(p.Key.enabled,Is.EqualTo(p.Value.enabled),context);
                            Assert.That(p.Key.isTrigger,Is.EqualTo(p.Value.trigger),context);
                        }
                        Assert.That(hinge.transform.localPosition,Is.EqualTo(before[hinge].position),context);
                        var leaf=copy.GetComponentsInChildren<MeshFilter>(true).Single(x=>x.name is "Door Mesh" or "DoorCut Mesh");
                        string suffix=leaf.name=="DoorCut Mesh"?"Cut":"";
                        var resource=Resources.Load<GameObject>($"ChildhoodIDoors/{styles[i]}/Leaf{suffix}");
                        Assert.That(leaf.sharedMesh,Is.SameAs(resource.GetComponentInChildren<MeshFilter>(true).sharedMesh),context);
                        // The same Challenge skin fits every actual later-floor doorway,
                        // not only the first-floor template. No new module or collider.
                        var trial=Enum.Parse(Runtime("ChildhoodIDoorStyle"),"Challenge");
                        Assert.That(Runtime("ChildhoodIDoorArt").GetMethod("TryInstall",Members).Invoke(null,
                            new object[]{door,trial}),Is.EqualTo(true),context+" Challenge");
                        var challenge=Resources.Load<GameObject>($"ChildhoodIDoors/Challenge/Leaf{suffix}");
                        Assert.That(leaf.sharedMesh,Is.SameAs(challenge.GetComponentInChildren<MeshFilter>(true).sharedMesh),context);
                        CollectionAssert.AreEquivalent(before.Keys,copy.GetComponentsInChildren<BoxCollider>(true));
                        foreach(var p in before)
                        {
                            Assert.That((p.Key.center,p.Key.size,p.Key.transform.localPosition,p.Key.transform.localRotation,p.Key.transform.localScale,p.Key.enabled,p.Key.isTrigger),
                                Is.EqualTo(p.Value),context+" Challenge collider");
                        }
                    }
                    finally { Object.DestroyImmediate(copy); }
                }
            }
            Debug.Log($"FP_SHARED_DOOR_CATALOG {catalog}: {environments.Length} authored variants");
        }
#endif

        [Test]
        public void RealGeneratedGraphUsesTheSameDoorIdentityAtBothEndsAndAllDirections()
        {
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            const ChildhoodBossUnlocks unlocks=ChildhoodBossUnlocks.NoSignal|ChildhoodBossUnlocks.MrCuddles;
            var seen=new Dictionary<string,HashSet<RoomExits>>();
            foreach(string style in new[]{"Ordinary","Boss","Shop","Treasure","Challenge"})
                seen.Add(style,new HashSet<RoomExits>());
            int specialLinks=0;
            bool Special(RoomKind kind)=>kind is RoomKind.Boss or RoomKind.Shop or RoomKind.Treasure or RoomKind.Challenge;
            for(int seed=1;seed<=256;seed++)
            {
                var layout=FloorGenerator.Generate(config,seed,t=>unlocks.Allows(t),FloorModifier.None,true);
                foreach(var room in layout.Rooms)
                foreach(var side in Enumerable.Range(0,4).Select(FloorGrid.Direction))
                {
                    if(!layout.TryGetNeighbor(room,side,out var destination))continue;
                    string expected=room.Kind==RoomKind.Secret||destination.Kind==RoomKind.Secret?"Ordinary":
                        room.Kind==RoomKind.Boss||destination.Kind==RoomKind.Boss?"Boss":
                        room.Kind==RoomKind.Treasure||destination.Kind==RoomKind.Treasure?"Treasure":
                        room.Kind==RoomKind.Shop||destination.Kind==RoomKind.Shop?"Shop":
                        room.Kind==RoomKind.Challenge||destination.Kind==RoomKind.Challenge?"Challenge":"Ordinary";
                    Assert.That(Style(room.Kind,destination.Kind),Is.EqualTo(expected));
                    Assert.That(Style(destination.Kind,room.Kind),Is.EqualTo(expected),"Return must retain doorway identity.");
                    if(room.Kind==RoomKind.Combat)seen[expected].Add(side);
                    if(room.Id<destination.Id&&Special(room.Kind)&&Special(destination.Kind))specialLinks++;
                }
            }
            foreach(var pair in seen)
                if(pair.Key=="Challenge") Assert.That(pair.Value.Count,Is.Positive,"An actual generated challenge edge is covered; all four directions are checked by DoorCases.");
                else Assert.That(pair.Value.Count,Is.EqualTo(4),pair.Key+" approaches in all four cardinal directions");
            Debug.Log($"FP_CHILDHOOD_DOOR_GRAPH 256 seeds; special-special edges={specialLinks}");
        }
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [Test]
        public void GeneratedSecondFloorChallengeEdgesKeepSharedPriorityAndIdentity()
        {
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");Assert.That(config,Is.Not.Null);
            int trialEdges=0;
            for(int seed=1;seed<=256;seed++)
            {
                var layout=FloorGenerator.Generate(config,seed,null,FloorModifier.None,true);
                foreach(var room in layout.Rooms)
                foreach(var side in Enumerable.Range(0,4).Select(FloorGrid.Direction))
                {
                    if(!layout.TryGetNeighbor(room,side,out var destination))continue;
                    string expected=room.Kind==RoomKind.Secret||destination.Kind==RoomKind.Secret?"Ordinary":
                        room.Kind==RoomKind.Boss||destination.Kind==RoomKind.Boss?"Boss":
                        room.Kind==RoomKind.Treasure||destination.Kind==RoomKind.Treasure?"Treasure":
                        room.Kind==RoomKind.Shop||destination.Kind==RoomKind.Shop?"Shop":
                        room.Kind==RoomKind.Challenge||destination.Kind==RoomKind.Challenge?"Challenge":"Ordinary";
                    Assert.That(Style(room.Kind,destination.Kind),Is.EqualTo(expected));
                    Assert.That(Style(destination.Kind,room.Kind),Is.EqualTo(expected));
                    if(expected=="Challenge")trialEdges++;
                }
            }
            Assert.That(trialEdges,Is.Positive);
        }
#endif
    }
}
#endif
