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
                    Assert.That(Quaternion.Angle(ordinaryAngle, Quaternion.Euler(48f, 0f, 0f)), Is.LessThan(.001f));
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

        private static FieldInfo Field(string name) => FrameType.GetField(name, Hidden);
    }
}
