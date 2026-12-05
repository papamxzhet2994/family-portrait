#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class EnemyOverhaulTests
    {
        private static readonly string[] Names = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
        private const string Prefabs = "Assets/_Game/Prefabs/Characters/Stage02/";
        private const string Config = "Assets/_Game/Settings/Childhood I Floor.asset";
        private readonly List<GameObject> fixtures = new();

        [UnityTearDown]
        public IEnumerator RemoveFixtures()
        {
            foreach (GameObject fixture in fixtures)
                if (fixture != null)
                    Object.Destroy(fixture);
            fixtures.Clear();
            yield return null;
        }

        [Test]
        public void SeededEncountersUseAllRolesWithinTheirRoomBudget()
        {
            Type enemyType = GameType("Enemies.Stage02Enemy");
            Type encounter = GameType("Floors.EnemyEncounter");
            MethodInfo selection = encounter.GetMethod("Select", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo anchors = encounter.GetMethod("SelectAnchors", BindingFlags.Static | BindingFlags.NonPublic);
            var roster = Array.CreateInstance(enemyType, Names.Length);
            for (int i = 0; i < Names.Length; i++)
                roster.SetValue(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + Names[i] + ".prefab")
                    .GetComponent(enemyType), i);
            var seen = new HashSet<string>();
            var pairings = new HashSet<string>();
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(Config);
            for (int seed = 1; seed <= 128; seed++)
            {
                var layout = FloorGenerator.Generate(config, seed);
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    Component[] picked = (Component[])selection.Invoke(null, new object[] { room, roster });
                    string[] kinds = picked.Select(actor => Property(actor, "EnemyType").ToString()).ToArray();
                    Assert.That(kinds.Length, Is.InRange(1, room.Depth <= 2 ? 1 : 2));
                    Assert.That(kinds, Is.Unique);
                    if (room.Depth == 1)
                        CollectionAssert.AreEqual(new[] { "Whisper" }, kinds);
                    bool crowded = room.Template.Identifier.StartsWith("hall-", StringComparison.Ordinal) ||
                        room.Template.Identifier.StartsWith("storage-", StringComparison.Ordinal) ||
                        room.Template.Identifier == "wardrobes";
                    int load = kinds.Sum(kind => kind == "Whisper" ? 1 : kind == "Mockery" ? 3 : 2);
                    Assert.That(load, Is.LessThanOrEqualTo(Mathf.Clamp(2 + room.Template.Difficulty, 2, crowded ? 3 : 4)));
                    Assert.That(kinds.Count(kind => kind == "Watcher" || kind == "Mockery"), Is.LessThanOrEqualTo(1));
                    seen.UnionWith(kinds);
                    if (kinds.Length == 2)
                    {
                        pairings.Add(string.Join(" + ", kinds));
                        AssertAnchors(room, anchors);
                    }
                }
            }
            CollectionAssert.AreEquivalent(Names, seen);
            Assert.That(pairings.Count, Is.GreaterThanOrEqualTo(8));
        }

        private static void AssertAnchors(FloorRoom room, MethodInfo planner)
        {
            var spawns = room.Template.EnemySpawns;
            for (int i = 0; i < 4; i++)
            {
                Vector3 origin = room.Template.EntryPoints[i];
                origin.y = 0f;
                var args = new object[] { room, i, 2 };
                var pair = (Vector2Int)planner.Invoke(null, args);
                Assert.That(pair, Is.EqualTo(planner.Invoke(null, args)));
                Assert.That(pair.x, Is.InRange(0, spawns.Length - 1));
                Assert.That(pair.y, Is.InRange(0, spawns.Length - 1));
                Assert.That(pair.x, Is.Not.EqualTo(pair.y));
                float leadDistance = (spawns[pair.x] - origin).sqrMagnitude;
                foreach (Vector3 spawn in spawns)
                    Assert.That(leadDistance, Is.LessThanOrEqualTo((spawn - origin).sqrMagnitude + .001f));
                Vector3 sideways = Vector3.Cross(Vector3.up, origin.normalized);
                Vector3 spread = spawns[pair.y] - spawns[pair.x];
                Assert.That(Mathf.Abs(Vector3.Dot(spread, sideways)), Is.GreaterThan(2f));
            }
        }

        [UnityTest]
        public IEnumerator EachCreatureTelegraphsRecoversAndDisappearsAfterDeath()
        {
            Vector3 origin = new(420f, 0f, 420f);
            var area = new GameObject("Creature test area");
            fixtures.Add(area);
            area.transform.position = origin;
            var ground = new GameObject("Ground", typeof(BoxCollider));
            ground.transform.SetParent(area.transform, false);
            ground.transform.localPosition = Vector3.down * .3f;
            ground.GetComponent<BoxCollider>().size = new Vector3(30f, .6f, 30f);
            Type poolType = GameType("Combat.ProjectilePool");
            var poolObject = new GameObject("Creature test shots");
            poolObject.transform.SetParent(area.transform, false);
            Component pool = poolObject.AddComponent(poolType);
            var attackEffects = poolObject.transform.Find("Enemy attack effects").GetComponent<MeshRenderer>();
            var target = new GameObject("Test target", typeof(CharacterController));
            target.transform.SetParent(area.transform, false);
            var capsule = target.GetComponent<CharacterController>();
            capsule.center = new Vector3(0f, .825f, 0f);
            capsule.height = 1.65f;
            capsule.radius = .28f;
            Component targetHealth = target.AddComponent(GameType("Combat.Health"));
            Call(targetHealth, "Configure", 100f, 0f);
            Type enemyType = GameType("Enemies.Stage02Enemy");
            Type shotType = GameType("Combat.CombatProjectile");

            foreach (string name in Names)
            {
                bool shooter = name is "Watcher" or "Mockery";
                target.transform.localPosition = Vector3.forward * (shooter ? 4.1f : name == "Crawler" ? 1.67f : 1.81f);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
                Assert.That(asset, Is.Not.Null, name);
                GameObject actor = Object.Instantiate(asset, area.transform);
                actor.transform.localPosition = Vector3.up * .03f;
                var legacy = actor.GetComponentInChildren<Animation>(true);
                Assert.That(legacy, Is.Not.Null, name);
                foreach (string clip in new[] { "Spawn", "Idle", "Chase", "Reposition", "Telegraph", "Attack", "Recovery", "Hurt", "Death" })
                    Assert.That(legacy.GetClip(clip), Is.Not.Null, name + " " + clip);
                if (name == "Tantrum")
                    Assert.That(legacy.GetClip("Frenzy"), Is.Not.Null, name);
                Component enemy = actor.GetComponent(enemyType);
                Physics.SyncTransforms();
                float targetBefore = (float)Property(targetHealth, "Current");
                Call(enemy, "ConfigurePreview", target.transform, pool);
                Assert.That(Phase(enemy), Is.EqualTo("Spawn"), name);
                yield return WaitFor(() => Phase(enemy) == "Telegraph", name + " warning");
                Assert.That(actor.transform.Find("Attack cue").GetComponent<MeshRenderer>().enabled, Is.True, name);
                float warningBegan = Time.time;
                Vector3 warningStart = actor.transform.position;
                Assert.That(poolObject.GetComponentsInChildren(shotType).Length, Is.Zero, name);
                Vector3 firstAim = Vector3.zero;
                if (name is "Toy" or "Watcher")
                {
                    yield return WaitFor(() => Field<bool>(enemy, "aimLocked"), name + " commitment");
                    firstAim = Field<Vector3>(enemy, "lockedAim");
                    float tangent = Mathf.Abs(Vector3.Dot(actor.transform.position - warningStart,
                        Vector3.Cross(Vector3.up, firstAim)));
                    Assert.That(tangent, Is.GreaterThan(name == "Toy" ? .26f : .16f), name + " windup sidestep");
                    if (name == "Watcher")
                    {
                        target.transform.position += Vector3.right * 1.3f;
                        yield return new WaitForSeconds(.14f);
                        Assert.That(Phase(enemy), Is.EqualTo("Telegraph"));
                        Assert.That(Vector3.Angle(firstAim, Field<Vector3>(enemy, "lockedAim")), Is.LessThan(.05f));
                    }
                }
                yield return WaitFor(() => Phase(enemy) == "Attack", name + " attack");
                Assert.That(Time.time - warningBegan, Is.GreaterThan(.54f), name);
                if (shooter)
                    Assert.That(poolObject.GetComponentsInChildren(shotType).Length, Is.EqualTo(name == "Watcher" ? 1 : 5), name);
                yield return WaitFor(() => Phase(enemy) == "Recovery", name + " recovery");
                if (!shooter)
                    Assert.That((float)Property(targetHealth, "Current"), Is.EqualTo(targetBefore - 1f), name + " melee damage");
                if (name == "Toy")
                    yield return WaitFor(() => attackEffects.enabled, name + " landing burst");

                if (name == "Watcher")
                {
                    Vector3 releasePoint = actor.transform.position;
                    yield return WaitFor(() => Phase(enemy) == "Reposition", name + " retreat");
                    yield return WaitFor(() => Phase(enemy) == "Telegraph", name + " re-aim");
                    Assert.That(Vector3.Distance(releasePoint, actor.transform.position), Is.GreaterThan(.85f));
                    Vector3 secondPosition = actor.transform.position +
                        Quaternion.AngleAxis(34f, Vector3.up) * firstAim * 4.4f;
                    secondPosition.y = target.transform.position.y;
                    target.transform.position = secondPosition;
                    yield return WaitFor(() => Field<bool>(enemy, "aimLocked"), name + " second commitment");
                    Assert.That(Vector3.Angle(firstAim, Field<Vector3>(enemy, "lockedAim")), Is.GreaterThan(16f));
                }
                else if (name == "Mockery")
                {
                    Call(pool, "Clear", true);
                    yield return WaitFor(() => Phase(enemy) == "Telegraph", name + " warning for staggered volley");
                    yield return WaitFor(() => Phase(enemy) == "Attack", name + " second attack");
                    float firstBeat = Time.time;
                    Assert.That(poolObject.GetComponentsInChildren(shotType).Length, Is.EqualTo(3));
                    yield return WaitFor(() => poolObject.GetComponentsInChildren(shotType).Length == 5,
                        name + " followup volley");
                    Assert.That(Time.time - firstBeat, Is.InRange(.20f, .43f));
                }

                Component health = (Component)Property(enemy, "EnemyHealth");
                if (name == "Tantrum")
                {
                    Call(health, "ApplyDamage", 8f, Vector3.zero, target);
                    yield return WaitFor(() => Phase(enemy) == "Frenzy", name + " phase change");
                    Assert.That(Phase(enemy), Is.EqualTo("Frenzy"));
                    yield return new WaitForSeconds(.10f);
                }
                Call(health, "ApplyDamage", 1000f, Vector3.forward, target);
                Assert.That(Phase(enemy), Is.EqualTo("Death"), name);
                Assert.That(actor.activeSelf, Is.True, name + " death animation");
                Assert.That(actor.GetComponent<CharacterController>().enabled, Is.False, name);
                yield return WaitFor(() => !actor.activeSelf, name + " disappearance");
                Call(pool, "Clear", true);
                Object.Destroy(actor);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AttackEffectPoolKeepsOtherOwnersAndRespectsReducedEffects()
        {
            const string reducedKey = "FamilyPortrait.ReducedFlashes";
            bool hadSetting = PlayerPrefs.HasKey(reducedKey);
            int priorSetting = PlayerPrefs.GetInt(reducedKey);
            var area = new GameObject("Attack effects test");
            fixtures.Add(area);
            var pool = area.AddComponent(GameType("Combat.ProjectilePool"));
            var renderer = area.transform.Find("Enemy attack effects").GetComponent<MeshRenderer>();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var effects = renderer.GetComponent(GameType("Combat.EnemyAttackEffects"));
            var play = effects.GetType().GetMethod("Play", BindingFlags.Instance | BindingFlags.NonPublic);
            object slam = Enum.Parse(GameType("Combat.EnemyAttackFx"), "BossSlam");
            var first = new GameObject("First attack owner");
            first.transform.SetParent(area.transform, false);
            var second = new GameObject("Second attack owner");
            second.transform.SetParent(area.transform, false);
            try
            {
                PlayerPrefs.SetInt(reducedKey, 0);
                play.Invoke(effects, new object[] { slam, first, Vector3.zero, Vector3.forward, 1f });
                yield return WaitFor(() => renderer.enabled, "First impact mesh");
                int fullVertices = mesh.vertexCount;
                float fullInk = mesh.colors.Max(color => color.a);

                PlayerPrefs.SetInt(reducedKey, 1);
                play.Invoke(effects, new object[] { slam, second, Vector3.right * 5f, Vector3.forward, 1f });
                Call(pool, "ClearHostile", first);
                yield return WaitFor(() => renderer.enabled, "Other source survives the clear");
                Assert.That(mesh.bounds.min.x, Is.GreaterThan(3f));
                Assert.That(mesh.vertexCount, Is.LessThan(fullVertices));
                Assert.That(mesh.colors.Max(color => color.a), Is.LessThan(fullInk * .83f));

                Call(pool, "Clear", true);
                Assert.That(renderer.enabled, Is.False, "Leaving the room clears the visual tails immediately.");
            }
            finally
            {
                if (hadSetting)
                    PlayerPrefs.SetInt(reducedKey, priorSetting);
                else
                    PlayerPrefs.DeleteKey(reducedKey);
            }
        }

        [Test]
        public void CrawlerLeadIsBoundedAndFrenziedTantrumAlternatesPace()
        {
            Type enemy = GameType("Enemies.Stage02Enemy");
            Type tactics = GameType("Enemies.EnemyTactics");
            Type kind = enemy.GetNestedType("Archetype");
            object crawler = System.Enum.Parse(kind, "Crawler");
            object tantrum = System.Enum.Parse(kind, "Tantrum");
            var aim = tactics.GetMethod("Aim", BindingFlags.Static | BindingFlags.NonPublic);
            Vector3 direct = (Vector3)aim.Invoke(null, new[] { crawler, Vector3.forward * 2f, Vector3.zero, Vector3.forward });
            Vector3 lead = (Vector3)aim.Invoke(null, new[] { crawler, Vector3.forward * 2f, Vector3.right * 4f, Vector3.forward });
            Assert.That(direct, Is.EqualTo(Vector3.forward));
            Assert.That(Vector3.Angle(direct, lead), Is.InRange(12f, 20f));
            Assert.That(lead.x, Is.Positive);

            var pace = tactics.GetMethod("Pace", BindingFlags.Static | BindingFlags.NonPublic);
            float slow = (float)pace.Invoke(null, new[] { tantrum, 0f, false, true });
            float leap = (float)pace.Invoke(null, new[] { tantrum, .19f, false, true });
            Assert.That(slow, Is.LessThan(.5f));
            Assert.That(leap, Is.GreaterThan(1.3f));
            Assert.That(pace.Invoke(null, new[] { tantrum, .19f, false, false }), Is.EqualTo(1f));
        }

        private static IEnumerator WaitFor(Func<bool> ready, string step)
        {
            float until = Time.realtimeSinceStartup + 6f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True, step);
        }

        private static string Phase(Component actor) => Property(actor, "CurrentState").ToString();
        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Property(Component target, string name) => target.GetType().GetProperty(name).GetValue(target);
        private static T Field<T>(Component target, string name) =>
            (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static object Call(Component target, string name, params object[] args) =>
            target.GetType().GetMethod(name).Invoke(target, args);
    }
}
#endif
