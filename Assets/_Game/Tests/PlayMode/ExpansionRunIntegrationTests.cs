#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionRunIntegrationTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] Passives = { "sound_collapse", "screaming_mirror", "broken_frequency",
            "nervous_system", "dead_channel", "inner_demons", "pressure_point", "damaged_eardrum",
            "aftershock", "uncontrolled_anger" };
        private GameObject fixture;

        [TearDown]
        public void TearDown()
        {
            if (fixture != null)
                UnityEngine.Object.DestroyImmediate(fixture);
        }

        [Test]
        public void CampaignHandoffPayloadRetainsAllExpandedItemsAndExactActiveCharges()
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", Game("Childhood.ItemRewardCatalog"));
            Assert.That(catalog, Is.Not.Null);
            foreach (string active in new[] { "dead_pixels", "memory_loss" })
            {
                var old = Player("Before the hatch", new Vector3(-3f, 0f, 0f));
                foreach (string id in Passives)
                {
                    Assert.That(Call(old, "EquipItem", id), Is.True, id);
                    Assert.That(Call(old, "EquipItem", id), Is.False, "Cannot stack the identical pickup.");
                }
                var definition = Call(catalog, "FindActive", active);
                Assert.That(definition, Is.Not.Null);
                int capacity = (int)Property(definition, "Capacity");
                int remaining = Mathf.Max(0, capacity - 1);
                Call(old, "EquipActiveItem", definition, remaining);
                object checkpoint = Call(old, "CaptureCheckpoint");

                var arrived = Player("After the hatch", new Vector3(3f, 0f, 0f));
                Assert.That(Call(arrived, "CanRestoreCheckpoint", checkpoint), Is.True);
                Call(arrived, "RestoreCheckpoint", checkpoint);
                foreach (var id in Passives)
                    Assert.That(Call(arrived, "OwnsItem", id), Is.True, id);
                Assert.That(Property(Property(arrived, "ActiveItem"), "Id"), Is.EqualTo(active));
                Assert.That(Property(arrived, "ActiveCharges"), Is.EqualTo(remaining));
            }
        }

        [UnityTest]
        public IEnumerator ExistingBuildAndBoundedExtraPulsesCannotFeedPressureHitStack()
        {
            var player = Player("Player", Vector3.zero);
            var target = Place("Enemy", Vector3.forward * 3.2f).AddComponent(Game("Enemies.Stage02Enemy"));
            var health = (Component)Property(target, "EnemyHealth");
            Call(health, "Configure", 75f, 0f);
            var pool = Place("Shared pulse pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            Call(player, "ConfigureStage", pool, null);
            foreach (string id in new[] { "pressure_point", "damaged_eardrum", "feedback", "chorus",
                         "delay", "resonance", "broken_speaker", "loose_tooth" })
                Assert.That(Call(player, "EquipItem", id), Is.True, id);
            Call(player, "SetRoomBattle", true);
            Physics.SyncTransforms();

            object Stats() => Property(player, "Stats");
            Vector3 at = player.transform.position + Vector3.up * .86f;
            float start = (float)Property(health, "Current");
            var mask = (LayerMask)(~0);

            Assert.That(Call(pool, "SpawnExpansionPulse", at, Vector3.forward, player.gameObject, Stats(), mask), Is.True);
            yield return Until(() => (float)Property(health, "Current") < start);
            Assert.That(Field(player, "pressureStacks"), Is.EqualTo(0), "An extra hits but is never a primary proc source.");

            Call(pool, "SpawnExpansionPrimary", at, Vector3.forward, player.gameObject, Stats(), false, mask,
                2, false, true, true, true, false);
            yield return Until(() => (int)Field(player, "pressureStacks") == 1);
            Assert.That(Field(player, "pressureTarget"), Is.SameAs(health));
            Call(player, "SetRoomBattle", false);
            Assert.That(Field(player, "pressureStacks"), Is.EqualTo(0), "Room trackers cannot escape to the next floor.");
        }

        private IEnumerator Until(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 4f;
            while (!done() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(done(), Is.True);
        }

        private GameObject Place(string name, Vector3 local)
        {
            if (fixture == null)
            {
                fixture = new GameObject("Expansion integration fixture");
                fixture.transform.position = new Vector3(750f, 0f, 750f);
            }
            var actor = new GameObject(name);
            actor.transform.SetParent(fixture.transform, false);
            actor.transform.localPosition = local;
            return actor;
        }

        private Component Player(string name, Vector3 local)
        {
            var actor = Place(name, local);
            var player = actor.AddComponent(Game("Combat.PlayerCombat"));
            ((Behaviour)actor.GetComponent(Game("Characters.GameplayHeroMotor"))).enabled = false;
            return player;
        }

        private static Type Game(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static object Property(object target, string name) =>
            target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Field(object target, string name) =>
            target.GetType().GetField(name, Members).GetValue(target);
        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
    }
}
#endif
