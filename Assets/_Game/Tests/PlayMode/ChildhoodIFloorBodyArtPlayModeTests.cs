#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIFloorBodyArtPlayModeTests
    {
        private const string VisualName="Authored floor body visual";
        private static T Prop<T>(Component target,string name)=>(T)target.GetType().GetProperty(name).GetValue(target);
        private static bool InsideAuthoredVisual(Transform node)
        {
            for(var parent=node.parent;parent!=null;parent=parent.parent)
                if(parent.name==VisualName)return true;
            return false;
        }

        [UnityTearDown]
        public IEnumerator LeavePreview()
        {
            SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            SessionState.EraseInt("FamilyPortrait.FloorPreview.CampaignFloor");
            SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest] public IEnumerator HallShowsFicusAndBasket() => CaptureRoom("hall-shoes",new[]{"KenneyFicus","KenneyWasteBasket"});
        [UnityTest] public IEnumerator StorageShowsEnamelBucket() => CaptureRoom("storage-stacks",new[]{"EnamelBucket"});
        [UnityTest] public IEnumerator PlayroomShowsRockingHorse() => CaptureRoom("playroom-truck",new[]{"RockingHorse"});

        private IEnumerator CaptureRoom(string id,string[] targetNames)
        {
            string target=System.Environment.GetEnvironmentVariable("FP_APPROVED_FLOOR_BODY_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var configuration=AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed=Enumerable.Range(1,400).First(value=>new[]{false,true}.All(routes=>
                FloorGenerator.Generate(configuration,value,t=>ChildhoodBossUnlocks.None.Allows(t),FloorModifier.None,routes)
                    .Rooms.Any(r=>r.Template.Identifier==id&&r.Exits!=RoomExits.None)));
            SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,(int)ChildhoodBossUnlocks.None);
            SessionState.SetInt("FamilyPortrait.FloorPreview.EncounterVersion",-1);
            SessionState.SetInt("FamilyPortrait.FloorPreview.Seed",seed);
            SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed",true);
            SessionState.SetBool(RoomFormatPlan.PreviewLegacyKey,false);
            SessionState.SetInt(FloorModifierRules.PreviewOverrideKey,0);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var run=(Component)UnityEngine.Object.FindFirstObjectByType(Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp",true));
            var session=Prop<Component>(run,"Floor");
            var room=Prop<FloorLayout>(session,"Layout").Rooms.FirstOrDefault(r=>r.Template.Identifier==id&&r.Exits!=RoomExits.None);
            Assert.That(room,Is.Not.Null,id);
            var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
            session.GetType().GetMethod("Enter",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(session,new object[]{room,FloorGrid.Opposite(side)});
            yield return new WaitForSecondsRealtime(1.3f);
            var current=Prop<Component>(run,"CurrentRoom");
            var camera=Camera.main;
            var position=camera.transform.position;
            try
            {
                foreach(string name in targetNames)
                {
                    var models=current.GetComponentsInChildren<Transform>().Where(t=>t.name==name&&!InsideAuthoredVisual(t)).ToArray();
                    Assert.That(models,Is.Not.Empty,name);
                    int physical=0;
                    bool captured=false;
                    foreach(var model in models)
                    {
                        var visual=model.Find(VisualName);
                        Assert.That(visual,Is.Not.Null,id+"/"+name+" parent="+model.parent.name);
                        var renderers=visual.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&!r.forceRenderingOff).ToArray();
                        Assert.That(renderers,Is.Not.Empty);
                        Assert.That(renderers.All(r=>r.sharedMaterials.All(m=>m&&m.shader&&m.name.Contains(name))),Is.True,name);
                        Assert.That(visual.GetComponentsInChildren<Collider>(),Is.Empty);
                        var bounds=renderers[0].bounds;
                        foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                        var collider=model.parent.GetComponentsInChildren<BoxCollider>().SingleOrDefault(c=>
                            c.name.StartsWith("Physical footprint",StringComparison.Ordinal)&&c.name.EndsWith(name,StringComparison.Ordinal));
                        // Route safety may intentionally retire an optional blocker.
                        if(collider!=null)
                        {
                            Assert.That(collider.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                            Assert.That(collider.isTrigger,Is.False);
                            Physics.SyncTransforms();
                            var center=collider.transform.TransformPoint(collider.center);
                            Assert.That(collider.Raycast(new Ray(center-collider.transform.forward*2,collider.transform.forward),out _,4),Is.True);
                            Assert.That(collider.bounds.min.y,Is.EqualTo(bounds.min.y).Within(.03f));
                            if(name!="RockingHorse")Assert.That(collider.bounds.max.y,Is.LessThan(bounds.max.y-.025f));
                            physical++;
                        }
                        if(!captured&&!string.IsNullOrEmpty(target))
                        {
                            Vector3 center=bounds.center;
                            Vector3 focus=position+camera.transform.forward*((center.y-position.y)/camera.transform.forward.y);
                            camera.transform.position=position+center-focus;
                            SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,name+"-game.png"));
                            camera.transform.position=center+(camera.transform.position-center)*.58f;
                            SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,name+"-close.png"));
                            camera.transform.position=position;
                            captured=true;
                        }
                    }
                    Assert.That(physical,Is.GreaterThan(0),id+"/"+name+" should retain a route-safe physical footprint");
                }
            }
            finally{camera.transform.position=position;}
        }
    }
}
#endif
