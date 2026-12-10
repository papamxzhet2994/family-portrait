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

        private static float Warning(string kind, float baseline, float speed, float acceleration, float reaction) =>
            (float)Hazard.GetMethod("EscapeWarningSeconds", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { Enum.Parse(Kind, kind), baseline, speed, acceleration, reaction });
    }
}
