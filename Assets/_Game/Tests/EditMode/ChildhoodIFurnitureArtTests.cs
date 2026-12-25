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

        [TestCase("challenge-rehearsal", 3)]
        [TestCase("exchange", 5)]
        [TestCase("gift-room", 4)]
        [TestCase("hall-shoes", 4)]
        [TestCase("hall-clock", 4)]
        [TestCase("keepsake-room", 4)]
        [TestCase("living-after", 7)]
        [TestCase("living-set", 5)]
        [TestCase("photo-event", 2)]
        [TestCase("photographs-wall", 6)]
        [TestCase("playroom-rabbit", 5)]
        [TestCase("playroom-truck", 4)]
        [TestCase("sonya-stacks", 6)]
        [TestCase("sonya-window", 8)]
        [TestCase("storage-stacks", 3)]
        [TestCase("storage-paper", 3)]
        [TestCase("televisions-single", 4)]
        [TestCase("televisions-twins", 4)]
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
                    "Authored electronics visual";
                var props = layout.GetComponentsInChildren<Transform>(true).Where(t => category == "toy" ? IsToy(t) :
                    category == "household" ? IsHousehold(t) : category == "decor" ? IsDecor(t) : IsElectronics(t)).ToArray();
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
