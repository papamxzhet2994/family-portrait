using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Childhood;
using FamilyPortrait.Cinematics;
using FamilyPortrait.Environment;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Batch-only, read-only capture of the active art catalog using the shipped gameplay camera.
    internal static class ChildhoodIIArtReview
    {
        private const int Width = 1280, Height = 720;
        private const string ScenePath = "Assets/_Game/Scenes/Childhood.unity";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int SampleCount = 128;
        private const string FirstCatalog = "Assets/_Game/Settings/Childhood I Floor.asset";
        private const string ReviewArgument = "-fp-art-floor";

        public static void Capture()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the room review in a separate Unity batch process.");
            var args = System.Environment.GetCommandLineArgs();
            int outputFlag = Array.IndexOf(args, "-fp-art-output");
            if (outputFlag < 0 || outputFlag + 1 == args.Length || args[outputFlag + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException("Expected -fp-art-output <empty directory>.");
            var output = Path.GetFullPath(args[outputFlag + 1]);
            var project = Directory.GetParent(Application.dataPath).FullName;
            int floorFlag = Array.IndexOf(args, ReviewArgument);
            string selection = floorFlag < 0 ? "2" : floorFlag + 1 < args.Length ? args[floorFlag + 1] : "";
            if (selection != "1" && selection != "2" && selection != "all")
                throw new ArgumentException("Expected -fp-art-floor 1, 2 or all.");
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings", "Library" })
                if ((output.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar).StartsWith(
                    Path.Combine(project, folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Write the review outside the project asset, package and settings directories.");
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new ArgumentException("Choose a new, empty output directory.");
            var prior = EditorSceneManager.GetSceneManagerSetup();
            var priorTarget = RenderTexture.active;
            RenderTexture target = null;
            Texture2D texture = null;
            GameObject replica = null, follow = null;
            Directory.CreateDirectory(output);
            try
            {
                var stage = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var roots = stage.GetRootGameObjects();
                var authored = roots.SelectMany(root => root.GetComponentsInChildren<RoomCameraFrame>(true)).Single();
                Stage02Room bedroomFrame = null;
                GameObject bedroom = null;
                if (selection != "2")
                {
                    var owner = roots.SelectMany(root => root.GetComponentsInChildren<Stage02Run>(true)).Single();
                    bedroomFrame = (Stage02Room)new SerializedObject(owner).FindProperty("rooms")
                        .GetArrayElementAtIndex(0).objectReferenceValue;
                    var session = owner.GetComponent<FloorSession>();
                    bedroom = (GameObject)new SerializedObject(session).FindProperty("bedroom").objectReferenceValue;
                    if (bedroomFrame == null || bedroom == null)
                        throw new InvalidOperationException("The CHILDHOOD I opening room is not wired in the scene.");
                }
                replica = Object.Instantiate(authored.gameObject);
                foreach (var root in roots)
                    root.SetActive(false);
                replica.SetActive(true);
                var camera = replica.GetComponent<Camera>();
                var frame = replica.GetComponent<RoomCameraFrame>();
                camera.enabled = true;
                camera.aspect = (float)Width / Height;
                follow = new GameObject("Review actor anchor");
                Member("follow").SetValue(frame, follow.transform);
                target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                if (!target.Create())
                    throw new InvalidOperationException("Capture requires a graphics device; omit -nographics.");
                camera.targetTexture = target;
                texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                if (selection is "1" or "all")
                    CaptureCatalog(false, selection == "all" ? Path.Combine(output, "childhood-i") : output);
                if (selection is "2" or "all")
                    CaptureCatalog(true, selection == "all" ? Path.Combine(output, "childhood-ii") : output);

                void CaptureCatalog(bool second, string folder)
                {
                    var config = second
                        ? Resources.Load<FloorConfiguration>(ChildhoodCampaign.SecondConfiguration)
                        : AssetDatabase.LoadAssetAtPath<FloorConfiguration>(FirstCatalog);
                    if (config == null || config.Templates.Count == 0)
                        throw new InvalidOperationException("Active floor catalog is absent.");
                    var samples = RepresentativeRooms(config, second);
                    Directory.CreateDirectory(folder);
                    var manifest = new List<string> { "template,kind,exits,sample_run_seed,projection,camera_size" };
                    foreach (var template in config.Templates)
                    {
                        if (template == null)
                            throw new InvalidOperationException("The active catalog contains an empty slot.");
                        var sample = samples.TryGetValue(template, out var fromSeed) ? fromSeed : default;
                        if (!second && template.Identifier == "bedroom")
                        {
                            var openingRoom = Object.Instantiate(bedroom, bedroom.transform.position, bedroom.transform.rotation);
                            try
                            {
                                openingRoom.SetActive(true);
                                var view = openingRoom.GetComponent<SharedBedroom>();
                                view.DressForGameplay();
                                follow.transform.position = bedroomFrame.CameraBounds.center;
                                frame.FrameRoom(bedroomFrame.CameraBounds, bedroomFrame.CameraPadding, false);
                                SetCamera(frame, camera);
                                view.Frame(camera);
                                WriteFrame(template.Identifier, sample, RoomKind.Start, template.SupportedExits,
                                    "authored-opening", camera, target, texture, folder, manifest);
                            }
                            finally { Object.DestroyImmediate(openingRoom); }
                        }
                        else
                        {
                            if (template.Environment == null)
                                throw new InvalidOperationException("An active catalog slot does not have a room prefab.");
                            CaptureRoom(template, sample, second, frame, camera, follow.transform, target, texture, folder, manifest);
                        }
                    }
                    File.WriteAllLines(Path.Combine(folder, "rooms.csv"), manifest);
                    Debug.Log($"CHILDHOOD {(second ? "II" : "I")} review: {manifest.Count - 1} gameplay-camera renders " +
                        $"from the active catalog, {samples.Count} catalog entries encountered in {SampleCount} deterministic sample seeds.");
                }
            }
            finally
            {
                RenderTexture.active = priorTarget;
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(follow);
                Object.DestroyImmediate(replica);
                if (target != null)
                {
                    target.Release();
                    Object.DestroyImmediate(target);
                }
                if (prior.Length != 0)
                    EditorSceneManager.RestoreSceneManagerSetup(prior);
            }
        }

        private struct Sample
        {
            public int Seed;
            public FloorRoom Room;
        }

        private static Dictionary<RoomTemplate, Sample> RepresentativeRooms(FloorConfiguration config, bool second)
        {
            var samples = new Dictionary<RoomTemplate, Sample>();
            for (int seed = 0; seed < SampleCount; seed++)
            {
                var layout = FloorGenerator.Generate(config, second ? ChildhoodCampaign.SecondSeed(seed) : seed,
                    second ? t => ChildhoodCampaign.AllowsSecondBoss(t, null) : null, FloorModifier.None, true);
                if (layout.UsedFallback)
                    continue;
                foreach (var room in layout.Rooms)
                    if (room.Template != null && !samples.ContainsKey(room.Template))
                        samples.Add(room.Template, new Sample { Seed = seed, Room = room });
            }
            return samples;
        }

        private static FieldInfo Member(string name) =>
            typeof(RoomCameraFrame).GetField(name, Hidden) ?? throw new MissingFieldException("RoomCameraFrame", name);

        private static void CaptureRoom(RoomTemplate template, Sample sample, bool second, RoomCameraFrame frame, Camera camera,
            Transform follow, RenderTexture target, Texture2D texture, string output, List<string> manifest)
        {
            string id = template.Identifier;
            if (string.IsNullOrEmpty(id) || id.Any(ch => !char.IsLetterOrDigit(ch) && ch != '-' && ch != '_'))
                throw new InvalidOperationException("Unsafe room identifier for capture filename.");
            var room = new GameObject("Review " + id);
            try
            {
                var model = Object.Instantiate(template.Environment, room.transform, false);
                RoomExits exits = sample.Room?.Exits ?? template.SupportedExits;
                RoomKind kind = sample.Room?.Kind ?? template.RoomKinds;
                foreach (var opening in model.GetComponentsInChildren<RoomOpening>(true))
                    if (Enum.TryParse(opening.name, out RoomExits side))
                        opening.SetDoorEnabled((exits & side) != 0);
                var dressing = model.GetComponentInChildren<RoomDressing>(true);
                if (sample.Room != null && dressing != null)
                {
                    bool album = kind == RoomKind.Treasure && id == "keepsake-room" ||
                        kind == RoomKind.Combat && id == "photographs-wall";
                    dressing.Apply(sample.Room.ContentSeed, kind == RoomKind.Sonya ? "RotaryTelephone" :
                        album ? "FamilyAlbum" : null);
                }
                if (second && ChildhoodCampaign.IsNewSecondBoss(id))
                {
                    // Same peripheral geometry as the real room; editor and gameplay are separate assemblies.
                    Type arena = typeof(FloorSession).Assembly.GetType("FamilyPortrait.Floors.ChildhoodIIBossArenaArt", true);
                    arena.GetMethod("Dress", BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(null, new object[] { model.transform, id, template.RoomSize, template.RewardPoint });
                }
                if (second && id is "ch2-folded-luggage" or "ch2-negative-darkroom" or "ch2-supply-counter" or "ch2-disconnected-room")
                {
                    var furniture = typeof(FloorSession).Assembly.GetType("FamilyPortrait.Environment.ChildhoodIILegacyFurnitureArt", true);
                    furniture.GetMethod("Install", BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(null, new object[] { model.transform, id });
                }
                if (second)
                {
                    var gameAssembly=typeof(FloorSession).Assembly;
                    foreach(string type in new[]{"FamilyPortrait.Environment.ChildhoodIILegacyFurnitureArt",
                        "FamilyPortrait.Environment.ChildhoodIILegacyPropsArt"})
                        gameAssembly.GetType(type,true).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic)
                            .Invoke(null,new object[]{model.transform,id});
                    gameAssembly.GetType("FamilyPortrait.Floors.ChildhoodIIPlacement",true)
                        .GetMethod("Apply",BindingFlags.Static|BindingFlags.NonPublic)
                        .Invoke(null,new object[]{model.transform,id,template.RoomSize,Array.Empty<Vector4>(),
                            template.EntryPoints.ToArray().Concat(new[]{template.RewardPoint}).ToArray(),(Func<bool>)(()=>true)});
                }
                var fill = new GameObject("Room fill").AddComponent<Light>();
                fill.transform.SetParent(room.transform, false);
                fill.transform.localPosition = new Vector3(.3f, 5.8f, -.6f);
                fill.type = LightType.Point;
                fill.range = 15f;
                fill.intensity = second ? 7.1f : dressing != null ? 8.25f * dressing.Fill : 6.4f;
                fill.color = !second && kind == RoomKind.Secret ? new Color(.83f, .77f, .67f) : template.FillColor;
                fill.shadows = LightShadows.None;

                bool boss = (kind & RoomKind.Boss) != 0;
                follow.localPosition = Vector3.zero;
                // This is the runtime's regular post-intro room framing, using the authored dimensions.
                Bounds bounds = new Bounds(Vector3.up, new Vector3(template.RoomSize.x, 3f, template.RoomSize.y));
                frame.FrameGameplayRoom(bounds, .45f, true);
                SetCamera(frame, camera);
                WriteFrame(id, sample, kind, exits, boss ? "boss-tracked-center" : "tracked-center",
                    camera, target, texture, output, manifest);
                // The live route uses the shape variants and the current three boss arenas.
                // Inspect the four alternate prefabs with the same lens and tracking limits.
                if (second && System.Environment.GetCommandLineArgs().Contains("-fp-review-alternates") &&
                    id is "ch2-nursery-stage" or "ch2-static-archive" or "ch2-stretched-hall" or "ch2-unwound-toyroom")
                {
                    foreach (int x in new[] { -1, 1 })
                    foreach (int z in new[] { -1, 1 })
                    {
                        follow.localPosition = new Vector3(x * template.RoomSize.x * .28f, 0, z * template.RoomSize.y * .28f);
                        SetCamera(frame, camera);
                        var view = (x < 0 ? "W" : "E") + (z < 0 ? "S" : "N");
                        WriteFrame(id + "-" + view, sample, kind, exits, "tracked-" + view,
                            camera, target, texture, output, manifest);
                    }
                }
            }
            finally
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(room);
            }
        }

        private static void SetCamera(RoomCameraFrame frame, Camera camera)
        {
            // The same distance and perspective lens as the live gameplay camera.
            frame.FrameSettledPreview();
        }

        private static void WriteFrame(string id, Sample sample, RoomKind kind, RoomExits exits, string projection,
            Camera camera, RenderTexture target, Texture2D texture, string output, List<string> manifest)
        {
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            var pixels = texture.GetPixels32();
            var first = pixels[0];
            int distinctSamples = 0;
            for (int i = 0; i < pixels.Length; i += 29)
            {
                var c = pixels[i];
                if (Mathf.Abs(c.r - first.r) + Mathf.Abs(c.g - first.g) + Mathf.Abs(c.b - first.b) > 10)
                    distinctSamples++;
            }
            if (distinctSamples < pixels.Length / (29 * 100))
                throw new InvalidOperationException($"Camera did not produce a usable image for {id}.");
            string path = Path.Combine(output, id + ".png");
            if (File.Exists(path))
                throw new InvalidOperationException("Duplicate active room identifier: " + id);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            manifest.Add(string.Join(",", id, ((int)kind).ToString(CultureInfo.InvariantCulture),
                ((int)exits).ToString(CultureInfo.InvariantCulture),
                sample.Room == null ? "" : sample.Seed.ToString(CultureInfo.InvariantCulture),
                projection, camera.GetComponent<RoomCameraFrame>().ViewHalfHeight.ToString("F3", CultureInfo.InvariantCulture)));
        }
    }
}
