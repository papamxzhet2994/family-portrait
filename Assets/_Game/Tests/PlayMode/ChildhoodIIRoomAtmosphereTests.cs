#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIRoomAtmosphereTests
    {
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