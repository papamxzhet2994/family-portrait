#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class EnemyEntrancePlacementTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static;

        [TestCase(16f, 12f)]
        [TestCase(19.8f, 15.2f)]
        [TestCase(16.8f, 7.8f)]
        [TestCase(9.2f, 14.2f)]
        [TestCase(16f, 12f, "Puppet", "Hollow", "Reflection")]
        [TestCase(16f, 12f, "Twins", "Twins", "Grudge")]
        public void InitialGroupsAndReinforcementsAvoidEveryEntrance(float width, float height,
            string first = "Whisper", string second = "Watcher", string third = "Toy")
        {
            var root = new GameObject("Enemy placement QA");
            root.transform.position = new Vector3(150f, 0f, 185f);
            var template = ScriptableObject.CreateInstance<RoomTemplate>();
            try
            {
                var inwards = new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right };
                var thresholds = new[] { new Vector3(.65f, 0f, height * .5f),
                    new Vector3(width * .5f, 0f, -.55f), new Vector3(-.6f, 0f, -height * .5f),
                    new Vector3(-width * .5f, 0f, .55f) };
                var entries = new Vector3[4];
                var opening = Game("Environment.RoomOpening");
                Array openings = Array.CreateInstance(opening, 4);
                for (int i = 0; i < 4; i++)
                {
                    entries[i] = thresholds[i] + inwards[i] * 1.35f;
                    var door = new GameObject("Test opening " + i);
                    door.transform.SetParent(root.transform, false);
                    door.transform.localPosition = thresholds[i];
                    openings.SetValue(door.AddComponent(opening), i);
                }

                Set(template, "roomSize", new Vector2(width, height));
                Set(template, "entryPoints", entries);
                Set(template, "enemySpawns", new[] { thresholds[0] + inwards[0] * 3.3f,
                    thresholds[1] + inwards[1] * 3.3f, thresholds[2] + inwards[2] * 3.3f });
                var room = Activator.CreateInstance(typeof(FloorRoom), Members, null, new object[]
                {
                    0, Vector2Int.zero, RoomKind.Combat,
                    RoomExits.North | RoomExits.East | RoomExits.South | RoomExits.West, 3, template, 713
                }, null);

                var session = Game("Floors.FloorSession");
                var spaceType = session.GetNestedType("EncounterSpace", Members);
                var space = Activator.CreateInstance(spaceType, Members, null,
                    new object[] { root.transform, room, new Vector2(width, height), entries, true }, null);
                Call(space, "ProtectEnemyEntrances", openings);
                var planType = Game("Floors.EnemyEncounter").GetNestedType("Plan", Members);
                var plan = Activator.CreateInstance(planType, true);
                var archetype = Game("Enemies.Stage02Enemy").GetNestedType("Archetype", Members);
                var roster = Array.CreateInstance(archetype, 3);
                roster.SetValue(Enum.Parse(archetype, first), 0);
                roster.SetValue(Enum.Parse(archetype, second), 1);
                roster.SetValue(Enum.Parse(archetype, third), 2);
                Set(plan, "Roster", roster);

                for (int side = 0; side < 4; side++)
                {
                    var start = (Vector3)Call(space, "PlayerEntry", side);
                    var positions = (List<Vector3>)Call(space, "Select", plan, side, 2f, 0u);
                    Assert.That(positions.Count, Is.EqualTo(3), $"room {width} x {height}, entry {side}");
                    foreach (Vector3 position in positions)
                        AssertPosition(position, start);
                }

                var enemyType = Game("Enemies.Stage02Enemy");
                var actors = Array.CreateInstance(enemyType, 3);
                for (int i = 0; i < 3; i++)
                {
                    var actor = new GameObject("Dormant actor " + i);
                    actor.SetActive(false);
                    actor.transform.SetParent(root.transform, false);
                    actor.transform.localPosition = thresholds[i] + inwards[i] * 3.30f;
                    actors.SetValue(actor.AddComponent(enemyType), i);
                }
                var player = new GameObject("Player near a different exit");
                player.transform.SetParent(root.transform, false);
                player.transform.localPosition = entries[3];
                Func<Vector3, bool> clearOfMovingHazard = p => p.x <= 2.4f;
                var reinforced = (Array)Call(space, "PlaceReinforcements", actors,
                    player.transform, 2f, clearOfMovingHazard);
                Assert.That(reinforced.Length, Is.EqualTo(3));
                foreach (Component enemy in reinforced)
                {
                    AssertPosition(enemy.transform.localPosition, player.transform.localPosition);
                    Assert.That(clearOfMovingHazard(enemy.transform.localPosition), Is.True);
                }

                void AssertPosition(Vector3 point, Vector3 playerAt)
                {
                    Assert.That(Vector3.Distance(point, playerAt), Is.GreaterThanOrEqualTo(3.2f - .0001f));
                    for (int side = 0; side < 4; side++)
                    {
                        Vector3 threshold = thresholds[side];
                        Vector3 relative = point - threshold;
                        float forward = Vector3.Dot(relative, inwards[side]);
                        float across = Mathf.Abs(Vector3.Dot(relative, Vector3.Cross(Vector3.up, inwards[side])));
                        Assert.That(forward >= 0f && forward <= 3.7f && across <= 1.38f, Is.False,
                            $"spawn directly in front of door {side}: {point}");
                        Assert.That(Vector3.Distance(point, entries[side]), Is.GreaterThan(2.10f - .0001f));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(template);
            }
        }

        private static Type Game(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static object Call(object value, string method, params object[] args) =>
            value.GetType().GetMethod(method, Members).Invoke(value, args);
        private static void Set(object value, string field, object data) =>
            value.GetType().GetField(field, Members).SetValue(value, data);
    }
}
#endif
