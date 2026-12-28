using System;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolWallHardwareTests
    {
        [Test]
        public void PeriodHardwareUsesExistingMaterialsAndSafeRearWallPlacements()
        {
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            Assert.That(catalog, Is.Not.Null);
            var hardware = Type.GetType("FamilyPortrait.Environment.SchoolWallHardware, Assembly-CSharp", true);
            var apply = hardware.GetMethod("Apply", BindingFlags.Static | BindingFlags.Public);
            int speakers = 0, bells = 0;
            foreach (var template in catalog.Templates)
            {
                Verify(template.Environment, template.Identifier, template.RoomSize, false);
                if (template.SchoolFormatEnvironment)
                    Verify(template.SchoolFormatEnvironment, template.Identifier, template.SchoolFormatSize, false);
                if (template.ShapeEnvironment)
                    Verify(template.ShapeEnvironment, template.Identifier, template.RoomSize, true);
            }
            Assert.That(speakers, Is.GreaterThanOrEqualTo(5));
            Assert.That(bells, Is.GreaterThanOrEqualTo(6));

            void Verify(GameObject prefab, string id, Vector2 dimensions, bool shape)
            {
                var room = UnityEngine.Object.Instantiate(prefab);
                room.SetActive(false);
                try
                {
                    int colliders = room.GetComponentsInChildren<Collider>(true).Length;
                    int lights = room.GetComponentsInChildren<Light>(true).Length;
                    apply.Invoke(null, new object[] {room.transform,id,dimensions,shape});
                    apply.Invoke(null, new object[] {room.transform,id,dimensions,shape});
                    var instance = room.transform.Find("School - period wall hardware");
                    if (shape) { Assert.That(instance, Is.Null); return; }
                    if (!instance) return;
                    Assert.That(room.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliders));
                    Assert.That(room.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(lights));
                    int count = 0;
                    foreach (Transform child in room.transform) if (child.name == instance.name) count++;
                    Assert.That(count, Is.EqualTo(1));
                    var mesh = instance.GetComponent<MeshFilter>().sharedMesh;
                    var bounds = mesh.bounds;
                    bounds.center += instance.localPosition;
                    Assert.That(bounds.min.y, Is.GreaterThan(1.95f));
                    Assert.That(bounds.max.y, Is.LessThan(2.49f));
                    Assert.That(bounds.max.z, Is.LessThan(dimensions.y*.5f));
                    Assert.That(bounds.min.z, Is.GreaterThan(dimensions.y*.5f-.55f));
                    Assert.That(Mathf.Abs(bounds.center.x)-bounds.extents.x, Is.GreaterThan(1.95f));
                    Assert.That(Mathf.Abs(bounds.center.x)+bounds.extents.x, Is.LessThan(dimensions.x*.5f-.1f));
                    Assert.That(mesh.subMeshCount, Is.EqualTo(3));
                    Assert.That(mesh.vertexCount, Is.LessThan(4000));
                    Vector3[] v=mesh.vertices;
                    Vector3[] n=mesh.normals;
                    var uv=mesh.uv;
                    for (int sub=0; sub<mesh.subMeshCount; sub++)
                    {
                        var indices=mesh.GetTriangles(sub);
                        Assert.That(indices.Length, Is.GreaterThan(0));
                        for(int i=0;i<indices.Length;i+=3)
                        {
                            int a=indices[i],b=indices[i+1],c=indices[i+2];
                            Vector3 cross=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                            Assert.That(cross.sqrMagnitude, Is.GreaterThan(1e-14f));
                            Assert.That(Vector3.Dot(cross,n[a]), Is.GreaterThan(0f));
                            Vector2 q=uv[b]-uv[a],r=uv[c]-uv[a];
                            Assert.That(Mathf.Abs(q.x*r.y-q.y*r.x), Is.GreaterThan(1e-10f));
                        }
                    }
                    var materials=instance.GetComponent<MeshRenderer>().sharedMaterials;
                    Assert.That(materials[0].name, Is.EqualTo("enamel"));
                    Assert.That(materials[1].name, Is.EqualTo("metal"));
                    Assert.That(materials[2].name, Is.EqualTo("ink"));
                    if (mesh.name.Contains("bell")) bells++; else speakers++;
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
        }
    }
}
