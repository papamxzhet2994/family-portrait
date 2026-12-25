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
        [TestCase("hall-clock", "TallWardrobe")]
        [TestCase("playroom-rabbit", "ToyTrunk")]
        [TestCase("living-after", "GlassCoffeeTable")]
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
        [TestCase("gift-room", 4)]
        [TestCase("hall-shoes", 1)]
        [TestCase("hall-clock", 1)]
        [TestCase("keepsake-room", 2)]
        [TestCase("living-after", 6)]
        [TestCase("living-set", 5)]
        [TestCase("photo-event", 2)]
        [TestCase("photographs-wall", 5)]
        [TestCase("playroom-rabbit", 4)]
        [TestCase("playroom-truck", 4)]
        [TestCase("sonya-stacks", 6)]
        [TestCase("sonya-window", 6)]
        [TestCase("storage-stacks", 2)]
        [TestCase("televisions-single", 4)]
        [TestCase("televisions-twins", 3)]
        [TestCase("toys-corner", 3)]
        [TestCase("wardrobes", 2)]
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
                    Assert.That(visuals.All(v => v.parent.GetComponent<BoxCollider>() != null ||
                        v.parent.name == "WallRadiator" && v.parent.GetComponentsInChildren<Collider>(true).Length == 0), Is.True);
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
        public void CoffeeTableUsesASeparateTransparentPaneWithoutExtraCollider()
        {
            var prefab = Resources.Load<GameObject>("ChildhoodIFurniture/GlassCoffeeTable/Model");
            Assert.That(prefab, Is.Not.Null);
            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers.Length, Is.EqualTo(2));
            MeshRenderer pane = renderers.Single(r => r.name.Contains("Pane"));
            Material mat = pane.sharedMaterial;
            Assert.That(mat, Is.Not.Null);
            Assert.That(mat.renderQueue, Is.GreaterThanOrEqualTo(3000));
            Assert.That(mat.GetFloat("_Surface"), Is.EqualTo(1f));
            Assert.That(mat.GetFloat("_ZWrite"), Is.EqualTo(0f));
            Assert.That(mat.GetColor("_BaseColor").a, Is.InRange(.05f, .30f));
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
        }

        [Test]
        public void RadiatorKeepsTheOriginalVisualBoundsAndAddsNoCollider()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/sonya-window.prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive radiator test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Transform radiator = layout.GetComponentsInChildren<Transform>(true).First(t => t.name == "WallRadiator");
                Assert.That(radiator.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
                Vector3 position = radiator.localPosition, scale = radiator.localScale;
                Quaternion rotation = radiator.localRotation;
                var bounds = Art.GetMethod("TryBounds", Internal);
                object[] before = { radiator, default(Bounds) };
                Assert.That(bounds.Invoke(null, before), Is.EqualTo(true));
                Assert.That(Art.GetMethod("TryInstall", Internal).Invoke(null, new object[] { radiator.gameObject }), Is.EqualTo(true));
                object[] after = { radiator, default(Bounds) };
                Assert.That(bounds.Invoke(null, after), Is.EqualTo(true));
                Assert.That(Vector3.Distance(((Bounds)before[1]).size, ((Bounds)after[1]).size), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(((Bounds)before[1]).center, ((Bounds)after[1]).center), Is.LessThan(.001f));
                Assert.That(radiator.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
                Assert.That(radiator.localPosition, Is.EqualTo(position));
                Assert.That(radiator.localRotation, Is.EqualTo(rotation));
                Assert.That(radiator.localScale, Is.EqualTo(scale));
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("wardrobes", "TallWardrobe", "TallWardrobeOpen")]
        [TestCase("playroom-rabbit", "ToyTrunk", "ToyTrunkOpen")]
        [TestCase("playroom-truck", "ToyTrunk", "ToyTrunkOpen")]
        [TestCase("toys-corner", "ToyTrunk", "ToyTrunkOpen")]
        public void OpenedFurnitureUsesNewViewWithoutChangingColliderOrDuplicating(string room, string name, string resource)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive opened furniture test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                var props = layout.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == name && t.GetComponent<BoxCollider>() != null).ToArray();
                Assert.That(props.Length, Is.GreaterThan(0));
                var install = Art.GetMethod("TryInstall", Internal);
                var alternate = Art.GetMethod("TryShowAlternate", Internal);
                int colliderCount = layout.GetComponentsInChildren<Collider>(true).Length;
                foreach (var prop in props)
                {
                    Assert.That(alternate.Invoke(null, new object[] { prop, resource }), Is.EqualTo(false), "No authored closed holder: use legacy fallback");
                    Assert.That(install.Invoke(null, new object[] { prop.gameObject }), Is.EqualTo(true));
                    Transform closed = prop.Find("Authored furniture visual");
                    Assert.That(closed, Is.Not.Null);
                    var collider = prop.GetComponent<BoxCollider>();
                    Vector3 size = collider.size, center = collider.center;
                    Vector3 originalPosition = prop.localPosition, originalScale = prop.localScale;
                    Quaternion originalRotation = prop.localRotation;
                    if (name == "TallWardrobe")
                    {
                        Type stashType = Art.Assembly.GetType("FamilyPortrait.Childhood.WardrobeStash", true);
                        object stash = Activator.CreateInstance(stashType, BindingFlags.Instance | BindingFlags.NonPublic,
                            null, new object[] { prop }, null);
                        stashType.GetMethod("RestoreCheckpointUsed", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(stash, null);
                        Assert.That(stashType.GetProperty("CheckpointUsed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(stash), Is.EqualTo(true));
                    }
                    else
                    {
                        // The three interactive room templates contain both a play
                        // group with one lid slot and a toy-shelf group with two lid
                        // slots. Derive the expected set independently by authored
                        // anchor name and group-space height, not the runtime filter.
                        Transform group = prop.parent.parent;
                        var lidRenderers = group.Cast<Transform>()
                            .Where(t => t.name.Contains(" / Surface / ") && Mathf.Abs(t.localPosition.y - .493f) < .001f)
                            .SelectMany(t => t.GetComponentsInChildren<Renderer>(true)).ToArray();
                        Assert.That(lidRenderers.Length, Is.GreaterThan(0));
                        var unaffected = layout.GetComponentsInChildren<Renderer>(true)
                            .Where(r => r.transform != prop && !r.transform.IsChildOf(prop) && !lidRenderers.Contains(r))
                            .ToDictionary(r => r, r => r.enabled);
                        Type chestType = Art.Assembly.GetType("FamilyPortrait.Childhood.ToyChest", true);
                        var marker = new GameObject("Inactive toy chest test marker");
                        marker.transform.SetParent(holder.transform, false);
                        Component chest = marker.AddComponent(chestType);
                        const BindingFlags InstanceInternal = BindingFlags.Instance | BindingFlags.NonPublic;
                        chestType.GetMethod("Configure", InstanceInternal).Invoke(chest, new object[] { prop, false });
                        var restore = chestType.GetMethod("RestoreOpened", InstanceInternal);
                        restore.Invoke(chest, new object[] { false });
                        Assert.That(chestType.GetProperty("MedicineAvailable", InstanceInternal).GetValue(chest), Is.EqualTo(true));
                        Assert.That(lidRenderers.All(r => !r.enabled), Is.True, "Only the opened lid's loose toys disappear into the chest.");
                        Assert.That(unaffected.All(r => r.Key.enabled == r.Value), Is.True, "Neighboring decorations remain unchanged.");
                        int childCount = prop.childCount;
                        restore.Invoke(chest, new object[] { true });
                        Assert.That(chestType.GetProperty("Spent", InstanceInternal).GetValue(chest), Is.EqualTo(true));
                        Assert.That(prop.childCount, Is.EqualTo(childCount));
                    }
                    Transform opened = prop.Find(resource);
                    Assert.That(opened, Is.Not.Null);
                    Assert.That(opened.localScale, Is.EqualTo(closed.localScale));
                    Assert.That(opened.localPosition, Is.EqualTo(closed.localPosition));
                    Assert.That(closed.GetComponentsInChildren<MeshRenderer>(true).All(r => !r.enabled), Is.True);
                    Assert.That(opened.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.enabled), Is.True);
                    Assert.That(opened.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
                    Assert.That(prop.GetComponent<BoxCollider>(), Is.SameAs(collider));
                    Assert.That(collider.center, Is.EqualTo(center));
                    Assert.That(collider.size, Is.EqualTo(size));
                    Assert.That(prop.localPosition, Is.EqualTo(originalPosition));
                    Assert.That(prop.localRotation, Is.EqualTo(originalRotation));
                    Assert.That(prop.localScale, Is.EqualTo(originalScale));
                    int children = prop.childCount;
                    Assert.That(alternate.Invoke(null, new object[] { prop, resource }), Is.EqualTo(true));
                    Assert.That(prop.childCount, Is.EqualTo(children));
                }
                Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount));
            }
            finally { Object.DestroyImmediate(holder); }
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
