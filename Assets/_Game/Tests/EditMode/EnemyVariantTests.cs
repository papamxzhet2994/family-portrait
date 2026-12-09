using System;
using System.Collections.Generic;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class EnemyVariantTests
    {
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private static readonly Type VariantRules = Type.GetType("FamilyPortrait.Enemies.EnemyVariantRules, Assembly-CSharp");
        private static readonly Type Enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp");
        private static readonly Type Encounter = Type.GetType("FamilyPortrait.Floors.EnemyEncounter, Assembly-CSharp");

        [Test]
        public void ReplayKeepsBaseEncountersAndCapsEliteRooms()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            var prefabs = new List<Component>();
            foreach (var name in new[] { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Characters/Stage02/{name}.prefab");
                Assert.That(prefab, Is.Not.Null, name);
                var enemy = prefab.GetComponent(Enemy);
                Assert.That(enemy, Is.Not.Null, name);
                prefabs.Add(enemy);
            }
            Array roster = Array.CreateInstance(Enemy, prefabs.Count);
            for (int i = 0; i < roster.Length; i++)
                roster.SetValue(prefabs[i], i);

            MethodInfo planFloor = Encounter.GetMethod("PlanFloor", Hidden);
            const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var observed = new HashSet<string>();
            int encounters = 0, rare = 0;
            for (int seed = -128; seed < 128; seed++)
            {
                FloorLayout layout = FloorGenerator.Generate(config, seed);
                object[] args = {layout, roster, config.Encounters};
                var plans = (Array)planFloor.Invoke(null, args);
                var repeated = (Array)planFloor.Invoke(null, args);
                int elites = 0;
                foreach (var room in layout.Rooms)
                {
                    if (room.Kind != RoomKind.Combat)
                        continue;
                    encounters++;
                    var first = plans.GetValue(room.Id);
                    var second = repeated.GetValue(room.Id);
                    var type = first.GetType();
                    var variants = (Array)type.GetField("Variants", Fields).GetValue(first);
                    CollectionAssert.AreEqual((Array)type.GetField("Roster", Fields).GetValue(first),
                        (Array)type.GetField("Roster", Fields).GetValue(second));
                    CollectionAssert.AreEqual(variants, (Array)type.GetField("Variants", Fields).GetValue(second));
                    int roomVariants = 0;
                    foreach (object variant in variants)
                    {
                        string value = variant.ToString();
                        if (room.Depth == 1 || layout.UsedFallback)
                            Assert.That(value, Is.EqualTo("None"));
                        if (value == "None")
                            continue;
                        observed.Add(value);
                        roomVariants++;
                        rare++;
                        if (value == "Elite")
                            elites++;
                    }
                    Assert.That(roomVariants, Is.LessThanOrEqualTo(1));
                }
                Assert.That(elites, Is.LessThanOrEqualTo(1));
            }
            Assert.That(rare, Is.GreaterThan(0), "Budgeting should allow some variants with the shipped room templates.");
            Assert.That(rare, Is.LessThan(encounters / 3), "Variants should not replace the ordinary roster.");
            TestContext.WriteLine($"{rare} variants in {encounters} ordinary encounters, with {observed.Count} kinds in the sample.");
        }

        [Test]
        public void VariantRulesCoverAllKindsWithinBudgetAndDoNotUpgradeEverySlot()
        {
            Type kind = Enemy.GetNestedType("Archetype");
            object whisper = Enum.Parse(kind, "Whisper");
            object crawler = Enum.Parse(kind, "Crawler");
            var rolled = new HashSet<string>();
            MethodInfo roll = VariantRules.GetMethod("ForEncounter", Hidden);
            for (uint seed = 0; seed < 512; seed++)
            {
                foreach (object baseKind in new[] {whisper, crawler})
                    rolled.Add(roll.Invoke(null, new[] {(object)seed, 5, 192f, 4, baseKind, null, 0}).ToString());
                object[] pair = {seed, 5, 192f, 4, whisper, crawler, 0};
                string first = roll.Invoke(null, pair).ToString();
                pair[6] = 1;
                string second = roll.Invoke(null, pair).ToString();
                Assert.That(first == "None" || second == "None");
                Assert.That(first != "Elite" && second != "Elite");
                pair[3] = 3;
                Assert.That(roll.Invoke(null, pair).ToString(), Is.EqualTo("None"), "No unspent points.");
            }
            CollectionAssert.IsSubsetOf(new[] {"Aggressive", "Unstable", "Resonant", "Armored", "Infected", "Elite"}, rolled);
        }

        [TestCase(0f, -1f, .45f)]
        [TestCase(.8f, -.6f, .45f)]
        [TestCase(1f, 0f, 1f)]
        [TestCase(0f, 1f, 1f)]
        [TestCase(0f, 0f, 1f)]
        public void ProtectionUsesTrueIncomingTravelAndIsNeverImmune(float x, float z, float expected)
        {
            float value = (float)VariantRules.GetMethod("ArmorScale", Hidden)
                .Invoke(null, new object[] {Vector3.forward, new Vector3(x, 3f, z)});
            Assert.That(value, Is.EqualTo(expected).Within(.0001f));
        }

        [TestCase("Aggressive")]
        [TestCase("Unstable")]
        [TestCase("Resonant")]
        [TestCase("Armored")]
        [TestCase("Infected")]
        [TestCase("Elite")]
        public void CostumeHasImportedGeometryAndNoCombatCollider(string kind)
        {
            var asset = Resources.Load<GameObject>($"EnemyVariants/{kind}");
            Assert.That(asset, Is.Not.Null);
            var geometry = asset.GetComponentInChildren<MeshFilter>(true);
            Assert.That(geometry, Is.Not.Null);
            Assert.That(geometry.sharedMesh.vertexCount, Is.GreaterThan(64));
            Assert.That(asset.GetComponentsInChildren<Collider>(true), Is.Empty);
        }
    }
}
