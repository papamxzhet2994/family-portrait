using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class RoomReliefGeometryTests
    {
        private delegate void BuildRelief(Mesh mesh, Vector2 size, ReadOnlySpan<Vector4> cutouts, int seed, int floor);

        [Test]
        public void ReliefIsDeterministicAndPreservesShapeAndDoorApproaches()
        {
            var type = Type.GetType("FamilyPortrait.Environment.RoomRelief, Assembly-CSharp", true);
            var target = Activator.CreateInstance(type, true);
            var build = (BuildRelief)type.GetMethod("Build", BindingFlags.Instance | BindingFlags.NonPublic)
                .CreateDelegate(typeof(BuildRelief), target);
            var mesh = new Mesh();
            var size = new Vector2(16f, 12f);
            var cuts = new[]
            {
                new Vector4[0],
                new[] { new Vector4(-8, 2.75f, -4, 6) },
                new[] { new Vector4(4, -6, 8, -2.6f) },
                new[] { new Vector4(-8, 2.75f, -4, 6), new Vector4(4,-6,8,-2.6f) },
                new[] { new Vector4(-8,-6,-4,-3), new Vector4(4,3,8,6) },
                new[] { new Vector4(-8,2.75f,-4,6), new Vector4(4,2.75f,8,6) },
                new[] { new Vector4(-8,-6,-4,-3), new Vector4(4,-6,8,-3) }
            };
            try
            {
                foreach (int floor in new[]{1,2,3})
                foreach (int seed in new[]{0,137,219,511})
                {
                    foreach (var cutouts in cuts)
                    {
                        build(mesh, size, cutouts, seed, floor);
                        VerifyClear(mesh,size,cutouts);
                    }
                    foreach (var room in new[]{new Vector2(20,8.5f),new Vector2(10,16),
                                 new Vector2(20,15.2f),new Vector2(12,10)})
                    {
                        build(mesh, room, Array.Empty<Vector4>(), seed, floor);
                        VerifyClear(mesh,room, Array.Empty<Vector4>());
                    }
                }
                build(mesh,size,cuts[3], 137,3);
                var first = mesh.vertices;
                var firstIndices = mesh.triangles;
                build(mesh,size,cuts[3],137,3);
                Assert.That(mesh.vertices, Is.EqualTo(first));
                Assert.That(mesh.triangles, Is.EqualTo(firstIndices));
                build(mesh,size,cuts[3],511,2);
                Assert.That(mesh.vertices.SequenceEqual(first), Is.False);
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void NearParapetCableIsAnAsymmetricLowSolidProfile()
        {
            var type=Type.GetType("FamilyPortrait.Environment.RoomRelief, Assembly-CSharp",true);
            var target=Activator.CreateInstance(type,true);
            var build=(BuildRelief)type.GetMethod("Build",BindingFlags.Instance|BindingFlags.NonPublic)
                .CreateDelegate(typeof(BuildRelief),target);
            var mesh=new Mesh();
            try
            {
                // Metal lead under the near parapet head: both sides of the
                // doorway remain clear and no cable rises into the gameplay view.
                build(mesh,new Vector2(16,12),Array.Empty<Vector4>(),137,2);
                var vertices=mesh.vertices;
                var nearLead=mesh.GetTriangles(1).Select(i=>vertices[i]).Where(p=>p.z<-5.55f&&p.z>-5.80f&&p.y>.20f&&p.y<.47f).ToArray();
                Assert.That(nearLead.Length,Is.GreaterThan(24));
                Assert.That(nearLead.All(p=>Mathf.Abs(p.x)>1.1f),Is.True);
                Assert.That(nearLead.Select(p=>Mathf.Sign(p.x)).Distinct().Count(),Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        private static void VerifyClear(Mesh mesh, Vector2 size, Vector4[] cutouts)
        {
            Assert.That(mesh.vertexCount, Is.InRange(100, 8000));
            Assert.That(mesh.subMeshCount, Is.EqualTo(2));
            Assert.That(mesh.tangents.Length, Is.EqualTo(mesh.vertexCount));
            float x=size.x*.5f, z=size.y*.5f;
            foreach (Vector3 p in mesh.vertices)
            {
                if (Mathf.Abs(p.x)<=1.1f || (Mathf.Abs(p.x)>=x-.91f && Mathf.Abs(p.z)<=1.1f))
                    Assert.Fail("Obstructed doorway lane: "+p);
                foreach(var cut in cutouts)
                    if (p.x>cut.x+.002f && p.x<cut.z-.002f && p.z>cut.y+.002f && p.z<cut.w-.002f)
                        Assert.Fail("Relief extends over cutout: "+p+" / "+cut);
                if (p.z < -z+.5f && p.y> .75f)
                    Assert.Fail("Foreground occlusion: "+p);
            }
        }
    }
}
