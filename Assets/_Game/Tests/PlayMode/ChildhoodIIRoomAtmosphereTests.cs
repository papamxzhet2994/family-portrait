#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIRoomAtmosphereTests
    {
        [UnityTest]
        public IEnumerator WindowProjectionRetainsUnchangedUniformsAndRespondsToEdits()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Art/Environment/Apartment/Evening light.prefab");
            Assert.That(asset, Is.Not.Null);
            var prefab = UnityEngine.Object.Instantiate(asset);
            var cookie = new Texture2D(8, 8);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                Type type = Type.GetType("FamilyPortrait.Environment.RoomLightRig, Assembly-CSharp", true);
                Component rig = prefab.GetComponent(type);
                var light = (Light)type.GetField("window", flags).GetValue(rig);
                var block = (MaterialPropertyBlock)type.GetField("block", flags).GetValue(rig);
                MethodInfo sample = type.GetMethod("FilmTime", flags);
                int projector = Shader.PropertyToID("_Projector"), aperture = Shader.PropertyToID("_Window");
                int air = Shader.PropertyToID("_Air");
                sample.Invoke(rig, new object[] { 1f });
                var first = block.GetMatrix(projector);
                var firstCookie = block.GetTexture(aperture);
                sample.Invoke(rig, new object[] { 2f });
                Assert.That(block.GetMatrix(projector), Is.EqualTo(first));
                Assert.That(block.GetTexture(aperture), Is.EqualTo(firstCookie));
                Assert.That(block.GetVector(air).x, Is.EqualTo(2f), "Dust animation must retain its live clock.");

                light.transform.localPosition += Vector3.right;
                light.spotAngle += 4f;
                light.cookie = cookie;
                sample.Invoke(rig, new object[] { 3f });
                float zoom = .5f / Mathf.Tan(light.spotAngle * Mathf.Deg2Rad * .5f);
                Assert.That(block.GetMatrix(projector), Is.EqualTo(
                    Matrix4x4.Scale(new Vector3(zoom, zoom, 1)) * light.transform.worldToLocalMatrix));
                Assert.That(block.GetMatrix(projector), Is.Not.EqualTo(first));
                Assert.That(block.GetTexture(aperture), Is.EqualTo(cookie));
                light.cookie = null;
                sample.Invoke(rig, new object[] { 4f });
                Assert.That(block.GetTexture(aperture), Is.EqualTo(Texture2D.whiteTexture));
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab);
                UnityEngine.Object.Destroy(cookie);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovingRoomDetailAndCueStopWithTheRoom()
        {
            var configuration = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var room = configuration.Templates.Single(t => t.Identifier == "ch2-crooked-clockwall");
            var prefab = UnityEngine.Object.Instantiate(room.Environment);
            try
            {
                var type = Type.GetType("FamilyPortrait.Environment.ChildhoodIIRoomMotion, Assembly-CSharp", true);
                var motion = prefab.GetComponentInChildren(type, true);
                var source = motion.GetComponent<AudioSource>();
                Assert.That(source.clip, Is.Not.Null);
                Assert.That(source.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
                Assert.That(source.spatialBlend, Is.GreaterThan(.5f));
                var target = (Transform)type.GetField("movingDetail",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(motion);
                Quaternion rest = target.localRotation;
                float deadline = Time.realtimeSinceStartup + 4f;
                bool played = false;
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (source.isPlaying)
                    {
                        played = true;
                        break;
                    }
                    yield return null;
                }
                Assert.That(played, Is.True, "The clock cue must be triggered by its room.");
                Assert.That(Quaternion.Angle(rest, target.localRotation), Is.GreaterThan(.1f));
                prefab.SetActive(false);
                Assert.That(source.isPlaying, Is.False);
                Assert.That(Quaternion.Angle(rest, target.localRotation), Is.LessThan(.05f));
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab);
            }
        }
    }
}
#endif