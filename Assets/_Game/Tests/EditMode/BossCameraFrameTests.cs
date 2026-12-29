using System;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class BossCameraFrameTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type FrameType => Type.GetType("FamilyPortrait.Environment.RoomCameraFrame, Assembly-CSharp", true);
        private static Type RoomType => Type.GetType("FamilyPortrait.Childhood.Stage02Room, Assembly-CSharp", true);

        [TestCase("ChildhoodI/dinner-arena")]
        [TestCase("ChildhoodI/mr-cuddles-arena")]
        [TestCase("ChildhoodI/no-signal-arena")]
        [TestCase("ChildhoodII/ch2-other-me")]
        [TestCase("ChildhoodII/ch2-puppet-master")]
        [TestCase("ChildhoodII/ch2-uninvited")]
        public void ArenaReturnsToOrdinaryTrackedPoseAfterItsIntro(string arena)
        {
            string[] name = arena.Split('/');
            var template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(
                $"Assets/_Game/Floors/{name[0]}/Layout/{name[1]}.asset");
            Assert.That(template, Is.Not.Null);
            Assert.That(template.RoomKinds & RoomKind.Boss, Is.EqualTo(RoomKind.Boss));
            var room = new Bounds(Vector3.up, new Vector3(template.RoomSize.x, 3f, template.RoomSize.y));

            var cameraObject = new GameObject("Test camera", typeof(Camera));
            var follow = new GameObject("Adam camera anchor");
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                var frame = cameraObject.AddComponent(FrameType);
                Field("follow").SetValue(frame, follow.transform);
                foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
                {
                    camera.aspect = aspect;
                    var gameplay = FrameType.GetMethod("FrameGameplayRoom");
                    // A normal room with the same authored footprint establishes the target.
                    gameplay.Invoke(frame, new object[] { room, .45f, true });
                    var ordinaryAngle = (Quaternion)Field("orientation").GetValue(frame);
                    float ordinarySize = (float)FrameType.GetProperty("MovingZoom", Hidden).GetValue(frame);
                    Assert.That(Quaternion.Angle(ordinaryAngle, Quaternion.Euler(52f, 0f, 0f)), Is.LessThan(.001f));
                    // A cinematic close-up may still introduce each boss.
                    FrameType.GetMethod("FrameRoom").Invoke(frame, new object[]
                    {
                        new Bounds(Vector3.up * 1.5f, new Vector3(6.6f, 3.6f, 4.7f)),
                        .2f, false, true, (float?)34f
                    });
                    Assert.That((bool)Field("arenaAngle").GetValue(frame), Is.True);
                    gameplay.Invoke(frame, new object[] { room, .45f, true });
                    Assert.That((bool)Field("arenaAngle").GetValue(frame), Is.False);
                    Assert.That((bool)Field("trackInRoom").GetValue(frame), Is.True);
                    Assert.That(Field("framePitch").GetValue(frame), Is.Null);
                    Assert.That(Quaternion.Angle((Quaternion)Field("orientation").GetValue(frame), ordinaryAngle), Is.LessThan(.001f));
                    Assert.That((float)FrameType.GetProperty("MovingZoom", Hidden).GetValue(frame),
                        Is.EqualTo(ordinarySize).Within(.0001f));
                }
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(follow);
            }
        }

        [TestCase(3f)]
        [TestCase(3.75f)]
        public void GeneratedRoomUsesCommonCameraHeightWithoutChangingEncounterBounds(float height)
        {
            var owner = new GameObject("Generated room");
            owner.SetActive(false); // The room's Awake requires an authored enemy roster.
            try
            {
                var room = owner.AddComponent(RoomType);
                var authored = new Vector3(16f, height, 12f);
                RoomType.GetField("size", Hidden).SetValue(room, authored);
                RoomType.GetField("focusOffset", Hidden).SetValue(room, Vector3.up);
                RoomType.GetProperty("TrackPlayerWithCamera", Hidden).GetSetMethod(true).Invoke(room, new object[] { true });
                var encounter = (Bounds)RoomType.GetProperty("CameraBounds").GetValue(room);
                var playable = (Bounds)RoomType.GetProperty("GameplayCameraBounds", Hidden).GetValue(room);
                Assert.That(encounter.size, Is.EqualTo(authored));
                Assert.That(playable.size, Is.EqualTo(new Vector3(16f, 3f, 12f)));
                Assert.That(playable.center, Is.EqualTo(encounter.center));
                // Fixed authored rooms keep their original camera bounds.
                RoomType.GetProperty("TrackPlayerWithCamera", Hidden).GetSetMethod(true).Invoke(room, new object[] { false });
                Assert.That((Bounds)RoomType.GetProperty("GameplayCameraBounds", Hidden).GetValue(room), Is.EqualTo(encounter));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase(16f, 12f)]
        [TestCase(20f, 8.5f)]
        [TestCase(10f, 16f)]
        [TestCase(20f, 15.2f)]
        [TestCase(12f, 10f)]
        public void PerspectiveFitsActualRoomAndKeepsAdamVisibleAtEveryCorner(float width, float depth)
        {
            var owner = new GameObject("Perspective frame QA", typeof(Camera));
            var actor = new GameObject("Adam camera anchor");
            try
            {
                var camera = owner.GetComponent<Camera>();
                var frame = owner.AddComponent(FrameType);
                Field("follow").SetValue(frame, actor.transform);
                var room = new Bounds(Vector3.up, new Vector3(width, 3f, depth));
                foreach (float aspect in new[] { 4f/3f, 16f/9f, 21f/9f })
                {
                    camera.aspect = aspect;
                    // Every corner of a fixed presentation (e.g. introductory
                    // shot or reward room) fits its actual perspective depth.
                    FrameType.GetMethod("FrameGameplayRoom").Invoke(frame,new object[]{ room, .45f, false });
                    FrameType.GetMethod("FrameSettledPreview").Invoke(frame, null);
                    Assert.That(camera.orthographic, Is.False);
                    Assert.That(camera.fieldOfView, Is.EqualTo(30f).Within(.001f));
                    for (int corner=0; corner<8; ++corner)
                    {
                        Vector3 point = room.center + Vector3.Scale(room.extents, new Vector3(
                            (corner & 1)==0 ? -1f:1f, (corner & 2)==0 ? -1f:1f, (corner & 4)==0 ? -1f:1f));
                        var marker = camera.WorldToViewportPoint(point);
                        Assert.That(marker.z, Is.GreaterThan(camera.nearClipPlane));
                        Assert.That(marker.x, Is.InRange(.001f,.999f));
                        Assert.That(marker.y, Is.InRange(.001f,.999f));
                    }
                    // Ordinary tracked geometry is the same at every floor
                    // format and screen aspect including narrow corridors.
                    foreach (float x in new[] { -1f, 1f })
                    foreach (float z in new[] { -1f, 1f })
                    {
                        actor.transform.position = room.center + new Vector3(x*(width*.5f-1.1f), -.97f, z*(depth*.5f-1.1f));
                        FrameType.GetMethod("FrameGameplayRoom").Invoke(frame,new object[]{ room, .45f, true });
                        FrameType.GetMethod("FrameSettledPreview").Invoke(frame, null);
                        foreach(float height in new[] { 0f, 1.3f })
                        {
                            var marker = camera.WorldToViewportPoint(actor.transform.position + Vector3.up*height);
                            Assert.That(marker.z, Is.GreaterThan(camera.nearClipPlane));
                            Assert.That(marker.x, Is.InRange(.035f,.965f));
                            Assert.That(marker.y, Is.InRange(.035f,.965f));
                        }
                        float halfHeight=(float)FrameType.GetProperty("ViewHalfHeight").GetValue(frame);
                        float distance=(float)FrameType.GetProperty("ViewDistance").GetValue(frame);
                        Assert.That(halfHeight/distance, Is.EqualTo(Mathf.Tan(15f*Mathf.Deg2Rad)).Within(.0001f));
                        var floor = new Plane(Vector3.up, actor.transform.position);
                        foreach(float edge in new[] { 0f,1f })
                        {
                            var ray=camera.ViewportPointToRay(new Vector3(edge,0f));
                            Assert.That(floor.Raycast(ray,out float hit), Is.True);
                            Assert.That(Mathf.Abs(ray.GetPoint(hit).x-room.center.x),
                                Is.LessThanOrEqualTo(room.extents.x+.55f), "Nearest visible floor must not extend into a neighbouring room.");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void AllRoomsShareGameplayPitchWithoutChangingCinematics()
        {
            var owner = new GameObject("Reading room perspective QA", typeof(Camera));
            var actor = new GameObject("Adam tracking anchor");
            try
            {
                var frame = owner.AddComponent(FrameType);
                var view = owner.GetComponent<Camera>();
                Field("follow").SetValue(frame, actor.transform);
                Bounds bounds = new Bounds(Vector3.up, new Vector3(16f, 3f, 12f));
                var template = FrameType.GetMethod("FrameTemplateGameplayRoom", Hidden);
                var ordinary = FrameType.GetMethod("FrameGameplayRoom");
                var cinematic = FrameType.GetMethod("FrameRoom");
                var settle = FrameType.GetMethod("FrameSettledPreview");
                void CheckAngle(float expected)
                {
                    settle.Invoke(frame,null);
                    Assert.That(view.orthographic, Is.False);
                    Assert.That(view.fieldOfView, Is.EqualTo(30f).Within(.001f));
                    Assert.That(Quaternion.Angle(view.transform.rotation, Quaternion.Euler(expected,0,0)),
                        Is.LessThan(.001f));
                }
                foreach(float aspect in new[]{4f/3f,16f/9f,21f/9f})
                {
                    view.aspect=aspect;
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-reading-room"});
                    CheckAngle(52f);
                    Assert.That(Field("framePitch").GetValue(frame),Is.Null,
                        "Do not turn this ordinary gameplay room into a cinematic (also controls depth of field).");
                    Assert.That((bool)Field("arenaAngle").GetValue(frame),Is.False);
                    Assert.That((bool)Field("trackInRoom").GetValue(frame),Is.True);
                    // Reshaped rooms and every other school template use the same angle.
                    var reshaped = new Bounds(Vector3.up, new Vector3(20f,3f,8.5f));
                    template.Invoke(frame,new object[]{reshaped,.45f,true,"school1-reading-room"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-computer-lab"});
                    CheckAngle(52f);
                    var gym = new Bounds(Vector3.up, new Vector3(20f,3f,15.2f));
                    template.Invoke(frame,new object[]{gym,.45f,true,"school1-gym"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-gym-trial"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-assembly-hall"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-chemistry"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-locked-library"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-classroom"});
                    CheckAngle(52f);
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-reading-room"});
                    CheckAngle(52f);
                    ordinary.Invoke(frame,new object[]{bounds,.45f,true});
                    CheckAngle(52f); // Generic gameplay preview has the same angle.
                    template.Invoke(frame,new object[]{bounds,.45f,true,"school1-reading-room"});
                    cinematic.Invoke(frame,new object[]{bounds,.45f,false,false,(float?)34f});
                    CheckAngle(34f);
                    // Default cinematic frame still uses the original serialized pitch.
                    cinematic.Invoke(frame,new object[]{bounds,.45f,false,false,null});
                    CheckAngle(60f);
                    foreach (string id in new [] { "toys-corner", "ch2-other-me", "school1-classroom", null })
                    {
                        template.Invoke(frame,new object[]{bounds,.45f,true,id});
                        CheckAngle(52f);
                        template.Invoke(frame,new object[]{bounds,.45f,false,id});
                        CheckAngle(52f);
                        Assert.That((bool)Field("trackInRoom").GetValue(frame),Is.False);
                        Assert.That(Field("framePitch").GetValue(frame),Is.Null);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(actor);
            }
        }

        private static FieldInfo Field(string name) => FrameType.GetField(name, Hidden);
    }
}
