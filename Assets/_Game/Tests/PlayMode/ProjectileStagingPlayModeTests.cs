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
