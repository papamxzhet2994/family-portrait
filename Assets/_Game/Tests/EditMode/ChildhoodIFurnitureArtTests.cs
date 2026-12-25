using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIFurnitureArtTests
    {
        private const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Art => Type.GetType(
            "FamilyPortrait.Environment.ChildhoodIFurnitureArt, Assembly-CSharp", true);

        [TestCase("living-set", "LowDivan")]
        [TestCase("living-set", "DeepArmchair")]
        [TestCase("sonya-stacks", "WritingDesk")]
        [TestCase("sonya-stacks", "DrawerChest")]
        [TestCase("sonya-stacks", "IronChildBed")]
        [TestCase("sonya-stacks", "BedsideCabinet")]
        [TestCase("exchange", "KitchenRoundTable")]
        [TestCase("exchange", "KitchenSpindleChair")]
        [TestCase("storage-stacks", "OpenBookcase")]
        [TestCase("living-after", "Sideboard")]
        [TestCase("televisions-single", "TelevisionStand")]
        [TestCase("sonya-window", "DeskSwivelChair")]
        public void ImportedFurnitureFitsExistingRoomColliderWithoutReplacingIt(string room, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive room test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Transform prop = layout.GetComponentsInChildren<Transform>(true).First(
                    t => t.name == name && t.GetComponent<BoxCollider>() != null);
                prop.gameObject.SetActive(true);
                BoxCollider collider = prop.GetComponent<BoxCollider>();
                var oldRenderers = prop.GetComponentsInChildren<MeshRenderer>(true);
                int colliderCount = layout.GetComponentsInChildren<Collider>(true).Length;
                Vector3 center = collider.center, size = collider.size;
                Vector3 position = prop.localPosition, scale = prop.localScale;
                Quaternion rotation = prop.localRotation;
                int layer = prop.gameObject.layer;
                var method = Art.GetMethod("TryInstall", Internal);

                Assert.That(method.Invoke(null, new object[] { prop.gameObject }), Is.EqualTo(true));
                var visual = prop.Find("Authored furniture visual");
                Assert.That(visual, Is.Not.Null);
                Assert.That(prop.GetComponent<BoxCollider>(), Is.SameAs(collider));
                Assert.That(collider.center, Is.EqualTo(center));
                Assert.That(collider.size, Is.EqualTo(size));
                Assert.That(collider.enabled, Is.True);
                Assert.That(prop.localPosition, Is.EqualTo(position));
                Assert.That(prop.localRotation, Is.EqualTo(rotation));
                Assert.That(prop.localScale, Is.EqualTo(scale));
                Assert.That(prop.gameObject.layer, Is.EqualTo(layer));
                Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount));

                Assert.That(oldRenderers.Length, Is.GreaterThan(0));
                Assert.That(oldRenderers.All(r => !r.enabled), Is.True);
                Assert.That(visual.GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThan(0));
                Assert.That(visual.GetComponentsInChildren<Collider>(true).Length, Is.Zero);

                // Recheck the actual imported renderer bounds in the unchanged legacy
                // local basis; the top surface, floor and collision footprint must match.
                Bounds fitted = default;
                bool first = true;
                foreach (MeshFilter filter in visual.GetComponentsInChildren<MeshFilter>(true))
                {
                    Bounds b = filter.sharedMesh.bounds;
                    Matrix4x4 toProp = prop.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; ++i)
                    {
                        Vector3 point = toProp.MultiplyPoint3x4(new Vector3(
                            (i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y,
                            (i & 4) == 0 ? b.min.z : b.max.z));
                        if (first) fitted = new Bounds(point, Vector3.zero);
                        else fitted.Encapsulate(point);
                        first = false;
                    }
                }
                Assert.That(first, Is.False);
                Assert.That(Vector3.Distance(fitted.center, center), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(fitted.size, size), Is.LessThan(.001f));
                int childCount = prop.childCount;
                Assert.That(method.Invoke(null, new object[] { prop.gameObject }), Is.EqualTo(true));
                Assert.That(prop.childCount, Is.EqualTo(childCount), "Prewarm/reuse must not duplicate furniture.");
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [TestCase("exchange", 4)]
        [TestCase("gift-room", 3)]
        [TestCase("hall-shoes", 1)]
        [TestCase("keepsake-room", 2)]
        [TestCase("living-after", 5)]
        [TestCase("living-set", 4)]
        [TestCase("photo-event", 2)]
        [TestCase("photographs-wall", 4)]
        [TestCase("playroom-rabbit", 2)]
        [TestCase("playroom-truck", 2)]
        [TestCase("sonya-stacks", 6)]
        [TestCase("sonya-window", 5)]
        [TestCase("storage-stacks", 1)]
        [TestCase("televisions-single", 4)]
        [TestCase("televisions-twins", 3)]
        [TestCase("toys-corner", 1)]
        [TestCase("wardrobes", 1)]
        public void RoomDressingInstallsTheExpectedFurnitureBeforeRoomActivation(string room, int expected)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive room dressing test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                Assert.That(dressing, Is.Not.Null);
                var apply = dressingType.GetMethod("Apply");
                var install = dressingType.GetMethod("InstallChildhoodIFurniture",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                int colliderCount = layout.GetComponentsInChildren<Collider>(true).Length;
                foreach (int seed in new[] { 0, 42, -173 })
                {
                    apply.Invoke(dressing, new object[] { seed, null });
                    install.Invoke(dressing, null);
                    var visuals = layout.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.name == "Authored furniture visual").ToArray();
                    Assert.That(visuals.Length, Is.EqualTo(expected), room + " seed " + seed);
                    Assert.That(visuals.All(v => v.parent.GetComponent<BoxCollider>() != null), Is.True);
                    Assert.That(visuals.Select(v => v.parent).Distinct().Count(), Is.EqualTo(expected));
                    Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount));
                }
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void FitRejectsAxisAndScaleMistakesButAcceptsSmallAuthoredTolerance()
        {
            var method = Art.GetMethod("TryFit", Internal);
            var target = new Bounds(new Vector3(0, -.005f, .4275f), new Vector3(1.66f, .83f, .855f));
            var source = new Bounds(new Vector3(.01f, 0, .426f), new Vector3(1.64f, .82f, .852f));
            object[] args = { source, target, Vector3.zero, Vector3.zero };
            Assert.That(method.Invoke(null, args), Is.EqualTo(true));
            Vector3 scale = (Vector3)args[2], position = (Vector3)args[3];
            Assert.That(Vector3.Distance(Vector3.Scale(source.size, scale), target.size), Is.LessThan(.0001f));
            Assert.That(Vector3.Distance(Vector3.Scale(source.center, scale) + position, target.center), Is.LessThan(.0001f));

            bool Fit(Bounds b) => (bool)method.Invoke(null, new object[] { b, target, Vector3.zero, Vector3.zero });
            Assert.That(Fit(new Bounds(Vector3.zero, target.size * .01f)), Is.False);
            Assert.That(Fit(new Bounds(Vector3.zero, target.size * 100f)), Is.False);
            Assert.That(Fit(new Bounds(target.center, new Vector3(.83f, 1.66f, .855f))), Is.False);
            Assert.That(Fit(new Bounds(target.center + Vector3.right * 2f, target.size)), Is.False);
        }
    }
}
