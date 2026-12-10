using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class TwoFloorBossBalanceTests
    {
        private const string Root = "Assets/_Game/";
        private const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic;

        [TestCase("Prefabs/Characters/BigMouth.prefab", "Enemies.BigMouth", "maximumHealth", 108f)]
        [TestCase("Floors/ChildhoodI/Rooms/no-signal-arena.prefab", "Enemies.NoSignalBoss", "hitPoints", 106f)]
        [TestCase("Floors/ChildhoodI/Rooms/mr-cuddles-arena.prefab", "Enemies.MrCuddlesBoss", "hitPoints", 102f)]
        [TestCase("Floors/ChildhoodII/Rooms/ch2-static-archive.prefab", "Enemies.NoSignalBoss", "hitPoints", 112f)]
        [TestCase("Floors/ChildhoodII/Rooms/ch2-nursery-stage.prefab", "Enemies.MrCuddlesBoss", "hitPoints", 108f)]
        public void BossPrefabUsesTheTunedHealthValue(string path, string type, string property, float hp)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + path);
            Assert.That(prefab, Is.Not.Null, path);
            var boss = prefab.GetComponentInChildren(GameType(type), true);
            Assert.That(boss, Is.Not.Null, type);
            Assert.That(new SerializedObject(boss).FindProperty(property).floatValue, Is.EqualTo(hp));
        }

        [Test]
        public void SecondFloorRaisesPatternPressureWithoutMakingBossesSponges()
        {
            var bossType = GameType("Childhood.Stage04BossEncounter");
            var bossHealth = (float[])bossType.GetField("BaseHealth", Internal).GetValue(null);
            var playerStats = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "Scripts/Combat/Default Player Stats.asset");
            Assert.That(playerStats, Is.Not.Null);
            var player = new SerializedObject(playerStats).FindProperty("values");
            float dps = player.FindPropertyRelative("Damage").floatValue * player.FindPropertyRelative("FireRate").floatValue;
            Assert.That(bossHealth.Length, Is.EqualTo(3));
            foreach (float hp in bossHealth)
            {
                // Screen for excessive/insufficient raw health, not an assertion about actual kill times.
                Assert.That(hp / (dps * .50f), Is.InRange(19f, 35f), "base build, 50% shooting uptime");
                Assert.That(hp / (dps * .80f * .35f), Is.LessThan(60f), "weak build, 35% shooting uptime");
                Assert.That(hp / (dps * 4f * .75f), Is.LessThan(6f), "strong build, 75% shooting uptime");
            }
        }

        [Test]
        public void AllSecondFloorPatternsKeepReadableWindowsOnNormalAndHard()
        {
            var type = GameType("Childhood.Stage04BossEncounter");
            float impact = (float)type.GetField("PrimaryImpactProgress", Internal).GetRawConstantValue();
            float follow = (float)type.GetField("FollowWindup", Internal).GetRawConstantValue();
            Assert.That(follow, Is.GreaterThanOrEqualTo(.60f));
            var duration = type.GetMethod("PrimaryDuration", Internal);
            var recovery = type.GetMethod("RecoveryWindow", Internal);
            var wheel = type.GetMethod("AttackFor", Internal);
            foreach (int boss in Enumerable.Range(0, 3))
            foreach (int phase in Enumerable.Range(0, 3))
            {
                var moves = Enumerable.Range(0, 20)
                    .Select(index => (int)wheel.Invoke(null, new object[] { boss, phase, index })).Distinct();
                foreach (int move in moves)
                {
                    float normal = (float)duration.Invoke(null, new object[] { boss, move, phase, false });
                    float hard = (float)duration.Invoke(null, new object[] { boss, move, phase, true });
                    Assert.That(hard * impact, Is.GreaterThanOrEqualTo(.66f), $"boss {boss}, phase {phase}, move {move}");
                    Assert.That(hard, Is.LessThanOrEqualTo(normal));
                }

                float normalRecovery = (float)recovery.Invoke(null, new object[] { boss, phase, false });
                float hardRecovery = (float)recovery.Invoke(null, new object[] { boss, phase, true });
                Assert.That(hardRecovery, Is.GreaterThanOrEqualTo(.70f));
                Assert.That(hardRecovery, Is.LessThan(normalRecovery), $"boss {boss}, phase {phase}");
            }
        }

        [Test]
        public void BigMouthConeAndNoSignalRadarLeaveTimeToReact()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Characters/BigMouth.prefab");
            Type mouth = GameType("Enemies.BigMouth");
            var mouthData = new SerializedObject(prefab.GetComponentInChildren(mouth, true));
            float warning = mouthData.FindProperty("shout").FindPropertyRelative("warning").floatValue;
            var tracking = mouth.GetMethod("ShoutTrackingWindow", Internal);
            foreach (float tempo in new[] { 1f, .88f, .79f })
            {
                float duration = warning * tempo;
                float locked = duration - (float)tracking.Invoke(null, new object[] { duration });
                Assert.That(locked, Is.GreaterThanOrEqualTo(.739f));
            }

            // The authored raster moves the safe lane by one sixth of a 16m room.
            // At base speed a player has time to cross that shift with a small buffer.
            var type = GameType("Enemies.NoSignalPattern");
            var stats = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "Scripts/Combat/Default Player Stats.asset");
            float speed = new SerializedObject(stats).FindProperty("values").FindPropertyRelative("MoveSpeed").floatValue;
            float nextTell = (float)type.GetField("RasterNextTell", Internal).GetRawConstantValue();
            Assert.That(speed * nextTell, Is.GreaterThan(16f / 6f + .35f));
        }

        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
    }
}
