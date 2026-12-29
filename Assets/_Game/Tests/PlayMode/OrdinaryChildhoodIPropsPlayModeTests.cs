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
    public sealed class OrdinaryChildhoodIPropsPlayModeTests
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

        [UnityTest]
        public IEnumerator OrdinaryWardrobesRoomShowsBedAndSconce()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_ORDINARY_CHILDHOOD_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            Component run = null;
            Component session = null;
            FloorRoom room = null;
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                SessionState.SetInt("FamilyPortrait.FloorPreview.EncounterVersion", -1);
                SessionState.SetInt("FamilyPortrait.FloorPreview.Seed", seed);
                SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed", true);
                SessionState.SetBool(RoomFormatPlan.PreviewLegacyKey, false);
                SessionState.SetInt(FloorModifierRules.PreviewOverrideKey, 0);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                run = (Component)UnityEngine.Object.FindFirstObjectByType(
                    Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true));
                session = Prop<Component>(run, "Floor");
                var layout = Prop<FloorLayout>(session, "Layout");
                room = layout.Rooms.FirstOrDefault(r => r.Template.Identifier == "wardrobes" && r.Exits != RoomExits.None);
                if (room != null) break;
            }
            Assert.That(room, Is.Not.Null, "Expected wardrobes room in the validated seed set.");
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction).First(x => (room.Exits & x) != 0);
            session.GetType().GetMethod("Enter", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(session, new object[] { room, FloorGrid.Opposite(side) });
            yield return new WaitForSecondsRealtime(1.3f);
            var current = Prop<Component>(run, "CurrentRoom");
            var bed = current.GetComponentsInChildren<Transform>().Single(x => x.name == "TwistedChildBed");
            var sconce = current.GetComponentsInChildren<Transform>().Single(x => x.name == "BentSconce");
            var visual = sconce.Find("Ordinary wall sconce visual");
            Assert.That(visual, Is.Not.Null);
            Assert.That(bed.Find("Authored furniture visual"), Is.Not.Null);
            Assert.That(bed.GetComponent<BoxCollider>().enabled, Is.True);
            Assert.That(visual.GetComponentsInChildren<Collider>(), Is.Empty);
            if (!string.IsNullOrEmpty(target))
            {
                var camera = Camera.main;
                var original = camera.transform.position;
                try
                {
                    SchoolRoomPresentationPlayModeTests.Capture(camera, System.IO.Path.Combine(target, "WardrobesAfter.png"));
                    foreach (var prop in new[] { bed, sconce })
                    {
                        Vector3 center = prop == bed ? bed.GetComponent<BoxCollider>().bounds.center :
                            visual.GetComponentInChildren<MeshRenderer>().bounds.center;
                        Vector3 focus = original + camera.transform.forward * ((center.y - original.y) / camera.transform.forward.y);
                        camera.transform.position = original + center - focus;
                        SchoolRoomPresentationPlayModeTests.Capture(camera,
                            System.IO.Path.Combine(target, prop.name + "After.png"));
                        if (prop == sconce)
                        {
                            var old = sconce.GetComponentsInChildren<MeshRenderer>(true)
                                .Where(r => !r.transform.IsChildOf(visual)).ToArray();
                            visual.gameObject.SetActive(false);
                            foreach (var r in old) r.enabled = true;
                            try
                            {
                                SchoolRoomPresentationPlayModeTests.Capture(camera,
                                    System.IO.Path.Combine(target, "BentSconceBefore.png"));
                            }
                            finally
                            {
                                foreach (var r in old) r.enabled = false;
                                visual.gameObject.SetActive(true);
                            }
                        }
                    }
                }
                finally { camera.transform.position = original; }
            }
        }
    }
}
#endif
