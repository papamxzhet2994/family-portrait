#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolRoomPresentationPlayModeTests
    {
        private const string SaveOverride = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string School = "school-i";
        private const string Boss = "school1-assembly-hall";
        private const string ActiveCatalog = "SchoolI/SchoolIFloor";
        private const string LegacyCatalog = "SchoolI/SchoolIFloorBeforeArt";
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private string directory, previous;
        private Component run, floor;

        [SetUp]
        public void SetUp()
        {
            previous = System.Environment.GetEnvironmentVariable(SaveOverride);
            directory = Path.Combine(Path.GetTempPath(), "fp-school-art-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            System.Environment.SetEnvironmentVariable(SaveOverride, directory);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(SaveOverride, previous);
            Directory.Delete(directory, recursive: true);
        }

        [UnityTest]
        public IEnumerator PreArtSchoolCheckpointContinuesWithOriginalRoomsAndResources()
        {
            using var book = new ChildhoodIIStoryPlayModeTests.IsolatedBook();
            var legacy = Catalog(LegacyCatalog);
            var active = Catalog(ActiveCatalog);
            Assert.That(legacy.Templates.Count, Is.EqualTo(17));
            int seed = Enumerable.Range(1, 200).First(i => Fingerprint(Layout(legacy, i)) != Fingerprint(Layout(active, i)));
            var prior = Layout(legacy, seed);
            WriteCheckpoint(seed, prior, 7);
            yield return ContinueFromMenu();
            Assert.That(Prop<bool>(run, "IsThirdFloor"), Is.True);
            Assert.That(Fingerprint(Prop<FloorLayout>(floor, "Layout")), Is.EqualTo(Fingerprint(prior)));
            Assert.That(Prop<int>(Prop<Component>(run, "Player"), "Coins"), Is.EqualTo(7));
            Assert.That(Prop<float>(Prop<Component>(run, "Health"), "Current"), Is.EqualTo(4f));
            Assert.That(Prop<FloorRoom>(floor, "Current").Id, Is.Zero);
            AssertRuntimeSchoolLighting(Prop<FloorRoom>(floor, "Current"));
            AssertRoomLocalFill(Prop<FloorRoom>(floor, "Current"));
        }

        [UnityTest]
        public IEnumerator CaptureGeneratedSchoolRoomsFromTheGameplayCamera()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_SCHOOL_ART_CAPTURE_DIR");
            if (string.IsNullOrWhiteSpace(target) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Game-camera capture needs FP_SCHOOL_ART_CAPTURE_DIR and a graphics device.");

            using var book = new ChildhoodIIStoryPlayModeTests.IsolatedBook();
            Directory.CreateDirectory(target);
            var catalog = Catalog(ActiveCatalog);
            string[][] families =
            {
                new[] { "vestibule" }, new[] { "long-corridor", "returning-corridor", "corridor" },
                new[] { "computer-lab", "classroom", "two-blackboards", "workshop" },
                new[] { "cloakroom", "locker" }, new[] { "canteen", "counter" },
                new[] { "gym", "gym-trial" }, new[] { "reading-room", "chemistry", "medical", "locked-library", "records-cage" },
                new[] { "assembly-hall" }, new[] { "medical", "toilets" },
                new[] { "chemistry" }, new[] { "counter" }, new[] { "locked-library" }, new[] { "classroom" },
                new[] { "toilets" }, new[] { "staff-room" }, new[] { "workshop" }
            };
            var planned = Enumerable.Range(1, 512).Select(seed => (seed, layout: Layout(catalog, seed))).ToArray();
            var selected = new (int seed, FloorLayout layout, FloorRoom room)[families.Length];
            foreach (int i in Enumerable.Range(0, families.Length))
            {
                // Capture common locations in one reload where possible; use another real seed for missing families.
                foreach (string preferred in families[i])
                {
                    var candidate = planned.FirstOrDefault(item =>
                        item.layout.Rooms.Any(room => room.Template.Identifier == "school1-" + preferred));
                    if (candidate.layout == null)
                        continue;
                    selected[i] = (candidate.seed, candidate.layout, candidate.layout.Rooms.First(
                        room => room.Template.Identifier == "school1-" + preferred));
                    break;
                }
                Assert.That(selected[i].room, Is.Not.Null, string.Join(" / ", families[i]));
            }

            var index = new StringBuilder("shot\troom\tseed\tfloor vertices\twall vertices\tobjects vertices\tfurniture vertices\n");
            var thumbnails = new Color32[families.Length][];
            for (int i = 0; i < selected.Length; ++i)
            {
                var (seed, layout, room) = selected[i];
                // The outgoing run can flush its timer during the next async scene load.
                // Isolate each shot so it cannot overwrite the next room's checkpoint.
                System.Environment.SetEnvironmentVariable(SaveOverride, Path.Combine(directory, i.ToString()));
                WriteCheckpoint(seed, layout, 0);
                yield return ContinueFromMenu();
                var currentLayout = Prop<FloorLayout>(floor, "Layout");
                Assert.That(Fingerprint(currentLayout), Is.EqualTo(Fingerprint(layout)));
                room = currentLayout.Rooms[room.Id];
                if (room.Id != 0)
                {
                    var open = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                        .First(side => currentLayout.TryGetNeighbor(room, side, out _));
                    // Skip walking through unrelated rooms, not the room environment/camera initialization.
                    Call(floor, "Enter", room, FloorGrid.Opposite(open));
                }
                yield return WaitUntil(() => Prop<FloorRoom>(floor, "Current").Id == room.Id);
                var health = Prop<Component>(run, "Health");
                health.GetType().GetProperty("DamageEnabled", Instance).SetValue(health, false);
                yield return new WaitForSecondsRealtime(room.Kind == RoomKind.Boss ? 4.5f : 1.55f);
                AssertRuntimeSchoolLighting(room);
                string name = (i + 1).ToString("D2") + "-" + room.Template.Identifier + ".png";
                thumbnails[i] = Capture(Camera.main, Path.Combine(target, name));
                CheckCameraMotion(Camera.main, thumbnails[i]);
                var historyRig = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                    .Single(c => c && c.GetType().Name == "RoomLightRig" &&
                        c.transform.parent.name.StartsWith(room.Template.Identifier, StringComparison.Ordinal));
                var historyCounts = new[] { "Room floor history", "Room wall history",
                    "Room object history", "Room furniture wear" }.Select(label =>
                {
                    var history = historyRig.transform.Find(label);
                    var filter = history ? history.GetComponent<MeshFilter>() : null;
                    return filter && filter.sharedMesh && history.gameObject.activeSelf ? filter.sharedMesh.vertexCount : 0;
                });
                index.AppendLine($"{name}\t{room.Template.Title}\t{seed}\t{string.Join("\t", historyCounts)}");
                if (room.Template.Identifier == "school1-computer-lab")
                {
                    // Capture one actual open doorway, not an inaccessible black
                    // rectangle. Only this diagnostic test changes door state.
                    var rig = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                        .Single(c => c && c.GetType().Name == "RoomLightRig" &&
                            c.transform.parent.name.StartsWith(room.Template.Identifier, StringComparison.Ordinal));
                    var door = rig.transform.parent.GetComponentsInChildren<MonoBehaviour>()
                        .Where(c => c && c.GetType().Name == "RoomDoor")
                        .OrderByDescending(c => c.transform.position.z).FirstOrDefault();
                    if (door)
                    {
                        var stateType = door.GetType().GetProperty("State").PropertyType;
                        door.GetType().GetMethod("SetState", new[] { stateType, typeof(bool) })
                            .Invoke(door, new[] { Enum.Parse(stateType, "Open"), (object)false });
                        yield return new WaitForSecondsRealtime(1.0f);
                        if ((float)door.GetType().GetProperty("LightOpening", Instance).GetValue(door) > .85f)
                            Capture(Camera.main, Path.Combine(target, "open-threshold.png"));
                    }
                }
            }
            File.WriteAllText(Path.Combine(target, "rooms.tsv"), index.ToString());
            WriteContactSheet(thumbnails, Path.Combine(target, "school-i-contact-sheet.png"));
        }

        private static void AssertRuntimeSchoolLighting(FloorRoom room)
        {
            var rig = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Single(c => c && c.GetType().Name == "RoomLightRig" &&
                    c.transform.parent.name.StartsWith(room.Template.Identifier, StringComparison.Ordinal));
            var environment = rig.transform.parent;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var surface = environment.GetComponentsInChildren<MeshRenderer>()
                    .SelectMany(renderer => renderer.sharedMaterials)
                    .First(m => m && m.shader.name == "FamilyPortrait/School Surface");
                Assert.That(surface.shader.isSupported, Is.True);
                foreach (string label in new[] { "Room floor history", "Room wall history",
                    "Room object history", "Room furniture wear" })
                {
                    var history = rig.transform.Find(label);
                    if (!history) continue;
                    foreach (var renderer in history.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                    {
                        Assert.That(material && material.shader.isSupported, Is.True, label);
                        Assert.That(UnityEditor.ShaderUtil.ShaderHasError(material.shader), Is.False, label);
                    }
                }
                var threshold = environment.GetComponentsInChildren<MeshRenderer>(true)
                    .SelectMany(renderer => renderer.sharedMaterials)
                    .FirstOrDefault(m => m && m.shader.name == "FamilyPortrait/Threshold Depth");
                Assert.That(threshold, Is.Not.Null, "Doorway backing material");
                Assert.That(threshold.shader.isSupported, Is.True);
                Assert.That(Enumerable.Range(0, threshold.passCount).Any(i =>
                    string.Equals(threshold.GetPassName(i), "ThresholdDepth", StringComparison.OrdinalIgnoreCase)),
                    Is.True, string.Join(", ", Enumerable.Range(0, threshold.passCount).Select(threshold.GetPassName)));
                Assert.That(surface.FindPass("SCHOOLFORWARD"), Is.GreaterThanOrEqualTo(0),
                    surface.name + " " + string.Join(", ", Enumerable.Range(0, surface.passCount).Select(surface.GetPassName)));
            }
            var fixtures = environment.GetComponentsInChildren<Light>(true)
                .Where(l => l.name == "Fluorescent spill").ToArray();
            Assert.That(fixtures.Length, Is.EqualTo(2), room.Template.Identifier);
            Assert.That(fixtures.All(l => !l.enabled), Is.True, "The old temporary spills must not duplicate the shared rig.");
            var sources = rig.GetComponentsInChildren<Light>(true);
            Assert.That(sources.Length, Is.EqualTo(7));
            Assert.That(sources.Count(l => l.enabled && l.shadows == LightShadows.Soft), Is.EqualTo(1));
            var window = (Light)rig.GetType().GetField("window", Instance).GetValue(rig);
            Assert.That(window.cookie, Is.Not.Null);
            Assert.That(window.type, Is.EqualTo(LightType.Spot));
            Assert.That(window.shadows, Is.EqualTo(LightShadows.Soft));
            Assert.That(sources.Where(l => l != window).All(l => l.shadows == LightShadows.None), Is.True);
            Assert.That(window.shadowStrength, Is.InRange(.78f, .90f));
            Assert.That(window.shadowBias, Is.EqualTo(.075f).Within(.0001f));
            Assert.That(window.shadowNormalBias, Is.EqualTo(.30f).Within(.0001f));
            var fill = environment.parent.Find("Room fill").GetComponent<Light>();
            Assert.That(fill.intensity, Is.InRange(4.5f, 5.4f));
            Assert.That(fill.color, Is.EqualTo(Color.Lerp(window.color, Color.white, .50f)));
            Assert.That(fill.type, Is.EqualTo(LightType.Point));
            Assert.That(fill.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(fill.range, Is.EqualTo(7.25f).Within(.001f));
            var grade = rig.GetComponents<Component>().Single(c => c && c.GetType().Name == "Volume");
            var profile = (UnityEngine.Object)grade.GetType().GetField("sharedProfile").GetValue(grade);
            Assert.That(profile.name, Is.EqualTo("Blue Hour School I"));
        }

        // Exercise the real campaign-created component with a controlled actor
        // transform; no gameplay teleport, new light or camera workaround.
        private static void AssertRoomLocalFill(FloorRoom room)
        {
            var rig = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Single(c => c && c.GetType().Name == "RoomLightRig" &&
                    c.transform.parent.name.StartsWith(room.Template.Identifier, StringComparison.Ordinal));
            var root = rig.transform.parent.parent;
            var fill = root.Find("Room fill").GetComponent<Light>();
            var type = rig.GetType();
            var actor = (Transform)type.GetField("player", Instance).GetValue(rig);
            var moving = new GameObject("Test only · fill tracking");
            var fixedLights = rig.GetComponentsInChildren<Light>(true);
            var positions = fixedLights.Select(l => l.transform.position).ToArray();
            var strengths = fixedLights.Select(l => l.intensity).ToArray();
            Color color = fill.color;
            float intensity = fill.intensity;
            try
            {
                moving.transform.position = root.TransformPoint(new Vector3(1f, 0f, -2f));
                Call(rig, "ConfigureFill", fill, moving.transform);
                Assert.That((fill.transform.localPosition - new Vector3(1f, 3.15f, -2f)).magnitude, Is.LessThan(.001f));

                moving.transform.position = root.TransformPoint(new Vector3(-2f, 0f, 1f));
                Call(rig, "UpdateSchoolReadabilityFill");
                var inside = fill.transform.localPosition;
                Assert.That((inside - new Vector3(-2f, 3.15f, 1f)).magnitude, Is.LessThan(.001f));

                moving.transform.position = root.TransformPoint(new Vector3(22f, 0f, 0f));
                Call(rig, "UpdateSchoolReadabilityFill");
                Assert.That(fill.transform.localPosition, Is.EqualTo(inside), "A retiring room cannot follow Adam.");

                moving.SetActive(false);
                moving.transform.position = root.TransformPoint(Vector3.zero);
                Call(rig, "UpdateSchoolReadabilityFill");
                Assert.That(fill.transform.localPosition, Is.EqualTo(inside), "An inactive actor cannot move the fill.");
                Assert.That(fill.color, Is.EqualTo(color));
                Assert.That(fill.intensity, Is.EqualTo(intensity));
                Assert.That(rig.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(fixedLights.Length));
                for (int i = 0; i < fixedLights.Length; ++i)
                {
                    Assert.That(fixedLights[i].transform.position, Is.EqualTo(positions[i]), fixedLights[i].name);
                    Assert.That(fixedLights[i].intensity, Is.EqualTo(strengths[i]), fixedLights[i].name);
                }
            }
            finally
            {
                Call(rig, "ConfigureFill", fill, actor);
                UnityEngine.Object.Destroy(moving);
            }
        }

        private IEnumerator ContinueFromMenu()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return WaitUntil(() => GameObject.Find("Continue run button")?.GetComponent<Button>()?.interactable == true);
            GameObject.Find("Continue run button").GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() =>
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.name != "Childhood")
                    return false;
                run = UnityEngine.Object.FindFirstObjectByType(Runtime("FamilyPortrait.Childhood.Stage02Run")) as Component;
                return run != null && run.gameObject.scene == scene &&
                    Prop<Component>(run, "CurrentRoom") != null && Prop<Component>(run, "Player") != null &&
                    Prop<bool>(Prop<Component>(run, "Player"), "CanControl");
            });
            floor = Prop<Component>(run, "Floor");
        }

        private void WriteCheckpoint(int root, FloorLayout layout, int coins)
        {
            string identity = (string)Runtime("FamilyPortrait.Floors.FloorSession").GetMethod("ComputeCheckpointSignature", Static)
                .Invoke(null, new object[] { layout, School });
            object snapshot = Saving("RunSnapshot");
            Set(snapshot, "floorId", School);
            Set(snapshot, "seed", layout.Seed);
            Set(snapshot, "campaignSeed", root);
            Set(snapshot, "routeVersion", FloorRoutePlan.CurrentVersion);
            Set(snapshot, "modifierStateVersion", 1);
            Set(snapshot, "layoutSignature", identity);
            Set(snapshot, "currentRoomId", "0");
            Set(snapshot, "checkpointAnchorId", "bedroom-start");
            object player = Saving("PlayerSnapshot");
            Set(player, "health", 4f);
            Set(player, "maxHealth", 6f);
            Set(player, "coins", coins);
            Set(snapshot, "player", player);
            object boss = Saving("BossSnapshot");
            Set(boss, "templateId", Boss);
            Set(boss, "eligibleTemplateIds", new[] { Boss });
            Set(snapshot, "boss", boss);
            object journal = Saving("RunReport");
            Set(journal, "id", Guid.NewGuid().ToString("N"));
            Set(journal, "startedUtcTicks", 630822816000000000L);
            Set(journal, "seed", root);
            Set(journal, "floorIndex", 2);
            Set(journal, "priorFloorVisited", 8);
            Set(journal, "priorFloorCleared", 4);
            Set(journal, "priorFloorCombatClears", 2);
            Set(journal, "visited", 9);
            Set(journal, "cleared", 4);
            Set(journal, "completedFloorIds", new[] { "childhood-i", "childhood-ii" });
            Set(snapshot, "history", journal);
            Array rooms = Array.CreateInstance(SavingType("RoomSnapshot"), layout.Rooms.Count);
            foreach (FloorRoom room in layout.Rooms)
            {
                object state = Saving("RoomSnapshot");
                Set(state, "roomId", room.Id.ToString(CultureInfo.InvariantCulture));
                Set(state, "status", Enum.ToObject(SavingType("SavedRoomStatus"), room.Id == 0 ? 2 : 0));
                rooms.SetValue(state, room.Id);
            }
            Set(snapshot, "rooms", rooms);
            Type storeType = SavingType("RunSaveStore");
            object store = Activator.CreateInstance(storeType, new object[] { System.Environment.GetEnvironmentVariable(SaveOverride) });
            object saved = Call(store, "Save", snapshot);
            Assert.That(Prop<object>(saved, "Status").ToString(), Is.EqualTo("Saved"));
        }

        private const int Width = 1280, Height = 720, ThumbWidth = 480, ThumbHeight = 270;
        internal static Color32[] Capture(Camera camera, string output)
        {
            Assert.That(camera, Is.Not.Null);
            var target = RenderTexture.GetTemporary(Width, Height, 24);
            var thumbnail = RenderTexture.GetTemporary(ThumbWidth, ThumbHeight);
            var oldActive = RenderTexture.active;
            var oldTarget = camera.targetTexture;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var thumb = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGB24, false);
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(camera, request))
                    RenderPipeline.SubmitRenderRequest(camera, request);
                else
                {
                    camera.targetTexture = target;
                    camera.Render();
                }
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                image.Apply();
                if (output != null) File.WriteAllBytes(output, image.EncodeToPNG());
                Graphics.Blit(target, thumbnail);
                RenderTexture.active = thumbnail;
                thumb.ReadPixels(new Rect(0, 0, ThumbWidth, ThumbHeight), 0, 0);
                thumb.Apply();
                Color32[] pixels = thumb.GetPixels32();
                Assert.That(pixels.Where((_, i) => (i & 255) == 0)
                    .Select(pixel => ((int)pixel.r + pixel.g + pixel.b) / 3).Distinct().Count(),
                    Is.GreaterThan(15), "The requested frame was blank: " + output);
                return pixels;
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(thumbnail);
                UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(thumb);
            }
        }

        private static void CheckCameraMotion(Camera camera, Color32[] reference)
        {
            var origin = camera.transform.position;
            try
            {
                // Render within the same simulation tick. A small pan must not
                // blank the room, expose error shaders or cause a global flash.
                double Mean(Color32[] frame) => frame.Average(c => (.2126*c.r + .7152*c.g + .0722*c.b));
                double baseline = Mean(reference);
                foreach (float offset in new[] { -.12f, .12f })
                {
                    camera.transform.position = origin + camera.transform.right * offset;
                    var frame = Capture(camera, null);
                    Assert.That(Math.Abs(Mean(frame) - baseline), Is.LessThan(6.0));
                    Assert.That(frame.Count(c => c.r > 210 && c.b > 210 && c.g < 30), Is.LessThan(12));
                }
            }
            finally { camera.transform.position = origin; }
        }

        private static void WriteContactSheet(IReadOnlyList<Color32[]> frames, string output)
        {
            const int columns = 4;
            int rows = (frames.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * ThumbWidth, rows * ThumbHeight, TextureFormat.RGB24, false);
            try
            {
                for (int i = 0; i < frames.Count; ++i)
                    sheet.SetPixels32((i % columns) * ThumbWidth, (rows - 1 - i / columns) * ThumbHeight, ThumbWidth, ThumbHeight, frames[i]);
                sheet.Apply();
                File.WriteAllBytes(output, sheet.EncodeToPNG());
            }
            finally { UnityEngine.Object.Destroy(sheet); }
        }

        private static FloorConfiguration Catalog(string path) => Resources.Load<FloorConfiguration>(path)
            ?? throw new InvalidOperationException("Missing " + path);
        private static int SchoolSeed(int root) =>
            (int)Runtime("FamilyPortrait.Floors.ChildhoodCampaign").GetMethod("ThirdSeed", Static)
                .Invoke(null, new object[] { root });
        private static FloorLayout Layout(FloorConfiguration catalog, int root) => FloorGenerator.Generate(catalog,
            SchoolSeed(root), template => template.Identifier == Boss, FloorModifier.None, true);
        private static string Fingerprint(FloorLayout layout) => string.Join("/", layout.Rooms.Select(room =>
            $"{room.Id},{room.Cell.x},{room.Cell.y},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}"));
        private static Type SavingType(string name) =>
            Type.GetType("FamilyPortrait.Saving." + name + ", FamilyPortrait.RunSaving", true);
        private static object Saving(string name) => Activator.CreateInstance(SavingType(name));
        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Instance).SetValue(target, value);
        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Instance).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Instance).Invoke(target, args);
        private static IEnumerator WaitUntil(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 20f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(done(), Is.True, "Timed out waiting for the School scene/room.");
        }
    }
}
#endif
