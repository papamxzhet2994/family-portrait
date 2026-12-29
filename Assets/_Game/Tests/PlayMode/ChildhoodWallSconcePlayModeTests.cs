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
    public sealed class ChildhoodWallSconcePlayModeTests
    {
        private static T Prop<T>(Component target, string name) =>
            (T)target.GetType().GetProperty(name).GetValue(target);

        [UnityTearDown]
        public IEnumerator LeavePreview()
        {
            SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            SessionState.EraseInt("FamilyPortrait.FloorPreview.CampaignFloor");
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest] public IEnumerator WardrobesSconceIsAnActivePractical() => CaptureRoom("wardrobes","BentSconce");
        [UnityTest] public IEnumerator HallSconceIsAnActivePractical() => CaptureRoom("hall-shoes","HallSconce");

        private IEnumerator CaptureRoom(string id, string propName)
        {
            string target = System.Environment.GetEnvironmentVariable("FP_VISIBLE_SCONCE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            Component run = null, session = null;
            FloorRoom room = null;
            foreach (int seed in new[] { 41,63,23,81,97,125,176,12,118,5,6,14,17,1,2,3 })
            {
                SessionState.SetInt("FamilyPortrait.FloorPreview.EncounterVersion",-1);
                SessionState.SetInt("FamilyPortrait.FloorPreview.Seed",seed);
                SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed",true);
                SessionState.SetBool(RoomFormatPlan.PreviewLegacyKey,false);
                SessionState.SetInt(FloorModifierRules.PreviewOverrideKey,0);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity",new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                run = (Component)UnityEngine.Object.FindFirstObjectByType(
                    Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp",true));
                session = Prop<Component>(run,"Floor");
                room = Prop<FloorLayout>(session,"Layout").Rooms.FirstOrDefault(r=>r.Template.Identifier==id&&r.Exits!=RoomExits.None);
                if(room!=null) break;
            }
            Assert.That(room,Is.Not.Null,id);
            var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
            session.GetType().GetMethod("Enter",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(session,new object[]{room,FloorGrid.Opposite(side)});
            yield return new WaitForSecondsRealtime(1.3f);
            var current=Prop<Component>(run,"CurrentRoom");
            var prop=current.GetComponentsInChildren<Transform>().Single(x=>x.name==propName);
            var fixture=prop.Find("Childhood wall sconce practical");
            Assert.That(fixture,Is.Not.Null,id);
            var source=current.GetComponentsInChildren<Light>().Single(l=>l.name.StartsWith(propName+" ",StringComparison.Ordinal));
            var halo=fixture.Find("Soft sconce halo").GetComponent<MeshRenderer>();
            var shade=fixture.Find("Opal glass illuminated shade").GetComponent<MeshRenderer>();
            Assert.That(source.enabled,Is.True);
            Assert.That(halo.enabled,Is.True);
            var block = new MaterialPropertyBlock();
            shade.GetPropertyBlock(block);
            Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.GreaterThan(.5f));
            var camera=Camera.main;
            Vector3 position=camera.transform.position;
            try
            {
                if(!string.IsNullOrEmpty(target))
                {
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-room.png"));
                    Vector3 center=shade.bounds.center;
                    Vector3 focus=position+camera.transform.forward*((center.y-position.y)/camera.transform.forward.y);
                    camera.transform.position=position+center-focus;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-fixture.png"));
                    camera.transform.position=center+(camera.transform.position-center)*.42f;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-close-on.png"));
                }
                Vector3 closePosition=camera.transform.position;
                source.enabled=false;
                yield return null;
                yield return null;
                Assert.That(halo.enabled,Is.False);
                shade.GetPropertyBlock(block);
                Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.EqualTo(0f));
                if(!string.IsNullOrEmpty(target))
                {
                    camera.transform.position=closePosition;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,id+"-close-off.png"));
                }
                source.enabled=true;
                yield return null;
                yield return null;
                Assert.That(halo.enabled,Is.True);
            }
            finally { source.enabled=true; camera.transform.position=position; }
        }
    }
}
#endif
