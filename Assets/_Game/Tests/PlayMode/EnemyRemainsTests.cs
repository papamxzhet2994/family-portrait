using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class EnemyRemainsTests
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private static Type Enemy(string name) =>
            Type.GetType("FamilyPortrait.Enemies." + name + ", Assembly-CSharp", true);
        private static Type Archetype => Enemy("Stage02Enemy").GetNestedType("Archetype");
        private static Type Settings => Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
        private static object Kind(string name) => Enum.Parse(Archetype, name);

        [TestCase("Whisper", "Blood")]
        [TestCase("SplitterWhelp", "Blood")]
        [TestCase("Popper", "Blood")]
        [TestCase("Fly", "Insect")]
        [TestCase("Spitter", "Wet")]
        [TestCase("Dustling", "Dust")]
        [TestCase("WindUp", "Metal")]
        [TestCase("SeamScrap", "Cloth")]
        [TestCase("Viewfinder", "Glass")]
        public void ResidueMatchesEnemy(string actor, string residue)
        {
            var method = Enemy("EnemyDeathBurst").GetMethod("ResidueFor", Flags);
            Assert.That(method.Invoke(null, new[] { Kind(actor) }).ToString(), Is.EqualTo(residue));
        }

        [UnityTest]
        public IEnumerator RoomOwnsNonInteractiveRemainsAndSettlesThemOnEarlyExit()
        {
            var room = new GameObject("Residue test room");
            var actor = new GameObject("Defeated enemy", typeof(CharacterController));
            actor.transform.SetParent(room.transform, false);
            var effects = Settings.GetProperty("EffectsIntensity", Flags);
            float old = (float)effects.GetValue(null);
            var type = Enemy("EnemyDeathBurst");
            try
            {
                effects.SetValue(null, 1f);
                var controller = actor.GetComponent<CharacterController>();
                var body = Activator.CreateInstance(Enemy("EnemyBody"), Flags, null,
                    new object[] { controller, (LayerMask)0 }, null);
                actor.transform.position = new Vector3(3, 0, 4);
                type.GetMethod("Spawn", Flags).Invoke(null, new[] { (object)actor.transform, Kind("Splitter"),
                    body, Vector3.right, false });
                actor.SetActive(false);
                var host = room.transform.Find("Bloodstain");
                Assert.That(host, Is.Not.Null);
                Assert.That(host.GetComponent<Collider>(), Is.Null);
                Assert.That(host.GetComponent<Rigidbody>(), Is.Null);
                var mesh = host.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount, Is.InRange(30, 1800));
                Assert.That(host.position.y, Is.EqualTo(.068f).Within(.0001f));
                Assert.That(host.gameObject.activeInHierarchy, Is.True);
                yield return null;
                room.SetActive(false);
                room.SetActive(true);
                Assert.That(((Behaviour)host.GetComponent(type)).enabled, Is.False);
                Assert.That(host.gameObject.activeInHierarchy, Is.True);
                Assert.That(mesh.vertexCount, Is.InRange(30, 1800));
                effects.SetValue(null, 0f);
                int children = room.transform.childCount;
                type.GetMethod("Spawn", Flags).Invoke(null, new[] { (object)actor.transform, Kind("Popper"),
                    body, Vector3.zero, true });
                Assert.That(room.transform.childCount, Is.EqualTo(children));
            }
            finally
            {
                effects.SetValue(null, old);
                UnityEngine.Object.Destroy(room);
            }
            yield return null;
        }
    }
}
