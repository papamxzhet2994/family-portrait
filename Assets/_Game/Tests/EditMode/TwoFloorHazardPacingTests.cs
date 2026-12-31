using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class TwoFloorHazardPacingTests
    {
        private static readonly Type Hazard = Type.GetType(
            "FamilyPortrait.Environment.ChildhoodIIHazard, Assembly-CSharp", true);
        private static readonly Type Kind = Type.GetType(
            "FamilyPortrait.Environment.ChildhoodIIHazardKind, Assembly-CSharp", true);

        [TestCase("Wire", .78f, 1.15f)]
        [TestCase("Floor", .78f, 1.30f)]
        [TestCase("Mirror", .79f, 1.45f)]
        [TestCase("Toy", .77f, 1.25f)]
        [TestCase("Explosive", .91f, 1.48f)]
        public void RadialTellLeavesTimeToAccelerateOutFromRest(string kind, float authored, float radius)
        {
            foreach (float speed in new[] { 2.72f, 3.25f, 3.40f, 4.12f })
            foreach (float reaction in new[] { .30f, .34f })
            {
                const float acceleration = 18f;
                float seconds = Warning(kind, authored, speed, acceleration, reaction);
                float motion = seconds - reaction;
                float ramp = speed / acceleration;
                float distance = motion < ramp ? .5f * acceleration * motion * motion :
                    speed * (motion - ramp * .5f);
                Assert.That(seconds, Is.GreaterThanOrEqualTo(authored));
                Assert.That(distance, Is.GreaterThanOrEqualTo(radius + .16f - .0001f),
                    "A slow build should have the same room to react rather than absorb a mandatory hit.");
            }
        }

        [TestCase("Television", .81f)]
        [TestCase("Furniture", .92f)]
        [TestCase("MovingObstacle", .69f)]
        public void AuthoredDirectionalTellsStayUnchanged(string kind, float authored)
        {
            Assert.That(Warning(kind, authored, 2.72f, 18f, .34f), Is.EqualTo(authored));
        }

        [Test]
        public void DifficultyProfilesGiveEarlyNormalRoomsMoreBreathingTime()
        {
            var profile = Type.GetType("FamilyPortrait.Difficulty.DifficultyDefinition, Assembly-CSharp", true);
            var normal = Resources.Load("Difficulties/Normal", profile);
            var hard = Resources.Load("Difficulties/Hard", profile);
            Assert.That(normal, Is.Not.Null);
            Assert.That(hard, Is.Not.Null);
            Assert.That(Read("EarlyHazardGrace", normal), Is.GreaterThan(Read("EarlyHazardGrace", hard)));
            Assert.That(Read("HazardReactionSeconds", hard), Is.GreaterThanOrEqualTo(.30f));
            Assert.That(Read("HazardReactionSeconds", normal), Is.GreaterThanOrEqualTo(Read("HazardReactionSeconds", hard)));

            float Read(string name, object value) => (float)profile.GetProperty(name).GetValue(value);
        }

        [TestCase("Wire", .36f)]
        [TestCase("Television", .36f)]
        [TestCase("Furniture", .49f)]
        [TestCase("Mirror", .46f)]
        [TestCase("Floor", .36f)]
        [TestCase("Toy", .36f)]
        [TestCase("MovingObstacle", .51f)]
        [TestCase("Explosive", .53f)]
        public void HazardFoleyIsTheRealImportedRecordingAtTheOriginalCueLength(string name, float release)
        {
            var voice = Type.GetType("FamilyPortrait.Environment.ChildhoodIIHazardVoice, Assembly-CSharp", true);
            var clipMethod = voice.GetMethod("Clip", BindingFlags.Static | BindingFlags.NonPublic);
            var kind = Enum.Parse(Kind, name);
            foreach (bool impact in new[] { false, true })
            {
                string key = "ChildhoodIIHazardFoley/" + name + (impact ? "-Release" : "-Warning");
                var imported = Resources.Load<AudioClip>(key);
                Assert.That(imported, Is.Not.Null, key);
                Assert.That(clipMethod.Invoke(null, new object[] { kind, impact }), Is.SameAs(imported),
                    "Runtime must use the imported Foley, never synthesize replacement pings.");
                Assert.That(UnityEditor.AssetDatabase.GetAssetPath(imported),
                    Is.EqualTo("Assets/_Game/Floors/ChildhoodII/Resources/" + key + ".wav"));
                Assert.That(imported.channels, Is.EqualTo(1));
                Assert.That(imported.frequency, Is.EqualTo(32000));
                Assert.That(imported.samples, Is.EqualTo(Mathf.RoundToInt((impact ? release : .42f) * 32000f)));
                var samples = new float[imported.samples];
                Assert.That(imported.GetData(samples, 0), Is.True, key);
                float peak = 0f, energy = 0f;
                bool finite = true;
                foreach (float sample in samples)
                {
                    finite &= !float.IsNaN(sample) && !float.IsInfinity(sample);
                    peak = Mathf.Max(peak, Mathf.Abs(sample));
                    energy += sample * sample;
                }
                Assert.That(finite, Is.True, key);
                Assert.That(peak, Is.InRange(.12f, impact ? .722f : .602f), key);
                Assert.That(Mathf.Sqrt(energy / samples.Length), Is.GreaterThan(.025f), key + " audible recording");
            }
        }

        private static float Warning(string kind, float baseline, float speed, float acceleration, float reaction) =>
            (float)Hazard.GetMethod("EscapeWarningSeconds", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { Enum.Parse(Kind, kind), baseline, speed, acceleration, reaction });
    }
}
