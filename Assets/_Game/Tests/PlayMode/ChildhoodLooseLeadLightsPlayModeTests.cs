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
    public sealed class ChildhoodLooseLeadLightsPlayModeTests
    {
        private static T Prop<T>(Component target,string name)=>(T)target.GetType().GetProperty(name).GetValue(target);

        [UnityTearDown]
        public IEnumerator LeavePreview()
        {
            SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            SessionState.EraseInt("FamilyPortrait.FloorPreview.CampaignFloor");
            SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest] public IEnumerator WardrobesLightsActualHangingBulbs() => CaptureRoom("wardrobes");
        [UnityTest] public IEnumerator TelevisionRoomLightsActualHangingBulbs() => CaptureRoom("televisions-single");

        private IEnumerator CaptureRoom(string id)
        {
            string target=System.Environment.GetEnvironmentVariable("FP_LOOSE_LEAD_LIGHT_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed=Enumerable.Range(1,400).First(value=>new[]{false,true}.All(routes=>
                FloorGenerator.Generate(config,value,t=>ChildhoodBossUnlocks.None.Allows(t),FloorModifier.None,routes)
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
            var line=current.GetComponentsInChildren<Transform>().SingleOrDefault(t=>t.name.StartsWith("Loose leads",StringComparison.Ordinal));
            Assert.That(line,Is.Not.Null,id);
            Assert.That(line.GetComponent<MeshRenderer>().enabled,Is.True);
            var glass=line.Find("Loose lead bulbs");
            Assert.That(glass,Is.Not.Null);
            var renderer=glass.GetComponent<MeshRenderer>();
            var halo=line.Find("Loose lead soft halos").GetComponent<MeshRenderer>();
            Assert.That(renderer.enabled,Is.True);
            Assert.That(glass.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.EqualTo(200));
            Assert.That(halo.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.EqualTo(8));
            var points=line.GetComponentsInChildren<Light>(true).OrderBy(l=>l.transform.localPosition.x).ToArray();
            Assert.That(points.Length,Is.EqualTo(2));
            Assert.That(points.All(l=>l.enabled&&l.intensity>0f&&l.intensity<=.65f&&l.range<=2.2f),Is.True);
            Assert.That(line.GetComponentsInChildren<Collider>(true),Is.Empty);
            var block=new MaterialPropertyBlock();
            void Verify(int i,bool on)
            {
                renderer.GetPropertyBlock(block,i);
                if(on)Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.GreaterThan(2f));
                else Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.EqualTo(0f));
                halo.GetPropertyBlock(block,i);
                if(on)Assert.That(block.GetColor("_Warmth").a,Is.GreaterThan(0f));
                else Assert.That(block.GetColor("_Warmth").a,Is.EqualTo(0f));
            }
            Verify(0,true);
            Verify(1,true);
            var camera=Camera.main;
            var original=camera.transform.position;
            try
            {
                if(!string.IsNullOrEmpty(target))
                {
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-both-on.png"));
                    var center=line.TransformPoint(new Vector3(-3.48f,2.16f,-.835f));
                    var focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                    camera.transform.position=original+center-focus;
                    camera.transform.position=center+(camera.transform.position-center)*.58f;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-left-on.png"));
                    camera.transform.position=original;
                }
                // True baseline from precisely the same game camera: retain the
                // original painted lead mesh, retire only our new glass/halo and lights.
                if(!string.IsNullOrEmpty(target))
                {
                    points[0].enabled=false;
                    points[1].enabled=false;
                    glass.gameObject.SetActive(false);
                    halo.gameObject.SetActive(false);
                    yield return new WaitForSecondsRealtime(.28f);
                    camera.transform.position=original;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-legacy.png"));
                    glass.gameObject.SetActive(true);
                    halo.gameObject.SetActive(true);
                    points[0].enabled=true;
                    points[1].enabled=true;
                    yield return new WaitForSecondsRealtime(.28f);
                    Verify(0,true);
                    Verify(1,true);
                }
                points[0].enabled=false;
                yield return new WaitForSecondsRealtime(.28f);
                Verify(0,false);
                Verify(1,true);
                Assert.That(points[0].enabled,Is.False);
                Assert.That(points[0].intensity,Is.EqualTo(0f));
                if(!string.IsNullOrEmpty(target))
                {
                    camera.transform.position=original;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-left-off.png"));
                }
                points[0].enabled=true;
                yield return new WaitForSecondsRealtime(.28f);
                Verify(0,true);
                Verify(1,true);
            }
            finally
            {
                points[0].enabled=true;
                points[1].enabled=true;
                glass.gameObject.SetActive(true);
                halo.gameObject.SetActive(true);
                camera.transform.position=original;
            }
        }

        [UnityTest]
        public IEnumerator SecondFloorDoesNotAcquireFirstFloorLeadLights()
        {
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            SessionState.SetInt("FamilyPortrait.FloorPreview.Seed",41);
            SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed",true);
            SessionState.SetBool(RoomFormatPlan.PreviewLegacyKey,false);
            SessionState.SetInt(FloorModifierRules.PreviewOverrideKey,0);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var run=(Component)UnityEngine.Object.FindFirstObjectByType(Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp",true));
            var session=Prop<Component>(run,"Floor");
            var room=Prop<FloorLayout>(session,"Layout").Rooms.First(r=>r.Kind==RoomKind.Combat&&r.Exits!=RoomExits.None);
            var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
            session.GetType().GetMethod("Enter",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(session,new object[]{room,FloorGrid.Opposite(side)});
            yield return new WaitForSecondsRealtime(1.3f);
            var current=Prop<Component>(run,"CurrentRoom");
            Assert.That(current.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Loose lead bulbs"),Is.False);
        }
    }
}
#endif
