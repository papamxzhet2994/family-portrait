#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIBossArenaArtTests
    {
        private static readonly Type Art = Type.GetType(
            "FamilyPortrait.Floors.ChildhoodIIBossArenaArt, Assembly-CSharp", true);
        private static readonly MethodInfo Dress = Art.GetMethod("Dress", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly string[] Arenas = { "ch2-puppet-master", "ch2-other-me", "ch2-uninvited" };

        [Test]
        public void NewArenaDressingIsDistinctBatchedAndNeverBlocksTheFourApproaches()
        {
            var silhouettes = new HashSet<int>();
            foreach (string arena in Arenas)
            {
                var room = new GameObject("Test arena at an arbitrary floor cell");
                room.transform.position = new Vector3(88f, 0f, -20f);
                try
                {
                    Vector2 interior = new(16f, 12f);
                    Dress.Invoke(null, new object[] { room.transform, arena, interior, Vector3.zero });
                    Dress.Invoke(null, new object[] { room.transform, arena, interior, Vector3.zero });
                    Assert.That(room.transform.childCount, Is.EqualTo(1));
                    Assert.That(room.GetComponentsInChildren<Collider>(true), Is.Empty);
                    var meshes = room.GetComponentsInChildren<MeshFilter>(true);
                    Assert.That(meshes.Length, Is.EqualTo(1));
                    Mesh mesh = meshes[0].sharedMesh;
                    Assert.That(mesh.vertexCount, Is.InRange(500, 3000));
                    Assert.That(mesh.subMeshCount, Is.EqualTo(7));
                    Assert.That(silhouettes.Add(mesh.vertexCount), Is.True, arena);
                    Assert.That(room.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(2));
                    foreach (Vector3 v in mesh.vertices)
                    {
                        Assert.That(Mathf.Abs(v.x), Is.InRange(1.48f, interior.x * .5f));
                        Assert.That(Mathf.Abs(v.z), Is.InRange(1.44f, interior.y * .5f));
                        Assert.That(v.y, Is.LessThan(1.85f));
                    }
                }
                finally
                {
                    Object.DestroyImmediate(room);
                }
            }
        }

        [Test]
        public void RewardPocketStaysEmptyAndOldArenaIdsGetNoDressing()
        {
            var room = new GameObject("Reward and legacy coverage");
            try
            {
                Vector2 dimensions = new(16f, 12f);
                Vector3 reward = new(4.72f, 0f, 5.08f); // Same corner as the normal set.
                Dress.Invoke(null, new object[] { room.transform, "big-mouth-arena", dimensions, reward });
                Assert.That(room.transform.childCount, Is.Zero);
                Dress.Invoke(null, new object[] { room.transform, Arenas[0], dimensions, reward });
                Mesh mesh = room.GetComponentInChildren<MeshFilter>().sharedMesh;
                foreach (Vector3 v in mesh.vertices)
                    Assert.That(Vector2.Distance(new Vector2(v.x, v.z), new Vector2(reward.x, reward.z)),
                        Is.GreaterThan(.86f));
                Assert.That(room.GetComponentsInChildren<Collider>(true), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(room);
            }
        }
    }
}
#endif
