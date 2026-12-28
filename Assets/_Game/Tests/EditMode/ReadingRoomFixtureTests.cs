using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    // Tests the actual imported mesh materials, placement and scope. No
    // extra real light or collision geometry is added by these practicals.
    public sealed class ReadingRoomFixtureTests
    {
        private const string SchoolRoot = "Assets/_Game/Floors/SchoolI/";
        private const string LampName = "Reading practical: desk lamp";
        private const string RugName = "Reading practical: worn woven rug";

        [TestCase("school1-reading-room", true)]
        [TestCase("school1-reading-room-shape", false)]
        public void ReadingPracticalsUseExistingDeskAndReplaceOnlyActualRug(string id, bool hasRug)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SchoolRoot + "Rooms/" + id + ".prefab");
            Assert.That(prefab, Is.Not.Null, id);
            var lamp = prefab.transform.Find(LampName);
            Assert.That(lamp, Is.Not.Null, id);
            var lampMesh = lamp.GetComponent<MeshFilter>().sharedMesh;
            var lampRenderer = lamp.GetComponent<MeshRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(lampMesh), Is.EqualTo(SchoolRoot + "Art/reading-room-desk-lamp.asset"));
            Assert.That(lampRenderer.sharedMaterials.Length, Is.EqualTo(lampMesh.subMeshCount));
            Assert.That(lampRenderer.sharedMaterials.Select(material => material.name), Does.Contain("enamel"));
            Assert.That(lampRenderer.sharedMaterials.Select(material => material.name), Does.Contain("paper"));
            Assert.That(lamp.GetComponentsInChildren<Light>(true), Is.Empty);
            Assert.That(lamp.GetComponentsInChildren<Collider>(true), Is.Empty);

            // The authored station exists in both the rectangular and shaped
            // room. The mesh contains real base, neck, shade and diffuser.
            var eastDesk = prefab.GetComponentsInChildren<BoxCollider>(true)
                .Single(box => box.name == "School prop: double-desk" && box.transform.localPosition.x > 0f);
            var desk = new Bounds(eastDesk.transform.localPosition + eastDesk.center, eastDesk.size);
            var fixture = lampMesh.bounds;
            Assert.That(fixture.min.y, Is.EqualTo(.759f).Within(.002f));
            Assert.That(fixture.min.y, Is.EqualTo(desk.max.y).Within(.003f));
            Assert.That(fixture.max.y, Is.InRange(1.25f, 1.32f));
            Assert.That(fixture.min.x, Is.GreaterThan(desk.min.x));
            Assert.That(fixture.max.x, Is.LessThan(4.54f), "book stack clearance");
            Assert.That(fixture.min.z, Is.GreaterThan(desk.min.z));
            Assert.That(fixture.max.z, Is.LessThan(desk.max.z));

            var originalArt = prefab.transform.Find("School architecture and furniture");
            var originalRenderer = originalArt.GetComponent<MeshRenderer>();
            Assert.That(originalRenderer.sharedMaterials.Length, Is.EqualTo(originalArt.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
            Assert.That(originalRenderer.sharedMaterials.Select(material => material.name), Does.Not.Contain("felt"),
                "old flat rug must not survive beneath the new one");

            var rug = prefab.transform.Find(RugName);
            Assert.That(rug != null, Is.EqualTo(hasRug), id);
            if (!hasRug)
                return;
            var rugMesh = rug.GetComponent<MeshFilter>().sharedMesh;
            var rugRenderer = rug.GetComponent<MeshRenderer>();
            Assert.That(rugRenderer.sharedMaterials.Length, Is.EqualTo(rugMesh.subMeshCount));
            Assert.That(rugMesh.subMeshCount, Is.EqualTo(1));
            Assert.That(rugRenderer.sharedMaterial.name, Is.EqualTo("readingRoomRug"));
            Assert.That(rugRenderer.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(rugMesh.vertexCount, Is.GreaterThan(500), "woven edge and tassels are real geometry");
            Assert.That(rugMesh.bounds.min.y, Is.GreaterThan(.025f));
            Assert.That(rugMesh.bounds.max.y, Is.LessThan(.06f));
            Assert.That(rugMesh.bounds.center.z, Is.EqualTo(-2.41f).Within(.08f));
            Assert.That(rugMesh.bounds.size.x, Is.InRange(3.75f, 4.12f));
            Assert.That(rugMesh.bounds.size.z, Is.InRange(1.95f, 2.19f));
            Assert.That(rug.GetComponentsInChildren<Collider>(true), Is.Empty, "combat floor remains free");
            Assert.That(rug.GetComponentsInChildren<Light>(true), Is.Empty);
        }

        [Test]
        public void ReadingPracticalsAreNotAddedToAnyOtherSchoolRoom()
        {
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            Assert.That(catalog, Is.Not.Null);
            foreach (var room in catalog.Templates)
            {
                bool reading = room.Identifier == "school1-reading-room";
                Assert.That(room.Environment.transform.Find(LampName) != null, Is.EqualTo(reading), room.Identifier);
                Assert.That(room.Environment.transform.Find(RugName) != null, Is.EqualTo(reading), room.Identifier);
                if (room.ShapeEnvironment != null)
                {
                    Assert.That(room.ShapeEnvironment.transform.Find(LampName) != null, Is.EqualTo(reading), room.Identifier + " shape");
                    Assert.That(room.ShapeEnvironment.transform.Find(RugName), Is.Null, room.Identifier + " shape");
                }
            }
        }
    }
}
