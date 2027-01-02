using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIEverydayDetailsTests
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/";
        private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + path + ".prefab");

        private static Bounds LocalBounds(Transform prop)
        {
            var points = prop.GetComponentsInChildren<MeshFilter>(true).SelectMany(f =>
            {
                var matrix = prop.worldToLocalMatrix * f.transform.localToWorldMatrix;
                return f.sharedMesh.vertices.Select(matrix.MultiplyPoint3x4);
            }).ToArray();
            var result = new Bounds(points.First(), Vector3.zero);
            foreach (var point in points) result.Encapsulate(point);
            return result;
        }

        [TestCase("Rail and keys", 6)]
        [TestCase("School wall pieces", 4)]
        [TestCase("Spool railway", 6)]
        [TestCase("Loose cabinet fronts", 7)]
        [TestCase("Open plumbing", 2)]
        [TestCase("Folded floorcloth", 9)]
        [TestCase("Letter remnants", 10)]
        [TestCase("Torn insulation", 7)]
        [TestCase("Signal bundle", 4)]
        [TestCase("Water path", 7)]
        public void NormalAndShapedRoomsUseGroundedDecorativeMeshes(string name, int expected)
        {
            var prefab = Load("Tableaux/" + name);
            Assert.That(prefab, Is.Not.Null);
            var filters = prefab.GetComponentsInChildren<MeshFilter>();
            Assert.That(filters, Is.Not.Empty);
            var bounds = LocalBounds(prefab.transform);
            Assert.That(bounds.min.y, Is.InRange(-.0001f, .005f), name);
            if (name == "Signal bundle")
            {
                // A gameplay hazard is fitted to this visual's original local bounds.
                Assert.That(Vector3.Distance(bounds.size, new Vector3(2.615538f, .1059364f, 1.041297f)), Is.LessThan(.00001f));
                Assert.That(Vector3.Distance(bounds.center, new Vector3(-.016223f, .0538498f, .1126043f)), Is.LessThan(.00001f));
            }

            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                Assert.That(mesh && renderer && renderer.enabled, Is.True, filter.name);
                Assert.That(mesh.subMeshCount, Is.EqualTo(1));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.tangents.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.tangents.All(t => Mathf.Abs(t.sqrMagnitude - 2f) < .001f), Is.True);
                Assert.That(mesh.normals.All(n => Mathf.Abs(n.sqrMagnitude - 1f) < .001f), Is.True);
                var material = renderer.sharedMaterial;
                Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
                if (name == "Water path")
                {
                    Assert.That(material.name, Is.EqualTo("FP_WornSurface"));
                    Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                    Assert.That(mesh.bounds.size.y, Is.LessThan(.0001f));
                    Assert.That(mesh.colors.Any(c => c.a == 0f), Is.True, "Feathered edge");
                    Assert.That(mesh.colors.Any(c => c.a > .1f), Is.True, "Visible stain");
                }
                else
                {
                    Assert.That(material.name, Is.EqualTo("FP_Everyday"));
                    foreach (string key in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" })
                        Assert.That(material.GetTexture(key), Is.Not.Null, key);
                }
            }

            var catalog = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var instances = catalog.Templates.SelectMany(t => new[] { t.Environment, t.ShapeEnvironment })
                .Where(e => e).Distinct().SelectMany(e => e.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == name).ToArray();
            Assert.That(instances.Length, Is.EqualTo(expected), name);
            foreach (var instance in instances)
            {
                Assert.That(instance.GetComponentsInChildren<Collider>(true), Is.Empty, name);
                Assert.That(instance.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh),
                    Is.EquivalentTo(filters.Select(f => f.sharedMesh)));
                Assert.That(instance.localPosition.y, Is.Zero.Within(.0001f));
            }
        }

        [Test]
        public void ParquetSplitsDoNotFoldOverTheirOwnEdges()
        {
            for (int i = 0; i < 3; i++)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                    $"Assets/_Game/Art/Environment/ChildhoodII/WornDetails/ParquetSplit{i}.asset");
                var v = mesh.vertices;
                var indices = mesh.triangles;
                for (int j = 0; j < indices.Length; j += 3)
                {
                    Vector3 a = v[indices[j]], b = v[indices[j + 1]], c = v[indices[j + 2]];
                    Assert.That(Vector3.Cross(b - a, c - a).y, Is.Positive, mesh.name);
                }
            }
        }

        [TestCase("stretched-hall-shape", "Rail and keys", "Door frame that stretches")]
        [TestCase("stretched-hall-shape", "Torn insulation", "Heavy rug with turned edge")]
        [TestCase("linen-canyon", "Folded floorcloth", "Seam in the parquet")]
        [TestCase("landing", "Rail and keys", "Compressed landing tread")]
        [TestCase("nursery-after", "School wall pieces", "Narrow and too long")]
        [TestCase("double-bedroom", "School wall pieces", "Narrow sprung cot")]
        [TestCase("unwound-toyroom", "Spool railway", "Toy wind-up snail")]
        [TestCase("unwound-toyroom-shape", "Spool railway", "Toy wind-up snail")]
        public void RoomDetailsClearTheirNeighbours(string room, string prop, string neighbour)
        {
            var root = Object.Instantiate(Load("Rooms/ch2-" + room));
            try
            {
                var all = root.GetComponentsInChildren<Transform>();
                var item = all.Single(t => t.name == prop);
                var obstacles = all.Where(t => t.name == neighbour)
                    .SelectMany(t => t.GetComponentsInChildren<MeshRenderer>()).Where(r => r.enabled).ToArray();
                Assert.That(obstacles, Is.Not.Empty);
                foreach (var part in item.GetComponentsInChildren<MeshRenderer>())
                    foreach (var other in obstacles)
                        Assert.That(part.bounds.Intersects(other.bounds), Is.False, prop + " / " + other.name);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
