using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace FamilyPortrait.Tests
{
    // Tests the imported room dressing, not just the offline placement script.
    public sealed class ReadingRoomFurnitureTests
    {
        private const string SchoolRoot = "Assets/_Game/Floors/SchoolI/";
        private const string Annex = "Reading annex furniture";

        [TestCase("school1-reading-room")]
        [TestCase("school1-reading-room-shape")]
        public void AnnexAddsTallFilledShelvesWithoutObstructingDoorOrCombatLane(string id)
        {
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(SchoolRoot + "Rooms/" + id + ".prefab");
            Assert.That(room, Is.Not.Null);
            var art = room.transform.Find(Annex);
            Assert.That(art, Is.Not.Null);
            var mesh = art.GetComponent<MeshFilter>().sharedMesh;
            var renderer = art.GetComponent<MeshRenderer>();
            Assert.That(mesh, Is.Not.Null);
            Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(mesh.subMeshCount));
            Assert.That(renderer.sharedMaterials.Select(material => material.name), Does.Contain("paper"));
            Assert.That(mesh.bounds.max.y, Is.InRange(2.4f, 2.8f));
            Assert.That(mesh.bounds.min.z, Is.GreaterThan(3.1f));
            Assert.That(mesh.bounds.max.z, Is.LessThan(5.7f));

            var annex = room.GetComponentsInChildren<BoxCollider>(true)
                .Where(box => box.name.StartsWith("Reading annex: ")).ToArray();
            Assert.That(annex.Length, Is.EqualTo(4));
            var shelves = annex.Where(box => box.name.EndsWith("tall filled shelf")).ToArray();
            Assert.That(shelves.Length, Is.EqualTo(3));
            Assert.That(shelves.All(box => box.size.y > 2.3f && box.size.y < 2.8f), Is.True);
            Assert.That(annex.Count(box => box.name.EndsWith("fallen chair")), Is.EqualTo(1));
            Bounds BoundsFor(BoxCollider box) => new Bounds(box.transform.localPosition + box.center, box.size);
            var old = room.GetComponentsInChildren<BoxCollider>(true)
                .Where(box => box.transform.parent == room.transform && !box.name.StartsWith("Reading annex: ")).ToArray();
            foreach (var box in annex)
            {
                Bounds bounds = BoundsFor(box);
                // Keep both north door and the full central fight strip free.
                Assert.That(Mathf.Abs(bounds.center.x) - bounds.extents.x, Is.GreaterThan(2f));
                Assert.That(bounds.min.z, Is.GreaterThan(3.1f));
                Assert.That(bounds.max.z, Is.LessThan(5.7f));
                Assert.That(old.Any(other => BoundsFor(other).Intersects(bounds)), Is.False, box.name);
                if (id.EndsWith("-shape"))
                    Assert.That(bounds.min.x, Is.GreaterThan(-4f), "northwest shape notch");
            }
        }

        [Test]
        public void AddedFurnitureIsExclusiveToReadingRoom()
        {
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            Assert.That(catalog, Is.Not.Null);
            foreach (var room in catalog.Templates)
            {
                bool shouldHaveAnnex = room.Identifier == "school1-reading-room";
                Assert.That(room.Environment.transform.Find(Annex) != null, Is.EqualTo(shouldHaveAnnex), room.Identifier);
                if (room.ShapeEnvironment != null)
                    Assert.That(room.ShapeEnvironment.transform.Find(Annex) != null, Is.EqualTo(shouldHaveAnnex), room.Identifier + " shape");
            }
        }
    }
}
