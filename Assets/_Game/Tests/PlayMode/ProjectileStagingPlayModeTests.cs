using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ProjectileStagingPlayModeTests
    {
        [Test]
        public void FirstFloorShotsSwapSolidModelsAndHideThemWhenFrozenOrReused()
        {
            var arena = new GameObject("Classic projectile audit");
            try
            {
                var pool = arena.AddComponent(Type.GetType("FamilyPortrait.Combat.ProjectilePool, Assembly-CSharp", true));
                var type = Type.GetType("FamilyPortrait.Combat.CombatProjectile, Assembly-CSharp", true);
                var style = Type.GetType("FamilyPortrait.Combat.HostileShot, Assembly-CSharp", true);
                var shot = pool.GetComponentsInChildren(type, true)[0];
                var freeze = type.GetMethod("TryFreezeDeadPixels", BindingFlags.Instance | BindingFlags.NonPublic);
                void Launch(GameObject source, string shape) =>
                    type.GetMethod("Launch").Invoke(shot, new object[] { Vector3.up, Vector3.forward, source,
                        1f, 4f, 9f, .18f, 2f, true, false, 0, Enum.Parse(style, shape), 0f, 0,
                        false, false, false, false, false, false });

                foreach (var (kind, shape, model) in new[] {
                    ("Watcher", "Shard", "WatcherEye"), ("Mockery", "Mockery", "MockerySmile"),
                    ("Spitter", "Spit", "Spittle"), ("Whisper", "Shockwave", "Counter") })
                {
                    string path = kind == "Spitter" ? "ChildhoodIMinor/Actors/" : "ChildhoodIClassic/";
                    var owner = Object.Instantiate(Resources.Load<GameObject>(path + kind), arena.transform);
                    if (shape == "Shockwave")
                    {
                        var enemy = owner.GetComponent("Stage02Enemy");
                        var variant = enemy.GetType().GetMethod("SetVariant", BindingFlags.Instance | BindingFlags.NonPublic);
                        variant.Invoke(enemy, new[] { Enum.Parse(variant.GetParameters()[0].ParameterType, "Resonant") });
                    }
                    owner.SetActive(true);
                    Launch(owner, shape);
                    var body = shot.transform.Find("Mouthful");
                    Assert.That(body, Is.Not.Null, kind);
                    var mesh = body.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(mesh.name, Is.EqualTo(model));
                    Assert.That(mesh.bounds.size.y, Is.GreaterThan(.6f));
                    var surface = body.GetComponent<MeshRenderer>();
                    Assert.That(surface.enabled, Is.True);
                    Assert.That(surface.sharedMaterial.shader.isSupported, Is.True);
                    Assert.That(freeze.Invoke(shot, new object[] { .5f }), Is.True);
                    Assert.That(surface.enabled, Is.False);
                    Launch(owner, shape);
                    Assert.That(surface.enabled, Is.True);
                    Launch(arena, shape);
                    Assert.That(surface.enabled, Is.False);
                }
            }
            finally
            {
                Object.DestroyImmediate(arena);
            }
        }

        [Test]
        public void FillingPoolAndReusingSlotsDoesNotOverwriteAnotherProjectilesMesh()
        {
            var arena = new GameObject("Projectile staging audit");
            arena.transform.position = new Vector3(550f, 0f, 550f);
            var shot = Type.GetType("FamilyPortrait.Combat.CombatProjectile, Assembly-CSharp", true);
            var style = Type.GetType("FamilyPortrait.Combat.HostileShot, Assembly-CSharp", true);
            var pool = arena.AddComponent(Type.GetType("FamilyPortrait.Combat.ProjectilePool, Assembly-CSharp", true));
            var spawn = pool.GetType().GetMethod("SpawnEnemy");
            var clearAt = pool.GetType().GetMethod("ClearHostileAt", BindingFlags.Instance | BindingFlags.NonPublic);
            var slots = arena.GetComponentsInChildren(shot, true);
            var source = arena.transform.position;
            void Emit(int index, string shape) =>
                spawn.Invoke(pool, new object[] { source + Vector3.right * index * .5f,
                    Vector3.forward, arena, 1f, 6f, 9f, 2f, Enum.Parse(style, shape), .18f, 0f });

            try
            {
                Emit(0, "Shard");
                Mesh first = slots[0].GetComponent<MeshFilter>().sharedMesh;
                Vector3[] oldVertices = first.vertices;
                Color[] oldColors = first.colors;
                int[] oldTriangles = first.triangles;
                Assert.That(oldVertices, Is.Not.Empty);
                for (int i = 1; i < slots.Length; ++i)
                    Emit(i, i % 2 == 0 ? "Spit" : "Broadcast");

                Assert.That(slots.Count(item => item.gameObject.activeSelf), Is.EqualTo(slots.Length));
                Assert.That(slots.Select(item => item.GetComponent<MeshFilter>().sharedMesh)
                    .Distinct().Count(), Is.EqualTo(slots.Length), "Every shot must have its own native mesh.");
                Assert.That(first.vertices, Is.EqualTo(oldVertices));
                Assert.That(first.colors, Is.EqualTo(oldColors));
                Assert.That(first.triangles, Is.EqualTo(oldTriangles));

                // Release and relaunch a slot other than the first one.
                var oldSecond = slots[1].GetComponent<MeshFilter>().sharedMesh;
                int removed = (int)clearAt.Invoke(pool, new object[] { source + Vector3.right * .5f, .1f });
                Assert.That(removed, Is.EqualTo(1));
                Emit(1, "Shockwave");
                Assert.That(slots[1].gameObject.activeSelf, Is.True);
                Assert.That(slots[1].GetComponent<MeshFilter>().sharedMesh, Is.SameAs(oldSecond));
                Assert.That(first.vertices, Is.EqualTo(oldVertices));
                Assert.That(first.colors, Is.EqualTo(oldColors));
                Assert.That(first.triangles, Is.EqualTo(oldTriangles));
            }
            finally
            {
                Object.DestroyImmediate(arena);
            }
        }
    }
}
