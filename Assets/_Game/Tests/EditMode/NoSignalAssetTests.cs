using System;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class NoSignalAssetTests
    {
        private const string Root = "Assets/_Game/";

        [TestCase("ChannelTurn", 1.125f)]
        [TestCase("StaticCharge", .655f)]
        [TestCase("Broadcast", .650f)]
        [TestCase("CableStrike", .390f)]
        [TestCase("PowerDown", 1.300f)]
        [TestCase("Resources/FP_NoSignalRaster", .890f)]
        public void RecordedApplianceCuesPreserveOriginalActionDurations(string name, float length)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Boss/NoSignal/" + name + ".wav");
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.channels, Is.EqualTo(1));
            Assert.That(clip.length, Is.EqualTo(length).Within(.002f));
        }

        [Test]
        public void BigMouthHeavyKnellKeepsOriginalCueSlotAndDuration()
        {
            var cue = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Boss/BigMouthKnell.wav");
            var boss = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/BigMouth.prefab")
                .GetComponentsInChildren<MonoBehaviour>(true).Single(c => c && c.GetType().Name == "BigMouth");
            var data = new SerializedObject(boss);
            Assert.That(cue, Is.Not.Null);
            Assert.That(cue.channels, Is.EqualTo(1));
            Assert.That(cue.length, Is.EqualTo(1.36f).Within(.002f));
            Assert.That(data.FindProperty("knellSound").objectReferenceValue, Is.SameAs(cue));
        }

        [Test]
        public void AlternativeEncounterImportsWithoutReplacingBigMouth()
        {
            var template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(Root + "Floors/ChildhoodI/Layout/no-signal-arena.asset");
            var classic = AssetDatabase.LoadAssetAtPath<RoomTemplate>(Root + "Floors/ChildhoodI/Layout/dinner-arena.asset");
            Assert.That(template, Is.Not.Null);
            Assert.That(classic, Is.Not.Null);
            Assert.That(template.Environment, Is.Not.SameAs(classic.Environment));
            Assert.That(template.RoomSize, Is.EqualTo(new Vector2(16f, 12f)));
            Assert.That(template.EntryPoints.Length, Is.EqualTo(4));
            var encounter = template.Environment.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(value => value != null && value.GetType().Name == "NoSignalEncounter");
            Assert.That(encounter.GetType().BaseType.Name, Is.EqualTo("BossEncounter"));
            var data = new SerializedObject(encounter);
            var boss = (Component)data.FindProperty("boss").objectReferenceValue;
            Assert.That(boss, Is.Not.Null);
            Assert.That(((Component)data.FindProperty("reward").objectReferenceValue).gameObject.activeSelf, Is.False);
            Assert.That(((GameObject)data.FindProperty("exit").objectReferenceValue).activeSelf, Is.False);
            var options = new SerializedObject(boss);
            foreach (string key in new[] { "tuning", "staticCharge", "broadcast", "cable", "powerOff" })
                Assert.That(options.FindProperty(key).objectReferenceValue, Is.TypeOf<AudioClip>(), key);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Boss/Resources/NoSignal/NoSignal.fbx");
            Assert.That(model, Is.Not.Null);
            var nodes = model.GetComponentsInChildren<Transform>().Select(node => node.name).ToArray();
            Assert.That(nodes, Does.Contain("CRT_Head").And.Contain("ScreenGlass").And.Contain("Port")
                .And.Contain("CableRoot_L").And.Contain("CableRoot_R"));
            var rendered = model.GetComponentsInChildren<MeshRenderer>();
            Assert.That(rendered.Length, Is.InRange(10, 28));
            var display = rendered.Single(item => item.name == "ScreenGlass").sharedMaterial;
            Assert.That(display.GetTexture("_BaseMap").name, Is.EqualTo("NoSignal_Screen"));
        }

        [Test]
        public void StaticHasAContinuousSafeLaneInEitherArrangement()
        {
            var type = Type.GetType("FamilyPortrait.Enemies.NoSignalPattern, Assembly-CSharp", true);
            MethodInfo tile = type.GetMethod("Tile", BindingFlags.Static | BindingFlags.NonPublic);
            var room = new Rect(-7.35f, -5.35f, 14.7f, 10.7f);
            foreach (bool flipped in new[] { true, false })
            {
                Rect[] occupied = Enumerable.Range(0, 4)
                    .Select(index => (Rect)tile.Invoke(null, new object[] { room, index, flipped })).ToArray();
                Assert.That(occupied.All(item => room.Contains(item.center)), Is.True);
                for (float x = room.xMin + .2f; x < room.xMax; x += .25f)
                    Assert.That(occupied.Any(item => item.Contains(new Vector2(x, 0f))), Is.False);
                Assert.That(occupied.Sum(item => item.width * item.height), Is.LessThan(room.width * room.height * .4f));
            }
        }
    }
}
