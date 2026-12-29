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

        [Test]
        public void FamilySlideProjectorLightKeepsPhotoAndPhysicalFootprints()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/photo-event.prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Photo event projection fixture");
            holder.SetActive(false);
            try
            {
                var room = Object.Instantiate(prefab, holder.transform);
                var dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                var dressing = room.GetComponentInChildren(dressingType, true);
                dressingType.GetMethod("Apply").Invoke(dressing, new object[] { 42, null });
                dressingType.GetMethod("InstallChildhoodIFurniture", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(dressing, null);
                int count = room.GetComponentsInChildren<Collider>(true).Length;
                var screen = room.GetComponentsInChildren<Transform>(true).First(t => t.name == "FamilySlideScreen" &&
                    t.Find("Authored furniture visual"));
                var photo = screen.Find("Authored furniture visual").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
                var type = Art.Assembly.GetType("FamilyPortrait.Environment.FamilySlideProjectorLight", true);
                var install = type.GetMethod("Install", Internal);
                install.Invoke(null, new object[] { room.transform });
                install.Invoke(null, new object[] { room.transform });
                var effect = room.transform.Find("Family slide projection");
                Assert.That(effect, Is.Not.Null);
                Assert.That(room.GetComponentsInChildren(type, true).Length, Is.EqualTo(1));
                Assert.That(effect.GetComponent<MeshRenderer>().sharedMaterial.shader.name,
                    Is.EqualTo("FamilyPortrait/MemoryProjectorBeam"));
                Assert.That(effect.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(16));
                Assert.That(room.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(count));
                Assert.That(effect.GetComponentsInChildren<Light>(true), Is.Empty);
                Assert.That(screen.Find("Authored furniture visual").GetComponentInChildren<MeshRenderer>(true).sharedMaterial, Is.SameAs(photo));
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("storage-stacks", "MilkCrate")]
        [TestCase("storage-paper", "MilkCrate")]
        [TestCase("wardrobes", "LeaningWardrobe")]
        [TestCase("storage-stacks", "MetalToolbox")]
        [TestCase("exchange", "MetalToolbox")]
        [TestCase("televisions-single", "TapeEditingConsole")]
        [TestCase("storage-stacks", "CanisterVacuum")]
        [TestCase("photo-event", "FamilySlideScreen")]
        [TestCase("photo-event", "SlideProjectorCart")]
        [TestCase("wardrobes", "TwistedChildBed")]
        [TestCase("hall-shoes", "HardshellSuitcase")]
        [TestCase("wardrobes", "HardshellSuitcase")]
        [TestCase("lost-corner", "HardshellSuitcase")]
        [TestCase("curse-faded-mirror", "HardshellSuitcase")]
        [TestCase("hall-shoes", "KenneyLowBench")]
        [TestCase("hall-clock", "KenneyLowBench")]
        [TestCase("playroom-truck", "KenneyTableclothTable")]
        [TestCase("playroom-rabbit", "KenneyTableclothTable")]
        [TestCase("toys-corner", "KenneyTableclothTable")]
        [TestCase("living-set", "KenneyLowBookcase")]
        [TestCase("sonya-stacks", "KenneyLowBookcase")]
        [TestCase("sonya-window", "KenneyLowBookcase")]
        [TestCase("photographs-wall", "KenneyTableclothTable")]
        [TestCase("photographs-wall", "KenneyLowBookcase")]
        [TestCase("televisions-single", "KenneyLowBench")]
        [TestCase("televisions-twins", "KenneyLowBench")]
        [TestCase("wardrobes", "KenneyLowBookcase")]
        [TestCase("gift-room", "KenneyTableclothTable")]
        [TestCase("keepsake-room", "KenneyTableclothTable")]
        [TestCase("photo-event", "KenneyTableclothTable")]
        [TestCase("storage-paper", "KenneyBathtub")]
        [TestCase("storage-paper", "KenneyWashbasin")]
        [TestCase("storage-stacks", "KenneyWasher")]
        [TestCase("living-after", "KenneyStove")]
        [TestCase("exchange", "KenneyStove")]
        [TestCase("living-after", "KenneyKitchenSink")]
        [TestCase("exchange", "KenneyKitchenSink")]
        [TestCase("living-after", "KenneyKitchenDrawers")]
        [TestCase("exchange", "KenneyKitchenDrawers")]
        [TestCase("living-after", "KenneyFridge")]
        [TestCase("exchange", "KenneyFridge")]
        [TestCase("toys-corner", "KenneyBunkBed")]
        [TestCase("challenge-rehearsal", "PuppetBooth")]
        [TestCase("playroom-truck", "PuppetBooth")]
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
        [TestCase("hall-shoes", "ShoeBench")]
        [TestCase("keepsake-room", "VanityTable")]
        [TestCase("playroom-rabbit", "StepStool")]
        [TestCase("challenge-rehearsal", "FoldingCampChair")]
        [TestCase("photographs-wall", "CornerDisplayCabinet")]
        [TestCase("storage-paper", "SchoolLocker")]
        [TestCase("storage-paper", "LaundryHamper")]
        [TestCase("storage-stacks", "LaundryHamper")]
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

        [TestCase("challenge-rehearsal", 4)]
        [TestCase("exchange", 10)]
        [TestCase("gift-room", 5)]
        [TestCase("hall-shoes", 6)]
        [TestCase("hall-clock", 5)]
        [TestCase("keepsake-room", 5)]
        [TestCase("living-after", 11)]
        [TestCase("living-set", 6)]
        [TestCase("photo-event", 5)]
        [TestCase("photographs-wall", 8)]
        [TestCase("playroom-rabbit", 6)]
        [TestCase("playroom-truck", 6)]
        [TestCase("sonya-stacks", 7)]
        [TestCase("sonya-window", 9)]
        [TestCase("storage-stacks", 7)]
        [TestCase("storage-paper", 7)]
        [TestCase("televisions-single", 6)]
        [TestCase("televisions-twins", 5)]
        [TestCase("toys-corner", 5)]
        [TestCase("wardrobes", 6)]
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
                        (v.parent.name == "WallRadiator" || v.parent.name == "WallCoatRack") &&
                        v.parent.GetComponentsInChildren<Collider>(true).Length == 0), Is.True);
                    Assert.That(visuals.Select(v => v.parent).Distinct().Count(), Is.EqualTo(expected));
                    Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount));
                }
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        private static bool IsElectronics(Transform prop) =>
            prop.name is "PocketRadio" or "FilmCamera" or "StereoSpeaker" or "CassetteRecorder" or
                "RotaryTelephone" or "TapeBoombox" or "DesktopMonitor" or "DesktopTower" or
                "TypewriterKeyboard" or "BallMouse";

        private static bool IsToy(Transform prop) =>
            prop.name is "WoodBuildingBlocks" or "TinToyRobot" or "ToyDrum" or "ToyPiano" or "PlushFox" or "StackingRings" or
                "RagDoll" or "SockRabbit" or "WoodToyTrain" or "ToyDumpTruck" or "BoardGame";

        private static bool IsHousehold(Transform prop) =>
            prop.name is "EnamelKettle" or "SoupPot" or "PottedAloe" or "EnamelMug";

        private static bool IsDecor(Transform prop) =>
            prop.name is "PleatedFloorLamp" or "AngleDeskLamp" or "MountedFamilyPhoto" or
                "PendulumClock" or "WallCalendar";

        private static bool IsPersonal(Transform prop) =>
            prop.name is "FamilyAlbum" or "OpenDiary" or "Satchel" or "SplitPhotoFrame" or "EmptyPictureFrame";

        private static bool IsThinProp(Transform prop) =>
            prop.name is "BraidedRoundMat" or "LivingRoomRug" or "EntryRunner" or "NewspaperSheets" or "Eyeglasses";

        private static bool IsStorageProp(Transform prop) =>
            prop.name is "KenneyOpenBox" or "KenneyClosedBox" or "KenneySchoolbooks" or "HairBow" or "RecordSleeve";

        private static bool IsUtilityProp(Transform prop) =>
            prop.name is "PowerStrip" or "FoldedBlankets" or "FlowerJar" or "AddressBook" or "Flashlight";

        [TestCase("curse-faded-mirror", 1, "utility")]
        [TestCase("gift-room", 3, "utility")]
        [TestCase("hall-clock", 1, "utility")]
        [TestCase("hall-shoes", 1, "utility")]
        [TestCase("keepsake-room", 3, "utility")]
        [TestCase("living-set", 1, "utility")]
        [TestCase("lost-corner", 1, "utility")]
        [TestCase("photo-event", 2, "utility")]
        [TestCase("photographs-wall", 3, "utility")]
        [TestCase("playroom-rabbit", 2, "utility")]
        [TestCase("playroom-truck", 2, "utility")]
        [TestCase("sonya-stacks", 3, "utility")]
        [TestCase("sonya-window", 4, "utility")]
        [TestCase("storage-paper", 1, "utility")]
        [TestCase("storage-stacks", 2, "utility")]
        [TestCase("televisions-single", 4, "utility")]
        [TestCase("televisions-twins", 4, "utility")]
        [TestCase("wardrobes", 3, "utility")]
        [TestCase("curse-faded-mirror", 4, "storage")]
        [TestCase("exchange", 2, "storage")]
        [TestCase("gift-room", 4, "storage")]
        [TestCase("hall-clock", 1, "storage")]
        [TestCase("hall-shoes", 2, "storage")]
        [TestCase("keepsake-room", 2, "storage")]
        [TestCase("living-after", 2, "storage")]
        [TestCase("living-set", 3, "storage")]
        [TestCase("lost-corner", 4, "storage")]
        [TestCase("photo-event", 3, "storage")]
        [TestCase("photographs-wall", 5, "storage")]
        [TestCase("playroom-rabbit", 4, "storage")]
        [TestCase("playroom-truck", 3, "storage")]
        [TestCase("sonya-stacks", 5, "storage")]
        [TestCase("sonya-window", 3, "storage")]
        [TestCase("storage-paper", 2, "storage")]
        [TestCase("storage-stacks", 2, "storage")]
        [TestCase("televisions-single", 4, "storage")]
        [TestCase("televisions-twins", 5, "storage")]
        [TestCase("toys-corner", 3, "storage")]
        [TestCase("wardrobes", 4, "storage")]
        [TestCase("challenge-rehearsal", 2, "thin")]
        [TestCase("curse-faded-mirror", 2, "thin")]
        [TestCase("exchange", 3, "thin")]
        [TestCase("gift-room", 3, "thin")]
        [TestCase("hall-clock", 4, "thin")]
        [TestCase("hall-shoes", 2, "thin")]
        [TestCase("keepsake-room", 4, "thin")]
        [TestCase("living-after", 3, "thin")]
        [TestCase("living-set", 3, "thin")]
        [TestCase("lost-corner", 2, "thin")]
        [TestCase("photo-event", 4, "thin")]
        [TestCase("photographs-wall", 6, "thin")]
        [TestCase("playroom-rabbit", 3, "thin")]
        [TestCase("playroom-truck", 1, "thin")]
        [TestCase("sonya-stacks", 3, "thin")]
        [TestCase("sonya-window", 2, "thin")]
        [TestCase("storage-paper", 5, "thin")]
        [TestCase("storage-stacks", 3, "thin")]
        [TestCase("televisions-single", 3, "thin")]
        [TestCase("televisions-twins", 5, "thin")]
        [TestCase("toys-corner", 2, "thin")]
        [TestCase("wardrobes", 3, "thin")]
        [TestCase("curse-faded-mirror", 3, "personal")]
        [TestCase("gift-room", 1, "personal")]
        [TestCase("hall-clock", 2, "personal")]
        [TestCase("hall-shoes", 2, "personal")]
        [TestCase("keepsake-room", 4, "personal")]
        [TestCase("living-after", 2, "personal")]
        [TestCase("living-set", 3, "personal")]
        [TestCase("lost-corner", 3, "personal")]
        [TestCase("photo-event", 4, "personal")]
        [TestCase("photographs-wall", 9, "personal")]
        [TestCase("sonya-stacks", 2, "personal")]
        [TestCase("sonya-window", 2, "personal")]
        [TestCase("televisions-single", 1, "personal")]
        [TestCase("televisions-twins", 1, "personal")]
        [TestCase("wardrobes", 2, "personal")]
        [TestCase("exchange", 1, "decor")]
        [TestCase("hall-clock", 1, "decor")]
        [TestCase("hall-shoes", 1, "decor")]
        [TestCase("keepsake-room", 2, "decor")]
        [TestCase("living-after", 2, "decor")]
        [TestCase("living-set", 2, "decor")]
        [TestCase("photo-event", 3, "decor")]
        [TestCase("photographs-wall", 7, "decor")]
        [TestCase("playroom-rabbit", 3, "decor")]
        [TestCase("sonya-stacks", 1, "decor")]
        [TestCase("sonya-window", 1, "decor")]
        [TestCase("photo-event", 1, "household")]
        [TestCase("keepsake-room", 1, "household")]
        [TestCase("wardrobes", 1, "household")]
        [TestCase("exchange", 4, "household")]
        [TestCase("sonya-stacks", 1, "household")]
        [TestCase("living-after", 5, "household")]
        [TestCase("photographs-wall", 3, "household")]
        [TestCase("living-set", 3, "household")]
        [TestCase("sonya-window", 1, "household")]
        [TestCase("challenge-rehearsal", 2, "toy")]
        [TestCase("gift-room", 11, "toy")]
        [TestCase("living-set", 1, "toy")]
        [TestCase("photographs-wall", 1, "toy")]
        [TestCase("playroom-rabbit", 19, "toy")]
        [TestCase("playroom-truck", 16, "toy")]
        [TestCase("sonya-stacks", 1, "toy")]
        [TestCase("sonya-window", 1, "toy")]
        [TestCase("toys-corner", 19, "toy")]
        [TestCase("wardrobes", 1, "toy")]
        [TestCase("televisions-single", 8, "electronics")]
        [TestCase("photo-event", 3, "electronics")]
        [TestCase("keepsake-room", 4, "electronics")]
        [TestCase("wardrobes", 3, "electronics")]
        [TestCase("gift-room", 3, "electronics")]
        [TestCase("sonya-stacks", 14, "electronics")]
        [TestCase("living-after", 6, "electronics")]
        [TestCase("photographs-wall", 7, "electronics")]
        [TestCase("televisions-twins", 6, "electronics")]
        [TestCase("playroom-rabbit", 2, "electronics")]
        [TestCase("living-set", 5, "electronics")]
        [TestCase("sonya-window", 9, "electronics")]
        [TestCase("playroom-truck", 2, "electronics")]
        public void PropsPreserveSelectedVariantsAndOriginalBounds(string room, int candidates, string category)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive prop test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                var apply = dressingType.GetMethod("Apply");
                var install = dressingType.GetMethod("InstallChildhoodIFurniture",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var measure = Art.GetMethod("TryBounds", Internal);
                string visualName = category == "toy" ? "Authored toy visual" : category == "household" ?
                    "Authored household visual" : category == "decor" ? "Authored lighting and wall visual" :
                    category == "personal" ? "Authored personal visual" : category == "thin" ?
                    "Authored textile and small detail visual" : category == "storage" ?
                    "Authored storage and paper visual" : category == "utility" ?
                    "Authored utility visual" : "Authored electronics visual";
                var props = layout.GetComponentsInChildren<Transform>(true).Where(t => category == "toy" ? IsToy(t) :
                    category == "household" ? IsHousehold(t) : category == "decor" ? IsDecor(t) :
                    category == "personal" ? IsPersonal(t) : category == "thin" ? IsThinProp(t) :
                    category == "storage" ? IsStorageProp(t) : category == "utility" ? IsUtilityProp(t) : IsElectronics(t)).ToArray();
                Assert.That(props.Length, Is.EqualTo(candidates));
                var original = props.ToDictionary(t => t, t =>
                {
                    bool active = t.gameObject.activeSelf;
                    t.gameObject.SetActive(true);
                    var args = new object[] { t, default(Bounds) };
                    Assert.That(measure.Invoke(null, args), Is.EqualTo(true));
                    t.gameObject.SetActive(active);
                    return (position: t.localPosition, rotation: t.localRotation, scale: t.localScale,
                        bounds: (Bounds)args[1], renderers: t.GetComponentsInChildren<MeshRenderer>(true));
                });
                int colliderCount = layout.GetComponentsInChildren<Collider>(true).Length;
                var lights = layout.GetComponentsInChildren<Light>(true).ToDictionary(l => l, l =>
                    (position: l.transform.localPosition, rotation: l.transform.localRotation,
                     color: l.color, intensity: l.intensity, range: l.range, shadows: l.shadows,
                     type: l.type, enabled: l.enabled));
                var seen = new System.Collections.Generic.HashSet<Transform>();
                foreach (int seed in Enumerable.Range(-32, 64))
                {
                    apply.Invoke(dressing, new object[] { seed, null });
                    var selected = props.ToDictionary(t => t, t => t.gameObject.activeSelf);
                    // Repeating the same seed must not change the choices or duplicate models.
                    install.Invoke(dressing, null);
                    apply.Invoke(dressing, new object[] { seed, null });
                    install.Invoke(dressing, null);
                    foreach (var t in props)
                    {
                        Assert.That(t.gameObject.activeSelf, Is.EqualTo(selected[t]));
                        Assert.That(t.localPosition, Is.EqualTo(original[t].position));
                        Assert.That(t.localRotation, Is.EqualTo(original[t].rotation));
                        Assert.That(t.localScale, Is.EqualTo(original[t].scale));
                        Assert.That(t.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
                        if (!selected[t]) continue;
                        seen.Add(t);
                        var model = t.Find(visualName);
                        Assert.That(model, Is.Not.Null, room + " seed " + seed);
                        Assert.That(t.Cast<Transform>().Count(c => c.name == visualName), Is.EqualTo(1));
                        Assert.That(original[t].renderers.All(r => !r.enabled), Is.True);
                        var measured = new object[] { t, default(Bounds) };
                        Assert.That(measure.Invoke(null, measured), Is.EqualTo(true));
                        Assert.That(Vector3.Distance(((Bounds)measured[1]).size, original[t].bounds.size), Is.LessThan(.001f));
                        Assert.That(Vector3.Distance(((Bounds)measured[1]).center, original[t].bounds.center), Is.LessThan(.001f));
                    }
                    Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount));
                    Assert.That(layout.GetComponentsInChildren<Light>(true), Is.EquivalentTo(lights.Keys));
                    foreach (var pair in lights)
                    {
                        Light light = pair.Key;
                        var before = pair.Value;
                        Assert.That(light.transform.localPosition, Is.EqualTo(before.position));
                        Assert.That(light.transform.localRotation, Is.EqualTo(before.rotation));
                        Assert.That(light.color, Is.EqualTo(before.color));
                        Assert.That(light.intensity, Is.EqualTo(before.intensity));
                        Assert.That(light.range, Is.EqualTo(before.range));
                        Assert.That(light.shadows, Is.EqualTo(before.shadows));
                        Assert.That(light.type, Is.EqualTo(before.type));
                        Assert.That(light.enabled, Is.EqualTo(before.enabled));
                    }
                }
                Assert.That(seen.Count, Is.EqualTo(candidates), "All candidate models should be seen across seeds.");
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("televisions-single")]
        [TestCase("televisions-twins")]
        public void NewElectricalFaultVisualLeavesItsOriginalWarningHostUntouched(string room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive cord test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                Type faultType = Art.Assembly.GetType("FamilyPortrait.Environment.ChildhoodElectricalFault", true);
                Component fault = layout.GetComponentsInChildren(faultType, true).Single();
                Assert.That(fault.name, Is.EqualTo("Damaged extension cord"));
                Transform strip = fault.transform.Find("PowerStrip");
                Assert.That(strip, Is.Not.Null);
                var meshFilter = fault.GetComponent<MeshFilter>();
                var renderer = fault.GetComponent<MeshRenderer>();
                Assert.That(meshFilter, Is.Not.Null);
                Assert.That(renderer, Is.Not.Null);
                var originalMesh = meshFilter.sharedMesh;
                var originalMaterials = renderer.sharedMaterials;
                bool rendererEnabled = renderer.enabled;
                var savedFault = EditorJsonUtility.ToJson(fault);
                var position = fault.transform.localPosition;
                var rotation = fault.transform.localRotation;
                var stripPosition = strip.localPosition;
                var stripScale = strip.localScale;
                var stripRotation = strip.localRotation;
                int colliderCount = layout.GetComponentsInChildren<Collider>(true).Length;
                int lightCount = layout.GetComponentsInChildren<Light>(true).Length;
                int hostComponents = fault.GetComponents<Component>().Length;
                var old = strip.GetComponentsInChildren<MeshRenderer>(true);
                var install = dressingType.GetMethod("InstallChildhoodIFurniture",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                install.Invoke(dressing, null);
                Transform art = strip.Find("Authored utility visual");
                Assert.That(art, Is.Not.Null);
                Assert.That(old.All(r => !r.enabled), Is.True);
                Assert.That(art.GetComponentsInChildren<Collider>(true), Is.Empty);
                int children = strip.childCount;
                install.Invoke(dressing, null);
                Assert.That(strip.childCount, Is.EqualTo(children));
                Assert.That(strip.Find("Authored utility visual"), Is.SameAs(art));
                Assert.That(layout.GetComponentsInChildren(faultType, true).Single(), Is.SameAs(fault));
                Assert.That(fault.GetComponent<MeshFilter>(), Is.SameAs(meshFilter));
                Assert.That(meshFilter.sharedMesh, Is.SameAs(originalMesh));
                Assert.That(fault.GetComponent<MeshRenderer>(), Is.SameAs(renderer));
                Assert.That(renderer.sharedMaterials, Is.EqualTo(originalMaterials));
                Assert.That(renderer.enabled, Is.EqualTo(rendererEnabled));
                Assert.That(fault.GetComponents<Component>().Length, Is.EqualTo(hostComponents));
                Assert.That(EditorJsonUtility.ToJson(fault), Is.EqualTo(savedFault));
                Assert.That(fault.transform.localPosition, Is.EqualTo(position));
                Assert.That(fault.transform.localRotation, Is.EqualTo(rotation));
                Assert.That(strip.localPosition, Is.EqualTo(stripPosition));
                Assert.That(strip.localScale, Is.EqualTo(stripScale));
                Assert.That(strip.localRotation, Is.EqualTo(stripRotation));
                Assert.That(faultType.GetProperty("CurrentPhase").GetValue(fault).ToString(), Is.EqualTo("Off"));
                Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount));
                Assert.That(layout.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(lightCount));
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("storage-paper")]
        [TestCase("storage-stacks")]
        public void NewClosedBoxRemainsTheOriginalBreakableIntactChild(string room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive cardboard checkpoint test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                Type targetType = Art.Assembly.GetType("FamilyPortrait.Combat.BreakableTarget", true);
                Type healthType = Art.Assembly.GetType("FamilyPortrait.Combat.Health", true);
                const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
                var target = layout.GetComponentsInChildren(targetType, true)
                    .Single(t => t.name.Contains("KenneyClosedBox"));
                var intact = (GameObject)targetType.GetField("intact", instance).GetValue(target);
                var shards = (GameObject)targetType.GetField("broken", instance).GetValue(target);
                var obstruction = (BoxCollider)targetType.GetField("obstruction", instance).GetValue(target);
                var health = target.GetComponent(healthType);
                Assert.That(intact.name, Is.EqualTo("KenneyClosedBox"));
                Assert.That(intact.transform.parent, Is.SameAs(target.transform));
                Assert.That(health, Is.Not.Null);
                var center = obstruction.center;
                var size = obstruction.size;
                var scale = intact.transform.localScale;
                var shardParent = shards.transform.parent;
                var install = dressingType.GetMethod("InstallChildhoodIFurniture", instance);
                install.Invoke(dressing, null);
                Transform art = intact.transform.Find("Authored storage and paper visual");
                Assert.That(art, Is.Not.Null);
                Assert.That(art.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(targetType.GetField("intact", instance).GetValue(target), Is.SameAs(intact));
                Assert.That(targetType.GetField("obstruction", instance).GetValue(target), Is.SameAs(obstruction));
                Assert.That(target.GetComponent(healthType), Is.SameAs(health));
                Assert.That(obstruction.center, Is.EqualTo(center));
                Assert.That(obstruction.size, Is.EqualTo(size));
                Assert.That(intact.transform.localScale, Is.EqualTo(scale));
                Assert.That(shards.transform.parent, Is.SameAs(shardParent));
                int children = intact.transform.childCount;
                var restore = targetType.GetMethod("RestoreCheckpointBroken", instance);
                restore.Invoke(target, null);
                Assert.That(targetType.GetProperty("CheckpointBroken", instance).GetValue(target), Is.EqualTo(true));
                Assert.That(healthType.GetProperty("Current").GetValue(health), Is.EqualTo(0f));
                Assert.That(intact.activeSelf, Is.False);
                Assert.That(shards.activeSelf, Is.True);
                Assert.That(obstruction.enabled, Is.False);
                install.Invoke(dressing, null);
                restore.Invoke(target, null);
                Assert.That(intact.activeSelf, Is.False);
                Assert.That(intact.transform.childCount, Is.EqualTo(children));
                Assert.That(intact.transform.Find("Authored storage and paper visual"), Is.SameAs(art));
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("keepsake-room", 2)]
        [TestCase("photographs-wall", 4)]
        public void ReadingOrRestoringAlbumKeepsTheOriginalAnchorAndOnlyOpensSelectedAlbum(string room, int expected)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive album restore test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                var apply = dressingType.GetMethod("Apply");
                var install = dressingType.GetMethod("InstallChildhoodIFurniture",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                apply.Invoke(dressing, new object[] { 42, "FamilyAlbum" });
                install.Invoke(dressing, null);
                var albums = layout.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == "FamilyAlbum" && t.gameObject.activeSelf).ToArray();
                Assert.That(albums.Length, Is.EqualTo(expected));
                // Matches FloorSession's first active candidate instead of assuming
                // the story room contains a single album.
                Transform selected = albums[0];
                var closed = selected.Find("Authored personal visual");
                Assert.That(closed, Is.Not.Null);
                var position = selected.localPosition;
                var rotation = selected.localRotation;
                var scale = selected.localScale;
                var neighborRenderers = albums.Skip(1).SelectMany(a =>
                    a.Find("Authored personal visual").GetComponentsInChildren<MeshRenderer>(true)).ToArray();
                int colliders = layout.GetComponentsInChildren<Collider>(true).Length;
                Type albumType = Art.Assembly.GetType("FamilyPortrait.Childhood.OldPhotoAlbum", true);
                const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
                var album = Activator.CreateInstance(albumType, instance, null, new object[] { selected }, null);
                var restore = albumType.GetMethod("RestoreRead", instance);
                var read = albumType.GetProperty("Read", instance);
                Assert.That(read.GetValue(album), Is.EqualTo(false));
                restore.Invoke(album, null);
                Assert.That(read.GetValue(album), Is.EqualTo(true));
                var opened = selected.Find("FamilyAlbumOpen");
                Assert.That(opened, Is.Not.Null);
                Assert.That(opened.Find("Imported furniture geometry"), Is.Not.Null);
                Assert.That(opened.localPosition, Is.EqualTo(closed.localPosition));
                Assert.That(opened.localScale, Is.EqualTo(closed.localScale));
                var measure = Art.GetMethod("TryBounds", Internal);
                var actual = new object[] { selected, default(Bounds) };
                Assert.That(measure.Invoke(null, actual), Is.EqualTo(true));
                var openBounds = (Bounds)actual[1];
                var expectedMin = new Vector3(-.245f, -.1415f, .000499977f);
                var expectedMax = new Vector3(.245f, .1415f, .056500006f);
                Assert.That(Vector3.Distance(openBounds.min,
                    Vector3.Scale(expectedMin, closed.localScale) + closed.localPosition), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(openBounds.max,
                    Vector3.Scale(expectedMax, closed.localScale) + closed.localPosition), Is.LessThan(.001f));
                Assert.That(closed.GetComponentsInChildren<MeshRenderer>(true).All(r => !r.enabled), Is.True);
                Assert.That(opened.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.enabled), Is.True);
                Assert.That(albums.Skip(1).All(a => a.Find("FamilyAlbumOpen") == null), Is.True);
                Assert.That(neighborRenderers.All(r => r.enabled), Is.True);
                Assert.That(layout.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliders));
                Assert.That(selected.localPosition, Is.EqualTo(position));
                Assert.That(selected.localRotation, Is.EqualTo(rotation));
                Assert.That(selected.localScale, Is.EqualTo(scale));
                int childCount = selected.childCount;
                restore.Invoke(album, null);
                install.Invoke(dressing, null);
                Assert.That(selected.childCount, Is.EqualTo(childCount));
                Assert.That(selected.Find("FamilyAlbumOpen"), Is.SameAs(opened));
                Assert.That(closed.GetComponentsInChildren<MeshRenderer>(true).All(r => !r.enabled), Is.True);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [Test]
        public void NewCassetteVisualKeepsTheOriginalAmplifierPilot()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/living-after.prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive cassette test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Transform recorder = layout.GetComponentsInChildren<Transform>(true)
                    .First(t => t.name == "CassetteRecorder");
                recorder.gameObject.SetActive(true);
                Assert.That(Art.GetMethod("TryInstall", Internal).Invoke(null, new object[] { recorder.gameObject }),
                    Is.EqualTo(true));
                Type type = Art.Assembly.GetType("FamilyPortrait.Childhood.CassetteAmplifier", true);
                const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
                var amplifier = Activator.CreateInstance(type, instance, null, new object[] { recorder }, null);
                var power = type.GetMethod("SetPowered", instance);
                Vector3 position = recorder.position;
                power.Invoke(amplifier, new object[] { true });
                Assert.That(type.GetProperty("IsOn", instance).GetValue(amplifier), Is.EqualTo(true));
                Assert.That(type.GetProperty("Position", instance).GetValue(amplifier), Is.EqualTo(position));
                var pilot = recorder.Find("Cassette · amber pilot").GetComponent<Light>();
                Assert.That(pilot.enabled, Is.True);
                power.Invoke(amplifier, new object[] { false });
                Assert.That(pilot.enabled, Is.False);
                Assert.That(recorder.Find("Authored electronics visual"), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("sonya-stacks")]
        [TestCase("sonya-window")]
        public void NewTelephoneVisualRetainsForcedSelectionAndInteractionAnchor(string room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive telephone test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                var apply = dressingType.GetMethod("Apply");
                var install = dressingType.GetMethod("InstallChildhoodIFurniture",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Transform telephone = layout.GetComponentsInChildren<Transform>(true)
                    .Single(t => t.name == "RotaryTelephone");
                Vector3 position = telephone.position;
                foreach (int seed in new[] { -13, 0, 42, 256 })
                {
                    apply.Invoke(dressing, new object[] { seed, "RotaryTelephone" });
                    Assert.That(telephone.gameObject.activeSelf, Is.True);
                    install.Invoke(dressing, null);
                    Assert.That(telephone.Find("Authored electronics visual"), Is.Not.Null);
                    Assert.That(telephone.position, Is.EqualTo(position));
                }
                Type type = Art.Assembly.GetType("FamilyPortrait.Childhood.ChildhoodTelephone", true);
                const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
                var call = Activator.CreateInstance(type, instance, null, new object[] { telephone }, null);
                Assert.That(type.GetMethod("DistanceSquared", instance).Invoke(call, new object[] { position }),
                    Is.EqualTo(0f));
                Assert.That(type.GetMethod("DistanceSquared", instance).Invoke(call, new object[] { position + Vector3.right }),
                    Is.EqualTo(1f).Within(.00001f));
                Assert.That(type.GetProperty("CheckpointUsed", instance).GetValue(call), Is.EqualTo(false));
                type.GetMethod("RestoreCheckpointUsed", instance).Invoke(call, null);
                Assert.That(type.GetProperty("CheckpointUsed", instance).GetValue(call), Is.EqualTo(true));
                Assert.That(telephone.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [Test]
        public void RehearsalDrumRetainsItsBellAnchorAndLight()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/challenge-rehearsal.prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive rehearsal test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Type bellType = Art.Assembly.GetType("FamilyPortrait.Childhood.ChallengeBell", true);
                var bell = layout.GetComponentInChildren(bellType, true);
                Assert.That(bell, Is.Not.Null);
                var drum = bell.transform.Find("ToyDrum");
                Assert.That(drum, Is.Not.Null);
                Vector3 position = drum.localPosition, scale = drum.localScale;
                Quaternion rotation = drum.localRotation;
                var lamp = bell.GetComponentInChildren<Light>(true);
                Assert.That(lamp, Is.Not.Null);
                Vector3 anchor = bell.transform.position;
                Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                Component dressing = layout.GetComponentInChildren(dressingType, true);
                var install = dressingType.GetMethod("InstallChildhoodIFurniture", BindingFlags.Instance | BindingFlags.NonPublic);
                install.Invoke(dressing, null);
                install.Invoke(dressing, null);
                Assert.That(drum.Find("Authored toy visual"), Is.Not.Null);
                Assert.That(drum.Cast<Transform>().Count(t => t.name == "Authored toy visual"), Is.EqualTo(1));
                Assert.That(drum.localPosition, Is.EqualTo(position));
                Assert.That(drum.localScale, Is.EqualTo(scale));
                Assert.That(drum.localRotation, Is.EqualTo(rotation));
                Assert.That(drum.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
                Assert.That(bell.transform.position, Is.EqualTo(anchor));
                Assert.That(lamp.enabled, Is.True);
                bellType.GetMethod("Ring", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bell, null);
                Assert.That(lamp.enabled, Is.False);
                Assert.That(drum.Find("Authored toy visual"), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [TestCase("playroom-rabbit", 6)]
        [TestCase("playroom-truck", 6)]
        [TestCase("toys-corner", 3)]
        public void OpenTrunkHidesNewLidToyMeshesButNotNeighboringToys(string room, int choices)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            Type dressingType = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
            var apply = dressingType.GetMethod("Apply");
            var install = dressingType.GetMethod("InstallChildhoodIFurniture", BindingFlags.Instance | BindingFlags.NonPublic);
            var alternate = Art.GetMethod("TryShowAlternate", Internal);
            var observed = new System.Collections.Generic.HashSet<string>();
            foreach (int seed in Enumerable.Range(-4, 9))
            {
                var holder = new GameObject("Inactive toy lid test");
                holder.SetActive(false);
                try
                {
                    var layout = Object.Instantiate(prefab, holder.transform);
                    var dressing = layout.GetComponentInChildren(dressingType, true);
                    apply.Invoke(dressing, new object[] { seed, null });
                    install.Invoke(dressing, null);
                    var trunks = layout.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.name == "ToyTrunk" && t.GetComponent<BoxCollider>() != null).ToArray();
                    foreach (var trunk in trunks)
                    {
                        var group = trunk.parent.parent;
                        var lidSlots = group.Cast<Transform>().Where(t => t.name.Contains(" / Surface / ") &&
                            Mathf.Abs(t.localPosition.y - .493f) < .001f).ToArray();
                        var lidVisuals = lidSlots.SelectMany(t => t.GetComponentsInChildren<Transform>(true))
                            .Where(t => t.name == "Authored toy visual").ToArray();
                        foreach (var v in lidVisuals)
                        {
                            observed.Add(v.parent.name);
                            Assert.That(v.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.enabled), Is.True);
                        }
                        var unaffected = layout.GetComponentsInChildren<Transform>(true)
                            .Where(t => t.name == "Authored toy visual" && !lidVisuals.Contains(t))
                            .SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(true))
                            .ToDictionary(r => r, r => r.enabled);
                        Assert.That(alternate.Invoke(null, new object[] { trunk, "ToyTrunkOpen" }), Is.EqualTo(true));
                        Assert.That(lidVisuals.All(v => v.GetComponentsInChildren<MeshRenderer>(true).All(r => !r.enabled)), Is.True);
                        Assert.That(unaffected.All(r => r.Key.enabled == r.Value), Is.True);
                    }
                }
                finally { Object.DestroyImmediate(holder); }
            }
            Assert.That(observed.Count, Is.EqualTo(choices), "All new lid choices must be exercised.");
        }

        [TestCase("GlassCoffeeTable", "Pane")]
        [TestCase("CornerDisplayCabinet", "Glass")]
        public void FurnitureUsesASeparateTransparentPaneWithoutExtraCollider(string name, string rendererName)
        {
            var prefab = Resources.Load<GameObject>("ChildhoodIFurniture/" + name + "/Model");
            Assert.That(prefab, Is.Not.Null);
            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers.Length, Is.EqualTo(2));
            MeshRenderer pane = renderers.Single(r => r.name.Contains(rendererName));
            Material mat = pane.sharedMaterial;
            Assert.That(mat, Is.Not.Null);
            Assert.That(mat.renderQueue, Is.GreaterThanOrEqualTo(3000));
            Assert.That(mat.GetFloat("_Surface"), Is.EqualTo(1f));
            Assert.That(mat.GetFloat("_ZWrite"), Is.EqualTo(0f));
            Assert.That(mat.GetColor("_BaseColor").a, Is.InRange(.05f, .30f));
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
        }

        [TestCase("sonya-window", "WallRadiator")]
        [TestCase("hall-clock", "WallCoatRack")]
        [TestCase("hall-shoes", "WallCoatRack")]
        public void WallDecorationKeepsTheOriginalVisualBoundsAndAddsNoCollider(string room, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive wall decoration test");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                Transform radiator = layout.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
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

        [TestCase("BraidedRoundMat", .02f)]
        [TestCase("LivingRoomRug", .02f)]
        [TestCase("EntryRunner", .02f)]
        [TestCase("NewspaperSheets", .02f)]
        [TestCase("Eyeglasses", .02f)]
        [TestCase("WallCalendar", .02f)]
        [TestCase("PowerStrip", .02f)]
        [TestCase("AddressBook", .02f)]
        [TestCase("Flashlight", .05f)]
        [TestCase("FoldedBlankets", .05f)]
        [TestCase("FlowerJar", .05f)]
        [TestCase("RecordSleeve", .015f)]
        [TestCase("KenneyClosedBox", .05f)]
        [TestCase("FamilyAlbum", .05f)]
        [TestCase("LowDivan", .05f)]
        [TestCase("Unknown", .05f)]
        public void MinimumExtentIsNarrowlyScopedToMeasuredThinProps(string name, float minimum)
        {
            var method = Art.GetMethod("MinimumExtent", Internal);
            Assert.That((float)method.Invoke(null, new object[] { name }), Is.EqualTo(minimum));
        }

        [Test]
        public void ThinCalendarFitDoesNotRelaxOrdinaryFurnitureGuards()
        {
            var regular = Art.GetMethod("TryFit", Internal);
            var thin = Art.GetMethod("TryFitWithMinimumExtent", Internal);
            var target = new Bounds(new Vector3(0f, .0295f, .197f), new Vector3(.254f, .031f, .393f));
            var source = new Bounds(target.center, new Vector3(.254f, .031f, .393f));
            Assert.That(regular.Invoke(null, new object[] { source, target, Vector3.zero, Vector3.zero }),
                Is.EqualTo(false));
            Assert.That(thin.Invoke(null, new object[] { source, target, .02f, Vector3.zero, Vector3.zero }),
                Is.EqualTo(true));
            var plane = new Bounds(target.center, new Vector3(.254f, .001f, .393f));
            var swapped = new Bounds(target.center, new Vector3(.031f, .254f, .393f));
            Assert.That(thin.Invoke(null, new object[] { plane, target, .02f, Vector3.zero, Vector3.zero }),
                Is.EqualTo(false));
            Assert.That(thin.Invoke(null, new object[] { swapped, target, .02f, Vector3.zero, Vector3.zero }),
                Is.EqualTo(false));
        }
    }
}
