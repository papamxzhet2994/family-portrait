using System;
using System.Collections;
using System.Reflection;
using System.Linq;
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
        public IEnumerator LethalHitHidesImportedSkinAndSpawnsRemainsInSameCall()
        {
            var room = new GameObject("Immediate rupture test");
            var target = new GameObject("Adam");
            target.transform.SetParent(room.transform);
            target.transform.position = new Vector3(80,0,85);
            var effects = Settings.GetProperty("EffectsIntensity", Flags);
            float old = (float)effects.GetValue(null);
            try
            {
                effects.SetValue(null,1f);
                foreach (string name in new[] {"Mite","WindUp","Spitter","Splitter"})
                {
                    var prefab = Resources.Load<GameObject>("ChildhoodIMinor/Actors/"+name);
                    Assert.That(prefab, Is.Not.Null, name);
                    var actor = UnityEngine.Object.Instantiate(prefab, target.transform.position+Vector3.right*4,
                        Quaternion.identity, room.transform);
                    var enemy = actor.GetComponent(Enemy("Stage02Enemy"));
                    Enemy("Stage02Enemy").GetMethod("Activate", Flags).Invoke(enemy,new object[]{target.transform});
                    var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
                    Assert.That(skin.forceRenderingOff, Is.False, name);
                    int before=room.GetComponentsInChildren<MonoBehaviour>().Count(x=>x.GetType()==Enemy("EnemyDeathBurst"));
                    var health=actor.GetComponent(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp",true));
                    Assert.That(health.GetType().GetMethod("ApplyDamage",Flags).Invoke(health,
                        new object[]{10000f,Vector3.right,target}),Is.True,name);
                    // No yield between damage and assertions: a fall animation cannot play.
                    Assert.That(skin.forceRenderingOff, Is.True, name);
                    Assert.That(actor.GetComponent<CharacterController>().enabled, Is.False, name);
                    Assert.That(room.GetComponentsInChildren<MonoBehaviour>().Count(x=>x.GetType()==Enemy("EnemyDeathBurst")),
                        Is.EqualTo(before+1),name);
                    var remain=room.GetComponentsInChildren<MonoBehaviour>().Last(x=>x.GetType()==Enemy("EnemyDeathBurst"));
                    Assert.That(remain.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.GreaterThan(250));
                    UnityEngine.Object.Destroy(actor);
                    yield return null;
                }
            }
            finally
            {
                effects.SetValue(null,old);
                UnityEngine.Object.Destroy(room);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AllResiduesSettleInOneMeshWithoutConsumingGameplayRandom()
        {
            var room = new GameObject("Residue samples");
            var actor = new GameObject("Defeated enemy", typeof(CharacterController));
            actor.transform.SetParent(room.transform, false);
            var effects = Settings.GetProperty("EffectsIntensity", Flags);
            float old = (float)effects.GetValue(null);
            var type = Enemy("EnemyDeathBurst");
            var spawn = type.GetMethod("Spawn", Flags);
            try
            {
                var controller = actor.GetComponent<CharacterController>();
                controller.center = Vector3.up;
                var body = Activator.CreateInstance(Enemy("EnemyBody"), Flags, null,
                    new object[] { controller, (LayerMask)0 }, null);
                foreach (string name in new[] { "Whisper", "Mite", "Spitter", "Toy", "Watcher", "Puppet", "Dustling" })
                {
                    int previousCount = int.MaxValue;
                    foreach (float intensity in new[] { 1f, .35f })
                    {
                        effects.SetValue(null, intensity);
                        int before = room.transform.childCount;
                        var state = UnityEngine.Random.state;
                        spawn.Invoke(null, new object[] { actor.transform, Kind(name), body, Vector3.right, false });
                        Assert.That(UnityEngine.Random.state, Is.EqualTo(state), name);
                        Assert.That(room.transform.childCount, Is.EqualTo(before + 1), name);
                        var host = room.transform.GetChild(before);
                        var burst = host.GetComponent(type);
                        var coverage = type.GetMethod("Coverage", Flags);
                        float Wetness(Vector3 offset) =>
                            (float)coverage.Invoke(burst, new object[] { host.position + offset });
                        bool liquid = name is "Whisper" or "Mite" or "Spitter";
                        Assert.That(Wetness(Vector3.zero) > 0f, Is.EqualTo(liquid), name);
                        Assert.That(Wetness(Vector3.right * 2f), Is.Zero, name);
                        var filter = host.GetComponent<MeshFilter>();
                        var mesh = filter.sharedMesh;
                        Assert.That(mesh.vertexCount, Is.InRange(30, 5000), name);
                        room.SetActive(false);
                        room.SetActive(true);
                        Assert.That(((Behaviour)host.GetComponent(type)).enabled, Is.False, name);
                        Assert.That(filter.sharedMesh, Is.SameAs(mesh), name);
                        Assert.That(mesh.subMeshCount, Is.EqualTo(1), name);
                        Assert.That(mesh.vertexCount, Is.InRange(30, 5000), name);
                        Assert.That(mesh.vertexCount, Is.LessThan(previousCount), name);
                        Assert.That(mesh.bounds.min.y, Is.GreaterThanOrEqualTo(-.001f), name);
                        Assert.That(mesh.bounds.max.y, Is.LessThan(.7f), name);
                        previousCount = mesh.vertexCount;
                    }
                }
            }
            finally
            {
                effects.SetValue(null, old);
                UnityEngine.Object.Destroy(room);
            }
            yield return null;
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
                Assert.That(mesh.vertexCount, Is.InRange(30, 5000));
                Assert.That(host.position.y, Is.EqualTo(.068f).Within(.0001f));
                Assert.That(host.gameObject.activeInHierarchy, Is.True);
                yield return null;
                room.SetActive(false);
                room.SetActive(true);
                Assert.That(((Behaviour)host.GetComponent(type)).enabled, Is.False);
                Assert.That(host.gameObject.activeInHierarchy, Is.True);
                Assert.That(mesh.vertexCount, Is.InRange(30, 5000));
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
