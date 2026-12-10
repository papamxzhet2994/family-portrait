using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class PlayerBalanceTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type CombatType(string name) =>
            Type.GetType($"FamilyPortrait.Combat.{name}, Assembly-CSharp", throwOnError: true);

        private static object BaseStats()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Game/Scripts/Combat/Default Player Stats.asset");
            Assert.That(asset, Is.Not.Null);
            return asset.GetType().GetProperty("Values").GetValue(asset);
        }

        private static float Read(object stats, string field) =>
            Convert.ToSingle(stats.GetType().GetField(field).GetValue(stats));

        [Test]
        public void AssetAndFallbackAgreeWithoutChangingSaveHealthOrProjectileRange()
        {
            object serialized = BaseStats();
            object fallback = CombatType("PlayerStatValues").GetProperty("Defaults").GetValue(null);
            foreach (var field in serialized.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                Assert.That(field.GetValue(serialized), Is.EqualTo(field.GetValue(fallback)), field.Name);
            Assert.That(Read(serialized, "MaxHealth"), Is.EqualTo(6f));
            Assert.That(Read(serialized, "MoveSpeed"), Is.EqualTo(3.4f).Within(.0001f));
            Assert.That(Read(serialized, "Range"), Is.EqualTo(8f));
            Assert.That(Read(serialized, "Damage") * Read(serialized, "FireRate"), Is.EqualTo(7.7f).Within(.0001f));
        }

        [TestCase("mothers_sweater,old_backpack,unsent_message", true, 3.094f, 7.7f, 1)]
        [TestCase("mothers_sweater,family_portrait", false, 2.84648f, 9.6558f, 1)]
        [TestCase("broken_microphone,distortion,delay", true, 3.4f, 10.164f, 1)]
        [TestCase("broken_microphone,distortion,fuzz,mute", true, 3.4f, 10.13782f, 1)]
        [TestCase("broken_microphone,distortion,fuzz,mute,chorus,second_voice,delay,independence,empty_chair", true, 3.944f, 13.01661f, 3)]
        public void LoadoutMovementAndPrimaryOutputStayPredictable(string ids, bool solo, float move, float dps, int impulses)
        {
            Type loadoutType = CombatType("RunItemLoadout");
            object loadout = Activator.CreateInstance(loadoutType, nonPublic: true);
            foreach (string id in ids.Split(','))
                Assert.That(loadoutType.GetMethod("TryEquip", Internal).Invoke(loadout, new object[] { id }), Is.True, id);
            var context = Activator.CreateInstance(CombatType("RunItemContext"), Internal, null,
                new object[] { false, solo, false, 0, 4 }, null);
            object stats = loadoutType.GetMethod("Resolve", Internal).Invoke(loadout,
                new[] { BaseStats(), Activator.CreateInstance(CombatType("StatModifiers")), context });
            Assert.That(Read(stats, "MoveSpeed"), Is.EqualTo(move).Within(.0001f));
            Assert.That(Read(stats, "Damage") * Read(stats, "FireRate"), Is.EqualTo(dps).Within(.0002f));
            Assert.That(Read(stats, "Impulses"), Is.EqualTo(impulses));
        }

        [Test]
        public void UnsentMessageMatchesTheAdvertisedDodgeWindow()
        {
            var seconds = (float)CombatType("PlayerCombat")
                .GetField("SilenceSeconds", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
            Assert.That(seconds, Is.EqualTo(1.10f).Within(.0001f));
            const string model = "Assets/_Game/Art/Models/ChildhoodRewards/UnsentMessage.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            Assert.That(prefab, Is.Not.Null);
            var pickupType = Type.GetType("FamilyPortrait.Childhood.CatalogPickup, Assembly-CSharp", throwOnError: true);
            Component pickup = prefab.GetComponent(pickupType);
            Assert.That(pickup, Is.Not.Null);
            string displayed = (string)pickupType.GetProperty("Effect").GetValue(pickup);
            string period = seconds.ToString("0.#", new System.Globalization.CultureInfo("ru-RU"));
            Assert.That(displayed, Does.Contain(period + " с"));
        }
    }
}
