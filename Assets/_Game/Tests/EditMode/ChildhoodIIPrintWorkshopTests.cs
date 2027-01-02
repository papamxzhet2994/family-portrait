#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIPrintWorkshopTests
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/Rooms/ch2-";
        private const string Workshop = "Assets/_Game/Art/Environment/ChildhoodII/PrintWorkshop";
        private static GameObject Load(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + id + ".prefab");

        [TestCase("negative-darkroom", 3, 18)]
        [TestCase("supply-counter", 1, 4)]
        [TestCase("mirror-seam", 1, 5)]
        [TestCase("static-archive", 4, 4)]
        public void PrintsTouchTheirOwnClipAndLine(string id, int rows, int total)
        {
            var room = Object.Instantiate(Load(id));
            try
            {
                var lines = room.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Iron wire").ToArray();
                Assert.That(lines.Length, Is.EqualTo(rows));
                int count = 0;
                foreach (var rail in lines)
                {
                    var all = rail.transform.parent.GetComponentsInChildren<MeshRenderer>();
                    var clips = all.Where(r => r.name == "Twist of wire").OrderBy(r => r.transform.localPosition.x).ToArray();
                    var prints = all.Where(r => r.name.StartsWith("Torn print ")).OrderBy(r => r.transform.localPosition.x).ToArray();
                    Assert.That(clips.Length, Is.EqualTo(prints.Length));
                    for (int i = 0; i < clips.Length; i++)
                    {
                        Assert.That(rail.bounds.Intersects(clips[i].bounds), Is.True);
                        Assert.That(prints[i].bounds.Intersects(clips[i].bounds), Is.True);
                        Assert.That(prints[i].bounds.min.y, Is.GreaterThan(.1f));
                        Assert.That(prints[i].bounds.max.y, Is.LessThan(rail.transform.position.y));
                        if (i > 0) Assert.That(prints[i].bounds.Intersects(prints[i-1].bounds), Is.False);
                    }
                    count += prints.Length;
                }
                Assert.That(count, Is.EqualTo(total));
            }
            finally { Object.DestroyImmediate(room); }
        }

        [Test]
        public void TraysContainTheirPrintsAndBothProofsHaveFeet()
        {
            var room = Object.Instantiate(Load("negative-darkroom"));
            try
            {
                var all = room.GetComponentsInChildren<MeshRenderer>();
                MeshRenderer[] Parts(string name) => all.Where(r => r.name == name).OrderBy(r => r.bounds.center.x).ToArray();
                var baths = Parts("Stained developing dish");
                var racks = Parts("Bent rack support");
                var prints = Parts("Unfinished print in bath");
                Assert.That(baths.Length, Is.EqualTo(3));
                for (int i = 0; i < 3; i++)
                {
                    var bath = baths[i].bounds;
                    Assert.That(bath.min.y, Is.EqualTo(1.18f).Within(.001f));
                    Assert.That(racks[i].bounds.min.y, Is.EqualTo(0f).Within(.001f));
                    Assert.That(racks[i].bounds.max.y, Is.GreaterThanOrEqualTo(bath.min.y-.001f));
                    Assert.That(bath.Contains(prints[i].bounds.max), Is.True);
                    Assert.That(bath.Contains(prints[i].bounds.min), Is.True);
                }
                var grounded = Parts("Developing shelf brace").Concat(Parts("Proof stand")).ToArray();
                Assert.That(grounded.Length, Is.EqualTo(7));
                foreach (var t in grounded) Assert.That(t.bounds.min.y, Is.EqualTo(0f).Within(.002f));
                foreach (var t in Parts("Dropped silver nitrate print"))
                    Assert.That(t.bounds.min.y, Is.InRange(0f,.006f));
                foreach (var r in all.Where(r => r.transform.parent.name == "Drying negatives"))
                    Assert.That(r.bounds.max.z, Is.LessThan(baths.Min(b => b.bounds.min.z)));
            }
            finally { Object.DestroyImmediate(room); }
        }

        [Test]
        public void WorkshopMeshesAreUsedAndHaveMaterials()
        {
            var assets = AssetDatabase.FindAssets("t:Mesh", new[]{Workshop})
                .Select(guid => AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(assets.Length, Is.GreaterThanOrEqualTo(28));
            var instances = new[]{"static-archive", "nursery-stage", "negative-darkroom", "mirror-seam", "supply-counter"}
                .SelectMany(id => Load(id).GetComponentsInChildren<MeshFilter>(true))
                .Where(f => assets.Contains(f.sharedMesh)).ToArray();
            CollectionAssert.AreEquivalent(assets, instances.Select(f => f.sharedMesh).Distinct());
            foreach (var f in instances)
            {
                Assert.That(f.GetComponent<Collider>(), Is.Null);
                var renderer = f.GetComponent<MeshRenderer>();
                Assert.That(renderer.enabled, Is.True);
                Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
                Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
                var mesh = f.sharedMesh;
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.normals.All(n => Mathf.Abs(n.sqrMagnitude-1f) < .001f), Is.True);
                Assert.That(mesh.tangents.All(t => Mathf.Abs(t.sqrMagnitude-2f) < .001f), Is.True);
            }
        }
    }
}
#endif
