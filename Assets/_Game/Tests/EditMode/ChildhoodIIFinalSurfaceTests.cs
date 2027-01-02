#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIFinalSurfaceTests
    {
        const string Rooms = "Assets/_Game/Floors/ChildhoodII/Rooms/";
        private static GameObject Load(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + id + ".prefab");

        [TestCase("ch2-crooked-gallery")]
        [TestCase("ch2-landing")]
        [TestCase("ch2-linen-canyon")]
        [TestCase("ch2-nursery-after")]
        [TestCase("ch2-unclaimed-gifts")]
        public void ApprovedWovenRunnerHasNoVisibleDetachedPaperBars(string id)
        {
            GameObject room = Load(id);
            Assert.That(room, Is.Not.Null);
            var all = room.GetComponentsInChildren<Transform>(true);
            var rug = all.Single(x => x.name == "Frayed runner");
            var mesh = rug.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.name, Does.EndWith("Native"));
            Assert.That(mesh.vertexCount, Is.GreaterThan(1000));
            Assert.That(rug.GetComponent<MeshRenderer>().enabled, Is.True);
            Assert.That(rug.GetComponentsInChildren<Collider>(true), Is.Empty);
            var old = all.Where(t => t.name == "Frayed edge thread").ToArray();
            // The old identities may be kept for manual editing, but are never rendered.
            foreach (var t in old)
            {
                Assert.That(t.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(t.GetComponentsInChildren<Collider>(true), Is.Empty);
            }
        }

        [Test]
        public void WaterlineIsFourFeatheredWallSurfaceMarksWithoutCollision()
        {
            var room = Load("ch2-television-tide");
            var marks = room.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "Waterline on the wall").OrderBy(t => t.localPosition.x).ToArray();
            Assert.That(marks.Length, Is.EqualTo(4));
            float[] x = {-5.85f, -3.45f, 3.85f, 5.44f};
            for (int i = 0; i < marks.Length; i++)
            {
                var t = marks[i];
                var m = t.GetComponent<MeshFilter>().sharedMesh;
                var r = t.GetComponent<MeshRenderer>();
                Assert.That(t.localPosition.x, Is.EqualTo(x[i]).Within(.001f));
                Assert.That(t.localPosition.z, Is.EqualTo(5.57f).Within(.001f));
                Assert.That(t.localScale, Is.EqualTo(new Vector3(1.6f,.19f,.015f)));
                Assert.That(m.name, Is.EqualTo("WallDampMark" + i));
                Assert.That(r.sharedMaterial.shader.name, Is.EqualTo("FamilyPortrait/ChildhoodIIFloorWear"));
                Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(t.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(m.colors.Length, Is.EqualTo(m.vertexCount));
                Assert.That(m.vertices.All(v => Mathf.Abs(v.z+.505f)<.00001f), Is.True);
                Assert.That(m.colors.Any(c => c.a>.25f), Is.True);
                Assert.That(m.colors.Any(c => c.a==0f), Is.True);
                var vs=m.vertices; var ts=m.triangles;
                for(int j=0;j<ts.Length;j+=3)
                    Assert.That(Vector3.Cross(vs[ts[j+1]]-vs[ts[j]],vs[ts[j+2]]-vs[ts[j]]).sqrMagnitude, Is.GreaterThan(1e-10f));
            }
        }
    }
}
#endif
