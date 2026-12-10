#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionHitPolishTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject garden;

        [TearDown]
        public void Release()
        {
            Game("Childhood.ExpansionItemArt").GetMethod("ClearEffects", Members).Invoke(null, null);
            if (garden != null)
                UnityEngine.Object.DestroyImmediate(garden);
        }

        [Test]
        public void AftershockUsesLiveWaveEvenWithoutHitboxesAndRespectsSolidBreakables()
        {
            Component room = Room();
            var player = Player();
            var primary = Enemy(room, Vector3.zero);
            var open = Enemy(room, Vector3.right * .92f, withCollider: false);
            var hidden = Enemy(room, Vector3.left * .94f);
            var oldWaveEnemy = Enemy(room, Vector3.forward * .93f);
            SetRoster(room, primary, open, hidden);

            var barrier = Place("Destructible cover", room.transform, Vector3.left * .48f);
            barrier.AddComponent(Game("Combat.Health"));
            var box = barrier.AddComponent<BoxCollider>();
            box.center = Vector3.up * .65f;
            box.size = new Vector3(.16f, 1.10f, .52f);
            Physics.SyncTransforms();

            Hit(player, primary);
            Call(player, "TickExpansionHits", .15f);
            Assert.That(Current(open), Is.EqualTo(20f), "The lead-in is not damage.");
            Call(player, "TickExpansionHits", .26f);
            Assert.That(Current(open), Is.LessThan(20f), "Current wave members do not depend on hitbox enumeration.");
            Assert.That(Current(hidden), Is.EqualTo(20f), "A solid prop still provides cover even if it has Health.");
            Assert.That(Current(oldWaveEnemy), Is.EqualTo(20f), "The live room roster, not hierarchy alone, owns the wave.");
        }

        [Test]
        public void AnAftershockFromThePriorWaveCannotDamageReinforcements()
        {
            Component room = Room();
            var player = Player();
            var source = Enemy(room, Vector3.zero);
            var arriving = Enemy(room, Vector3.right * .72f);
            SetRoster(room, source);

            Hit(player, source);
            Call(player, "TickExpansionHits", .26f);
            SetProperty(room, "ChallengeWave", 2);
            SetRoster(room, arriving);
            Physics.SyncTransforms();
            Call(player, "TickExpansionHits", .15f);

            Assert.That(Current(arriving), Is.EqualTo(20f));
            Assert.That(Current(source), Is.EqualTo(20f), "Synthetic original hit did not directly apply HP damage.");
        }

        [Test]
        public void WeakerVortexSlowCannotExtendTheDirectDeadChannelSlow()
        {
            var enemy = Enemy(Room(), Vector3.zero);
            SetField(enemy, "activated", true);
            Property(enemy, "CurrentState").SetValue(enemy, Enum.Parse(Property(enemy, "CurrentState").PropertyType, "Chase"));
            Call(enemy, "ApplyExpansionDisruption", .63f, 1.15f, false);
            Call(enemy, "ApplyExpansionDisruption", .78f, .44f, true);
            Assert.That((float)Get(enemy, "ExpansionImpactClock"), Is.EqualTo(.63f).Within(.000001f));
            SetField(enemy, "directDisruptionUntil", Time.time - .01f);
            Assert.That((float)Get(enemy, "ExpansionImpactClock"), Is.EqualTo(.78f).Within(.000001f));

            Property(enemy, "CurrentState").SetValue(enemy, Enum.Parse(Property(enemy, "CurrentState").PropertyType, "Attack"));
            Assert.That((float)Get(enemy, "ExpansionImpactClock"), Is.EqualTo(1f));
            Property(enemy, "CurrentState").SetValue(enemy, Enum.Parse(Property(enemy, "CurrentState").PropertyType, "Chase"));
            Call(enemy, "ClearExpansionDisruption");
            Assert.That((bool)Get(enemy, "HasExpansionDisruption"), Is.False);
        }

        private Component Player()
        {
            var actor = Place("Adam", garden.transform, Vector3.back * 3f);
            var player = actor.AddComponent(Game("Combat.PlayerCombat"));
            Call(player, "EquipItem", "aftershock");
            Call(player, "SetControlEnabled", true);
            Call(player, "SetRoomBattle", true);
            return player;
        }

        private Component Room()
        {
            garden = new GameObject("Expansion hit polish fixture");
            garden.transform.position = new Vector3(810f, 0f, 810f);
            var roomObject = Place("Room", garden.transform, Vector3.zero);
            roomObject.SetActive(false);
            var room = roomObject.AddComponent(Game("Childhood.Stage02Room"));
            SetRoster(room);
            SetField(room, "doors", Array.CreateInstance(Game("Environment.RoomDoor"), 0));
            roomObject.SetActive(true);
            SetProperty(room, "State", Enum.Parse(Property(room, "State").PropertyType, "Active"));
            SetProperty(room, "ChallengeWave", 1);
            return room;
        }

        private Component Enemy(Component room, Vector3 position, bool withCollider = true)
        {
            var obj = Place("Enemy", room.transform, position);
            var enemy = obj.AddComponent(Game("Enemies.Stage02Enemy"));
            var health = (Component)Get(enemy, "EnemyHealth");
            Call(health, "Configure", 20f, 0f);
            if (!withCollider)
                foreach (var collider in obj.GetComponentsInChildren<Collider>())
                    collider.enabled = false;
            return enemy;
        }

        private static void SetRoster(Component room, params Component[] included)
        {
            var roster = Array.CreateInstance(Game("Enemies.Stage02Enemy"), included.Length);
            for (int i = 0; i < included.Length; i++)
                roster.SetValue(included[i], i);
            SetField(room, "enemies", roster);
        }

        private static void Hit(Component player, Component target) =>
            Call(player, "OnExpansionHit", Get(target, "EnemyHealth"), target.transform.position, 6f, 2f);
        private static float Current(Component enemy) => (float)Get(Get(enemy, "EnemyHealth"), "Current");

        private static GameObject Place(string name, Transform parent, Vector3 local)
        {
            var at = new GameObject(name);
            at.transform.SetParent(parent, false);
            at.transform.localPosition = local;
            return at;
        }

        private static Type Game(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static PropertyInfo Property(object target, string name) => target.GetType().GetProperty(name, Members);
        private static object Get(object target, string name) => Property(target, name).GetValue(target);
        private static void SetProperty(object target, string name, object value) => Property(target, name).SetValue(target, value);
        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Members).SetValue(target, value);
        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
    }
}
#endif
