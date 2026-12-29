using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ReadingRoomEnemyLightTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const uint EnemyRimLayer = 1u << 7;

        [TestCase("school1-reading-room", true)]
        [TestCase("school1-computer-lab", true)]
        [TestCase("school1-gym", true)]
        [TestCase("school1-gym-trial", false)]
        [TestCase("school1-assembly-hall", false)]
        [TestCase("school1-chemistry", false)]
        [TestCase("school1-locked-library", false)]
        [TestCase("school1-classroom", false)]
        [TestCase("ch2-unwound-toyroom", false)]
        [TestCase(null, false)]
        public void ColdFillIsCreatedOnlyForTheApprovedSchoolPilots(string templateId, bool expected)
        {
            var owner = new GameObject("Temporary room");
            owner.SetActive(false);
            try
            {
                var roomType = Type.GetType("FamilyPortrait.Childhood.Stage02Room, Assembly-CSharp", true);
                var room = owner.AddComponent(roomType);
                var dimensions = templateId == "school1-gym" ? new Vector3(20f,3f,15.2f) : new Vector3(16f,3f,12f);
                roomType.GetField("size", Instance).SetValue(room, dimensions);
                var setup = roomType.GetMethod("ConfigureReadingRoomEnemyLight", Instance);
                setup.Invoke(room, new object[] { templateId });
                Assert.That(roomType.GetProperty("UsesSchoolPilotLook", Instance).GetValue(room), Is.EqualTo(expected));
                // Configure again (both shell variants share the same template ID).
                setup.Invoke(room, new object[] { templateId });
                var lights = owner.GetComponentsInChildren<Light>(true);
                Assert.That(lights.Length, Is.EqualTo(expected ? 2 : 0));
                if (!expected) return;
                foreach (var lamp in lights)
                {
                    Assert.That(lamp.type, Is.EqualTo(LightType.Spot));
                    Assert.That(lamp.shadows, Is.EqualTo(LightShadows.None));
                    Assert.That((uint)lamp.renderingLayerMask, Is.EqualTo(EnemyRimLayer));
                    Assert.That(lamp.color.b, Is.GreaterThan(lamp.color.r));
                    Assert.That(lamp.intensity, Is.GreaterThan(0f));
                    Assert.That(lamp.range, Is.GreaterThanOrEqualTo(22f));
                }
                Light left = lights[0].transform.localPosition.x < 0f ? lights[0] : lights[1];
                Light right = left == lights[0] ? lights[1] : lights[0];
                Assert.That(left.transform.localPosition.x, Is.EqualTo(-right.transform.localPosition.x).Within(.0001f));
                Assert.That(left.transform.localPosition.y, Is.EqualTo(right.transform.localPosition.y));
                Assert.That(left.transform.localPosition.z, Is.EqualTo(right.transform.localPosition.z));
                Assert.That(right.intensity/left.intensity, Is.EqualTo(82f/160f).Within(.0001f));
                Assert.That(Mathf.Abs(left.transform.localPosition.x), Is.EqualTo(4.2f * dimensions.x/16f).Within(.0001f));
                Assert.That(owner.GetComponentsInChildren<Collider>(true), Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void EnemyRimAddsOnlyToOriginalBodyMeshesAndPreservesExistingLightBits()
        {
            var root = new GameObject("Temporary enemy");
            try
            {
                var visual = new GameObject("Original visual");
                visual.transform.SetParent(root.transform, false);
                var mesh = visual.AddComponent<MeshRenderer>();
                mesh.renderingLayerMask = 3u;
                var bone = new GameObject("Skinned part");
                bone.transform.SetParent(visual.transform, false);
                var skin = bone.AddComponent<SkinnedMeshRenderer>();
                skin.renderingLayerMask = 5u;
                var trailNode = new GameObject("Trail");
                trailNode.transform.SetParent(visual.transform, false);
                var trail = trailNode.AddComponent<TrailRenderer>();
                trail.renderingLayerMask = 1u;
                var enemyKind = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy+Archetype, Assembly-CSharp", true);
                var type = Type.GetType("FamilyPortrait.Enemies.EnemyPresentation, Assembly-CSharp", true);
                var presentation = Activator.CreateInstance(type, Instance, null, new object[]
                {
                    root.transform, visual.transform, null, null, 0f, Enum.Parse(enemyKind, "Toy"),
                    Color.clear, false, false
                }, null);
                // Simulate an attack cue generated after the original mesh was bound.
                var cue = new GameObject("Runtime attack cue");
                cue.transform.SetParent(visual.transform, false);
                var cueRenderer = cue.AddComponent<MeshRenderer>();
                cueRenderer.renderingLayerMask = 1u;

                var apply = type.GetMethod("AddBodyLightLayer", Instance);
                apply.Invoke(presentation, new object[] { EnemyRimLayer });
                apply.Invoke(presentation, new object[] { EnemyRimLayer });
                Assert.That(mesh.renderingLayerMask, Is.EqualTo(3u | EnemyRimLayer));
                Assert.That(skin.renderingLayerMask, Is.EqualTo(5u | EnemyRimLayer));
                Assert.That(trail.renderingLayerMask, Is.EqualTo(1u));
                Assert.That(cueRenderer.renderingLayerMask, Is.EqualTo(1u));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
