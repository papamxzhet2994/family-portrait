#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionItemCueBudgetTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type Art = Type.GetType("FamilyPortrait.Childhood.ExpansionItemArt, Assembly-CSharp", true);
        private static readonly Type Fx = Type.GetType("FamilyPortrait.Childhood.ExpansionItemFx, Assembly-CSharp", true);
        // The Play Mode asmdef cannot reference the predefined gameplay assembly.
        private static readonly Type Accessibility = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);

        private Component Owned => (Component)Fx.GetField("active", Members).GetValue(null);

        [TearDown]
        public void Clear()
        {
            Component current = Owned;
            if (current != null)
                UnityEngine.Object.DestroyImmediate(current.gameObject);
        }

        [Test]
        public void DecorativeFloodCannotEraseActiveCastsOrTheScheduledAndContactAccents()
        {
            Vector3 first = Vector3.left * 3f, second = Vector3.right * 3f;
            Play("dead_pixels", Vector3.zero);
            Play("memory_loss", Vector3.zero);
            Play("sound_collapse", Vector3.zero);
            Prime(first);
            Prime(second);
            Play("aftershock", first);

            for (int i = 0; i < 256; i++)
                Play(i % 2 == 0 ? "broken_frequency" : "uncontrolled_anger", Vector3.forward * (i % 5));

            var bursts = ((Array)Fx.GetField("bursts", Members).GetValue(Owned)).Cast<object>()
                .Where(x => (float)Read(x, "Duration") > 0f).ToArray();
            Assert.That(bursts.Length, Is.EqualTo(7));
            foreach (int important in new[] { 0, 8, 10, 11 })
                Assert.That(bursts.Select(x => (int)Read(x, "Motif")), Has.Member(important));
            object lead = bursts.Single(x => (int)Read(x, "Motif") == 12);
            Assert.That((Vector3)Read(lead, "Position"), Is.EqualTo(second), "Only the matching lead-in retires.");
            Assert.That((float)Read(lead, "Duration"), Is.EqualTo(.39f));
            Prime(Vector3.back * 3f);
            Assert.That(((Array)Fx.GetField("bursts", Members).GetValue(Owned)).Cast<object>()
                .Count(x => (float)Read(x, "Duration") > 0f), Is.EqualTo(8));
        }

        [Test]
        public void MinimumEffectsRetainLeadOutlineBelowHostileWarningsAndRoomClearRemovesIt()
        {
            PropertyInfo effectsIntensity = Accessibility.GetProperty("EffectsIntensity", Members);
            PropertyInfo flashIntensity = Accessibility.GetProperty("FlashIntensity", Members);
            float density = (float)effectsIntensity.GetValue(null), flash = (float)flashIntensity.GetValue(null);
            float timeScale = Time.timeScale;
            try
            {
                effectsIntensity.SetValue(null, 0f);
                flashIntensity.SetValue(null, 0f);
                Time.timeScale = 0f;
                Prime(Vector3.zero);
                Component view = Owned;
                Fx.GetMethod("LateUpdate", Members).Invoke(view, null);
                var mesh = view.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount, Is.GreaterThanOrEqualTo(96));
                Assert.That(mesh.bounds.size.x, Is.GreaterThan(2.1f));
                Assert.That(mesh.colors.Max(x => x.a), Is.GreaterThan(.40f));
                var warning = Resources.Load<Material>("Stage02EnemyWarning");
                Assert.That(warning, Is.Not.Null);
                var renderer = view.GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterial.renderQueue, Is.LessThan(warning.renderQueue));
                Art.GetMethod("ClearEffects", Members).Invoke(null, null);
                Assert.That(renderer.enabled, Is.False);
            }
            finally
            {
                Time.timeScale = timeScale;
                effectsIntensity.SetValue(null, density);
                flashIntensity.SetValue(null, flash);
            }
        }

        private static object Read(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
        private static void Play(string id, Vector3 at) => Art.GetMethod("Play", Members).Invoke(null,
            new object[] { id, at, Vector3.forward, 1.24f, false });
        private static void Prime(Vector3 at) => Art.GetMethod("PlayAftershockLeadIn", Members).Invoke(null,
            new object[] { at, Vector3.forward, 1.24f, .39f });
    }
}
#endif
