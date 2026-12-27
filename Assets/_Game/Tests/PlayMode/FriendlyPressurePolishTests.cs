using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class FriendlyPressurePolishTests
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic |
            BindingFlags.Public;
        private static Type Combat(string name) => Type.GetType("FamilyPortrait.Combat." + name + ", Assembly-CSharp", true);
        private static Type Settings => Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
        private static MeshRenderer View(Component c) => c.GetComponent<MeshRenderer>();
        private static Mesh Geometry(Component c) => c.GetComponent<MeshFilter>().sharedMesh;

        [Test]
        public void NormalScreamOpensInDepthAndBreaksAgainstAWallWithoutMovingTheHit()
        {
            var root = new GameObject("Scream profile");
            root.transform.position = new Vector3(700f, 80f, 700f);
            var shotType = Combat("CombatProjectile");
            try
            {
                var pool = root.AddComponent(Combat("ProjectilePool"));
                var stats = Combat("PlayerStatValues").GetProperty("Defaults", Flags).GetValue(null);
                Vector3 mouth = root.transform.position + 1.6f * Vector3.up;
                pool.GetType().GetMethod("SpawnPlayer", Flags).Invoke(pool, new object[]
                {
                    mouth, Vector3.right, root, stats, false, (LayerMask)0, 0,
                    false, false, false, false, false, false
                });
                var shot = root.GetComponentInChildren(shotType);
                var mesh = Geometry(shot);
                var draw = shotType.GetMethod("Draw", Flags);
                float launch = mesh.bounds.size.x;
                shotType.GetMethod("AdvanceFlight", Flags).Invoke(shot, new object[] { 2.2f });
                var contact = shot.transform.position;
                draw.Invoke(shot, null);
                Assert.That(mesh.bounds.size.x, Is.GreaterThan(launch * 1.6f));
                Assert.That(mesh.bounds.size.z, Is.GreaterThan(.63f), "Side view needs a curved front");
                Assert.That(mesh.vertexCount, Is.LessThanOrEqualTo(320));
                Assert.That(shot.transform.position, Is.EqualTo(contact));

                shotType.GetMethod("Impact", Flags).Invoke(shot, new object[] { null, Vector3.left, .33f });
                var wall = shot.transform.position;
                float width = mesh.bounds.size.x;
                draw.Invoke(shot, null);
                Assert.That(mesh.bounds.size.x, Is.GreaterThan(.70f * width),
                    "An open wave should not collapse to muzzle size on contact");
                Assert.That(NonzeroRefraction(mesh), Is.False);
                Assert.That(Vector3.Dot(shot.transform.forward, Vector3.left), Is.GreaterThan(.999f));
                shotType.GetField("phase", Flags).SetValue(shot, .16f);
                draw.Invoke(shot, null);
                Assert.That(mesh.colors.Max(c => c.a), Is.LessThan(.35f));
                Assert.That(shot.transform.position, Is.EqualTo(wall));
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
        }

        [UnityTest]
        public IEnumerator FriendlyRushSuppressesOnlyDecorationAndAlwaysDrawsBehindHostileShots()
        {
            var root = new GameObject("Polish pool test");
            var owner = new GameObject("Fixture emitter");
            root.transform.position = owner.transform.position = new Vector3(700f, 80f, 700f);
            PropertyInfo density = Settings.GetProperty("EffectsIntensity", Flags);
            PropertyInfo flash = Settings.GetProperty("FlashIntensity", Flags);
            object oldDensity = density.GetValue(null), oldFlash = flash.GetValue(null);
            try
            {
                density.SetValue(null, 1f);
                flash.SetValue(null, 1f);

                var poolType = Combat("ProjectilePool");
                var projectileType = Combat("CombatProjectile");
                Component pool = root.AddComponent(poolType);
                Func<Component[]> shotViews = () => root.GetComponentsInChildren(projectileType)
                    .OrderBy(x => x.transform.GetSiblingIndex()).ToArray();
                var spawn = poolType.GetMethod("SpawnPlayer", Flags);
                var stats = Combat("PlayerStatValues").GetProperty("Defaults", Flags).GetValue(null);
                Vector3 at = owner.transform.position + Vector3.up * .74f;
                object[] normal = { at, Vector3.forward, owner, stats, true, (LayerMask)~0, 0, true,
                    false, false, false, false, false };
                spawn.Invoke(pool, normal);
                var lead = shotViews().Single();
                int richVertices = Geometry(lead).vertexCount;
                Assert.That(NonzeroRefraction(Geometry(lead)), Is.True, "An uncrowded overdrive refracts the room.");
                var leadMotion = projectileType.GetField("power", Flags);
                float launchPower = (float)leadMotion.GetValue(lead);

                var enemySpawn = poolType.GetMethod("SpawnEnemy", Flags);
                object hostileStyle = Enum.Parse(Combat("HostileShot"), "Shard");
                enemySpawn.Invoke(pool, new object[] { at, Vector3.right, owner, 1f, 6f, 9f, 2f, hostileStyle, .18f, 0f });
                var hostile = shotViews().Single(x => x != lead);
                Assert.That(View(lead).sharedMaterial.renderQueue, Is.LessThan(View(hostile).sharedMaterial.renderQueue));

                var pulse = poolType.GetMethod("SpawnExpansionPulse", Flags);
                Assert.That(pulse.Invoke(pool, new object[] { at, Vector3.forward, owner, stats, (LayerMask)~0 }), Is.True);
                var split = shotViews().Single(x => x != lead && x != hostile);
                Assert.That(Geometry(split).vertexCount, Is.GreaterThan(0));
                Assert.That(NonzeroRefraction(Geometry(split)), Is.False);

                for (int i = 0; i < 17; i++)
                    spawn.Invoke(pool, normal);
                yield return null;
                // Draw explicitly to check the frame's common budget regardless of
                // coroutine/script execution ordering.
                projectileType.GetMethod("Draw", Flags).Invoke(lead, null);
                Assert.That(Geometry(lead).vertexCount, Is.InRange(12, richVertices - 1));
                Assert.That(NonzeroRefraction(Geometry(lead)), Is.False);
                Assert.That(Geometry(hostile).vertexCount, Is.GreaterThan(0));
                Assert.That((float)leadMotion.GetValue(lead), Is.EqualTo(launchPower));
            }
            finally
            {
                density.SetValue(null, oldDensity);
                flash.SetValue(null, oldFlash);
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(owner);
            }
        }

        [UnityTest]
        public IEnumerator ChildhoodIDefeatAccentUsesRealDamageAndDoesNotStackInASingleFrame()
        {
            var root = new GameObject("First floor defeat accent fixture");
            root.transform.position = new Vector3(700f, 80f, 700f);
            try
            {
                var poolType = Combat("ProjectilePool");
                var projectileType = Combat("CombatProjectile");
                var enemyType = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
                Component pool = root.AddComponent(poolType);
                var stats = Combat("PlayerStatValues").GetProperty("Defaults", Flags).GetValue(null);
                var spawn = poolType.GetMethod("SpawnPlayer", Flags);
                var impact = projectileType.GetMethod("Impact", Flags);
                var draw = projectileType.GetMethod("Draw", Flags);
                var accent = projectileType.GetField("defeatAccent", Flags);

                (Component shot, bool dead) Strike(float hp, bool balanced)
                {
                    var subject = new GameObject("Impact subject");
                    subject.transform.SetParent(root.transform, false);
                    subject.transform.localPosition = Vector3.left * 10f;
                    var actor = subject.AddComponent(enemyType);
                    if (balanced) enemyType.GetMethod("EnableFirstFloorBalance", Flags).Invoke(actor, null);
                    // Isolate Health reception from the enemy animator and room callbacks.
                    ((MonoBehaviour)actor).enabled = false;
                    var target = (Component)enemyType.GetProperty("EnemyHealth", Flags).GetValue(actor);
                    var healthType = target.GetType();
                    healthType.GetMethod("Configure", Flags).Invoke(target, new object[] { hp, 0f });
                    var previous = root.GetComponentsInChildren(projectileType);
                    spawn.Invoke(pool, new object[]
                    {
                        root.transform.position + Vector3.up * .74f, Vector3.forward, root, stats,
                        false, (LayerMask)0, 0, false, false, false, false, false, false
                    });
                    var shot = root.GetComponentsInChildren(projectileType).Single(x => !previous.Contains(x));
                    impact.Invoke(shot, new object[] { target, Vector3.back, .25f });
                    draw.Invoke(shot, null);
                    float remaining = (float)healthType.GetProperty("Current", Flags).GetValue(target);
                    float damage = (float)stats.GetType().GetField("Damage").GetValue(stats);
                    Assert.That(remaining, Is.EqualTo(Mathf.Max(0f, hp - damage)).Within(.01f));
                    return (shot, remaining <= 0f);
                }

                var normal = Strike(5f, true);
                Assert.That(normal.dead, Is.False);
                Assert.That(accent.GetValue(normal.shot), Is.False);
                var lethal = Strike(2f, true);
                Assert.That(lethal.dead, Is.True);
                Assert.That(accent.GetValue(lethal.shot), Is.True);
                Assert.That(Geometry(lethal.shot).vertexCount, Is.InRange(8, 12));
                Assert.That(NonzeroRefraction(Geometry(lethal.shot)), Is.False);
                var second = Strike(2f, true);
                Assert.That(second.dead, Is.True, "Deny the decoration, not the kill.");
                Assert.That(accent.GetValue(second.shot), Is.False);
                var unchanged = Strike(2f, false);
                Assert.That(unchanged.dead, Is.True);
                Assert.That(accent.GetValue(unchanged.shot), Is.False);
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
            yield return null;
        }

        private static bool NonzeroRefraction(Mesh mesh)
        {
            var values = new List<Vector4>();
            mesh.GetUVs(0, values);
            return values.Any(x => Mathf.Abs(x.w) > .5f);
        }
    }
}
