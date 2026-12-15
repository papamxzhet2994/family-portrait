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
    public sealed class ChildhoodEnemyCrowdPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type Enemy = Game("Enemies.Stage02Enemy");
        private static readonly Type Health = Game("Combat.Health");
        private static readonly Type Space = Game("Floors.FloorSession").GetNestedType("EncounterSpace", Members);
        private const string First = "Assets/_Game/Prefabs/Characters/Stage02/";
        private const string Second = "Assets/_Game/Floors/ChildhoodII/EnemyActors/";
        private GameObject world;

        [TearDown]
        public void Clear()
        {
            if (world != null) Object.DestroyImmediate(world);
        }

        [UnityTest]
        public IEnumerator ExistingRoomGeometryHandlesOneThreeFiveAndTenLiveEnemies()
        {
            foreach (var sample in new[] { (false, 41, 1), (true, 23, 3), (false, 63, 5), (true, 97, 10), (true, 125, 12) })
            {
                var configuration = sample.Item1 ? Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor") :
                    AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
                var layout = FloorGenerator.Generate(configuration, sample.Item2, null, FloorModifier.None, true);
                world = new GameObject("Authored enemy crowd fixture");
                // Pick the first generated room with enough legal separated positions for this
                // stress size. Real invasions still use at most six simultaneous actors.
                FloorRoom chosen = null;
                object space = null;
                Vector3 goal = default;
                List<Vector3> marked = null;
                foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat)
                    .OrderByDescending(r => r.Template.RoomSize.x * r.Template.RoomSize.y).ThenBy(r => r.Id))
                {
                    var holder = new GameObject("Room");
                    holder.transform.SetParent(world.transform, false);
                    Object.Instantiate(room.Template.Environment, holder.transform);
                    var candidate = Space.GetConstructors(Members)[0].Invoke(new object[]
                        { holder.transform, room, room.Template.RoomSize, room.Template.EntryPoints.ToArray(), true });
                    var points = Cells(candidate);
                    foreach (var at in points.OrderBy(a => a.sqrMagnitude).Take(65))
                    {
                        var spots = new List<Vector3>();
                        foreach (var pt in points.Where(v => Flat(v - at).magnitude is >= 2.45f and <= 6.85f)
                            .OrderBy(v => Mathf.Abs(Flat(v - at).magnitude - 3.9f)))
                        {
                            if (spots.All(other => Flat(other - pt).sqrMagnitude >= 1.05f * 1.05f))
                                spots.Add(pt);
                            if (spots.Count == sample.Item3)
                                break;
                        }
                        if (spots.Count < sample.Item3)
                            continue;
                        chosen = room;
                        goal = at;
                        marked = spots;
                        space = candidate;
                        break;
                    }
                    if (chosen != null) break;
                    Object.DestroyImmediate(holder);
                }
                Assert.That(chosen, Is.Not.Null, "Generated catalog must offer a room for the stress fixture.");

                var hero = new GameObject("Stationary test target");
                hero.transform.SetParent(world.transform);
                hero.transform.position = goal;
                var heroCapsule = hero.AddComponent<CharacterController>();
                heroCapsule.height = 1.5f;
                heroCapsule.radius = .34f;
                heroCapsule.center = Vector3.up * .75f;
                var health = hero.AddComponent(Health);
                Invoke(health, "Configure", 50f, 0f);

                var typed = Array.CreateInstance(Enemy, marked.Count);
                var actors = new Component[marked.Count];
                string[] archetypes = sample.Item1 ? new[] { "Puppet", "BrokenDoll", "Grudge" } : new[] { "Whisper", "Crawler", "Toy" };
                var route = (Func<Vector3, Vector3, Vector3>)Delegate.CreateDelegate(
                    typeof(Func<Vector3, Vector3, Vector3>), space, Space.GetMethod("NextPursuitDirection", Members));
                for (int i = 0; i < actors.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                        (sample.Item1 ? Second : First) + archetypes[i % archetypes.Length] + ".prefab");
                    Assert.That(prefab, Is.Not.Null);
                    var actor = Object.Instantiate(prefab, marked[i], Quaternion.identity, world.transform).GetComponent(Enemy);
                    typed.SetValue(actor, i);
                    actors[i] = actor;
                }
                Physics.SyncTransforms();
                bool mayAttack = false;
                for (int i = 0; i < actors.Length; i++)
                {
                    Invoke(actors[i], "SetCrowdContext", typed, i, chosen.ContentSeed, route, (Func<bool>)(() => mayAttack));
                    Invoke(actors[i], "Activate", hero.transform);
                }

                float start = Time.time, longestOverlap = 0f, overlap = 0f;
                float initial = marked.Average(v => Flat(v - goal).magnitude);
                float bestMean = initial;
                while (Time.time < start + 3.6f)
                {
                    float mean = actors.Average(e => Flat(e.transform.position - goal).magnitude);
                    bestMean = Mathf.Min(bestMean, mean);
                    bool squeezed = false;
                    for (int a = 0; a < actors.Length; a++)
                    for (int b = a + 1; b < actors.Length; b++)
                        squeezed |= Flat(actors[a].transform.position - actors[b].transform.position).sqrMagnitude < .32f * .32f;
                    overlap = squeezed ? overlap + Time.deltaTime : 0f;
                    longestOverlap = Mathf.Max(longestOverlap, overlap);
                    yield return null;
                }
                Assert.That(bestMean, Is.LessThan(initial - .38f), $"{chosen.Template.Identifier}: group should advance");
                Assert.That(longestOverlap, Is.LessThan(.33f), $"{chosen.Template.Identifier}: bodies must not stay merged");
                Assert.That(Prop<float>(health, "Current"), Is.EqualTo(50f), "Bumping into a body is not an attack.");
                Assert.That(actors.All(e => Prop<object>(e, "CurrentState").ToString() is not ("Attack" or "Telegraph")), Is.True);

                var struck = actors[0];
                // Apply the push at a legal open spawn. A blocked capsule should not
                // have to move through a wall to pass the knockback test.
                struck.transform.position = marked[0];
                Physics.SyncTransforms();
                var body = Enemy.GetField("body", Members).GetValue(struck);
                var direction = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }
                    .First(v => (float)Invoke(body, "DashClearance", v, .65f) >= .64f);
                var before = struck.transform.position;
                var enemyHealth = (Component)Prop<object>(struck, "EnemyHealth");
                Invoke(enemyHealth, "ApplyDamage", 5f, direction * 3f, hero);
                Assert.That((Vector3)body.GetType().GetField("push", Members).GetValue(body), Is.EqualTo(direction * 3f));
                yield return new WaitForSeconds(.13f);
                Assert.That(Prop<float>(enemyHealth, "Current"), Is.LessThan(Prop<float>(enemyHealth, "Max")));
                Assert.That(Vector3.Dot(Flat(struck.transform.position - before), direction), Is.GreaterThan(.02f));

                TestContext.WriteLine($"Authored {chosen.Template.Identifier}, seed {sample.Item2}, {actors.Length} live foes; " +
                    $"mean radius {initial:F2} -> {bestMean:F2}; longest overlap {longestOverlap:F3}s.");
                Object.DestroyImmediate(world);
                world = null;
                yield return null;
            }
        }

        [Test]
        public void SharedPursuitGridRoutesAroundFurnitureWithoutCuttingItsCorners()
        {
            world = new GameObject("Room with a path around a cupboard");
            var cabinet = new GameObject("Solid cupboard");
            cabinet.transform.SetParent(world.transform);
            cabinet.transform.localPosition = Vector3.up * .75f;
            cabinet.layer = LayerMask.NameToLayer("EnvironmentSolid");
            cabinet.AddComponent<BoxCollider>().size = new Vector3(1.2f, 1.5f, 3.0f);
            var template = ScriptableObject.CreateInstance<RoomTemplate>();
            try
            {
                var entries = new[] { new Vector3(0f,0f,3.8f), new Vector3(4.5f,0f,0f),
                    new Vector3(0f,0f,-3.8f), new Vector3(-4.5f,0f,0f) };
                typeof(RoomTemplate).GetField("entryPoints", Members).SetValue(template, entries);
                var room = typeof(FloorRoom).GetConstructors(Members)[0]
                    .Invoke(new object[] { 1, Vector2Int.zero, RoomKind.Combat, RoomExits.All, 3, template, 85 });
                var space = Space.GetConstructors(Members)[0].Invoke(new object[]
                    { world.transform, room, new Vector2(12f, 10f), entries, true });
                Vector3 position = new(-3.2f, 0f, .05f), goal = new(3.2f, 0f, .05f);
                for (int step = 0; step < 100 && (position - goal).magnitude > .52f; step++)
                {
                    Vector3 direction = (Vector3)Invoke(space, "NextPursuitDirection", position, goal);
                    Assert.That(direction.sqrMagnitude, Is.GreaterThan(.5f), $"Step {step}, {position}.");
                    position += direction * .19f;
                    Assert.That(Mathf.Abs(position.x) > .89f || Mathf.Abs(position.z) > 1.79f, Is.True,
                        "Do not cross an inflated furniture corner.");
                }
                Assert.That((position - goal).magnitude, Is.LessThanOrEqualTo(.52f));
            }
            finally { Object.DestroyImmediate(template); }
        }

        private static Vector3[] Cells(object space)
        {
            var free = (bool[])Space.GetField("free", Members).GetValue(space);
            var reserved = (bool[])Space.GetProperty("EnemyEntranceCells", Members).GetValue(space);
            var point = Space.GetMethod("Point", Members);
            return Enumerable.Range(0, free.Length).Where(i => free[i] && !reserved[i])
                .Select(i => (Vector3)point.Invoke(space, new object[] { i })).ToArray();
        }

        private static Vector3 Flat(Vector3 value) { value.y = 0f; return value; }
        private static Type Game(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static T Prop<T>(object target, string name) => (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
    }
}
#endif
