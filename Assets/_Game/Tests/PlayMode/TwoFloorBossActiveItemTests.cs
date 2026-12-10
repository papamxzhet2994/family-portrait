#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class TwoFloorBossActiveItemTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject arena;

        [UnityTearDown]
        public IEnumerator RemoveArena()
        {
            if (arena != null)
                UnityEngine.Object.Destroy(arena);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PanicAndSpeakerHitTriggerBossButNotNearbySceneryOrAdam()
        {
            arena = new GameObject("Active item trigger target test");
            arena.transform.position = new Vector3(700f, 0f, 700f);
            arena.SetActive(false);
            var room = arena.AddComponent(Game("Childhood.Stage02Room"));
            Set(room, "enemies", Array.CreateInstance(Game("Enemies.Stage02Enemy"), 0));
            arena.SetActive(true);
            var boss = Place("Puppet Master", Vector3.forward * 3f).AddComponent(Game("Childhood.Stage04BossEncounter"));
            var hero = Place("Adam", Vector3.right * 2f).AddComponent(Game("Combat.PlayerCombat"));
            var pool = Place("Projectile pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            var speaker = Place("Speaker", Vector3.zero);
            var prop = Place("Unrelated trigger with health", Vector3.right * .4f);
            var propHealth = prop.AddComponent(Game("Combat.Health"));
            prop.AddComponent<SphereCollider>().isTrigger = true;

            var health = Get<Component>(boss, "Health");
            var hurtbox = health.GetComponent<CapsuleCollider>();
            Assert.That(hurtbox.isTrigger, Is.True);
            hurtbox.enabled = true;
            health.GetType().GetProperty("DamageEnabled", Members).SetValue(health, true);
            var duplicate = health.gameObject.AddComponent<SphereCollider>();
            duplicate.radius = .5f;
            duplicate.isTrigger = true;
            Physics.SyncTransforms();

            float before = Get<float>(health, "Current");
            var heroHealth = Get<Component>(hero, "Health");
            float heroBefore = Get<float>(heroHealth, "Current");
            float propBefore = Get<float>(propHealth, "Current");
            Call(hero, "PanicDamage", room, speaker.transform.position, 6f, 4f);
            Assert.That(Get<float>(health, "Current"), Is.EqualTo(before - 4f),
                "One boss hit even if the overlap returns two of its trigger colliders.");
            Assert.That(Get<float>(heroHealth, "Current"), Is.EqualTo(heroBefore));
            Assert.That(Get<float>(propHealth, "Current"), Is.EqualTo(propBefore));

            Set(hero, "projectilePool", pool);
            Set(hero, "speakerActor", speaker);
            Set(hero, "speakerUntil", Time.time + 2f);
            Set(hero, "speakerNext", Time.time + 2f);
            Set(hero, "speakerRadius", 6f);
            Set(hero, "speakerPower", .5f);
            Call(hero, "FireSpeaker");
            Assert.That(pool.GetComponentsInChildren(Game("Combat.CombatProjectile"), false).Length,
                Is.EqualTo(1), "The speaker should acquire the trigger-only boss, not the nearer prop.");
            float until = Time.realtimeSinceStartup + 2f;
            while (Get<float>(health, "Current") >= before - 4f && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(Get<float>(health, "Current"), Is.LessThan(before - 4f));
            Assert.That(Get<float>(propHealth, "Current"), Is.EqualTo(propBefore));
        }

        private GameObject Place(string name, Vector3 local)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(arena.transform, false);
            obj.transform.localPosition = local;
            return obj;
        }

        private static Type Game(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static T Get<T>(Component subject, string name) =>
            (T)subject.GetType().GetProperty(name, Members).GetValue(subject);
        private static void Set(Component subject, string name, object value) =>
            subject.GetType().GetField(name, Members).SetValue(subject, value);
        private static void Call(Component subject, string name, params object[] args) =>
            subject.GetType().GetMethod(name, Members).Invoke(subject, args);
    }
}
#endif
