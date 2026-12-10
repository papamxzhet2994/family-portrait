#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class RoomInteractionPolishTests
    {
        private const BindingFlags Members = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type Accent = Type.GetType(
            "FamilyPortrait.Environment.RoomInteractionAccent, Assembly-CSharp", true);
        private static readonly Type Accessibility = Type.GetType(
            "FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);

        [Test]
        public void ArrivalEasesToTheExistingRestPoseWithoutOvershoot()
        {
            MethodInfo method = Accent.GetMethod("ArrivalOffset", Members);
            float At(float t) => (float)method.Invoke(null, new object[] { t, .11f });
            Assert.That(At(-1f), Is.EqualTo(-.11f));
            Assert.That(At(.34f), Is.EqualTo(0f));
            Assert.That(At(50f), Is.EqualTo(0f));
            for (int i = 1; i <= 34; i++)
            {
                Assert.That(At(i * .01f), Is.GreaterThanOrEqualTo(At((i - 1) * .01f)));
                Assert.That(At(i * .01f), Is.LessThanOrEqualTo(0f));
            }
        }

        [Test]
        public void DebrisCannotStarveSecretAndRewardCuesOrAddPhysicalObjects()
        {
            var parent = new GameObject("Test room");
            PropertyInfo effect = Accessibility.GetProperty("EffectsIntensity", Members);
            PropertyInfo flash = Accessibility.GetProperty("FlashIntensity", Members);
            float restoreEffect = (float)effect.GetValue(null), restoreFlash = (float)flash.GetValue(null);
            try
            {
                effect.SetValue(null, 1f);
                for (int i = 0; i < 50; i++)
                    Emit("Debris", parent.transform);
                Assert.That(parent.transform.childCount, Is.EqualTo(7));
                effect.SetValue(null, 0f);
                flash.SetValue(null, 0f);
                Emit("Threshold", parent.transform);
                Emit("RarePickup", parent.transform);
                Emit("BossReward", parent.transform);
                Assert.That(parent.transform.childCount, Is.EqualTo(10));
                Assert.That(parent.GetComponentsInChildren<Collider>(), Is.Empty);
                Assert.That(parent.GetComponentsInChildren<Light>(), Is.Empty);
                Assert.That(parent.GetComponentsInChildren<AudioSource>(), Is.Empty);
                foreach (string mark in new[] { "Threshold", "RarePickup", "BossReward" })
                {
                    var visible = parent.transform.Find("Room accent: " + mark);
                    Assert.That(visible, Is.Not.Null);
                    Assert.That(visible.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(12));
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
                effect.SetValue(null, restoreEffect);
                flash.SetValue(null, restoreFlash);
            }
        }

        private static void Emit(string kind, Transform parent) =>
            Accent.GetMethod("Emit", Members).Invoke(null, new object[]
            {
                parent, Vector3.up, Enum.Parse(Accent.GetNestedType("Kind", BindingFlags.NonPublic), kind), 1f
            });
    }
}
#endif
