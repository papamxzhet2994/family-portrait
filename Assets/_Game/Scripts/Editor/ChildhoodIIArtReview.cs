using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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
                var config = Resources.Load<FloorConfiguration>(ChildhoodCampaign.SecondConfiguration);
                if (config == null || config.Templates.Count == 0)
                    throw new InvalidOperationException("Active CHILDHOOD II catalog is absent.");
                var samples = RepresentativeRooms(config);
                var roots = stage.GetRootGameObjects();
                var authored = roots.SelectMany(root => root.GetComponentsInChildren<RoomCameraFrame>(true)).Single();
                replica = Object.Instantiate(authored.gameObject);
                foreach (var root in roots)
                    root.SetActive(false);
                replica.SetActive(true);
                var camera = replica.GetComponent<Camera>();
                var frame = replica.GetComponent<RoomCameraFrame>();
                camera.enabled = true;
                camera.orthographic = true;
                camera.aspect = (float)Width / Height;
                follow = new GameObject("Review actor anchor");
                Member("follow").SetValue(frame, follow.transform);
                target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                if (!target.Create())
                    throw new InvalidOperationException("Capture requires a graphics device; omit -nographics.");
                camera.targetTexture = target;
                texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                var manifest = new List<string> { "template,kind,exits,sample_run_seed,projection,camera_size" };
                foreach (var template in config.Templates)
                {
                    if (template == null || template.Environment == null)
                        throw new InvalidOperationException("An active catalog slot does not have a room prefab.");
                    var sample = samples.TryGetValue(template, out var fromSeed) ? fromSeed : default;
                    CaptureRoom(template, sample, frame, camera, follow.transform, target, texture, output, manifest);
                }
                File.WriteAllLines(Path.Combine(output, "rooms.csv"), manifest);
                Debug.Log($"CHILDHOOD II review: {manifest.Count - 1} gameplay-camera renders from the active catalog, " +
                    $"{samples.Count} catalog entries encountered in {SampleCount} deterministic sample seeds.");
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

        private static Dictionary<RoomTemplate, Sample> RepresentativeRooms(FloorConfiguration config)
        {
            var samples = new Dictionary<RoomTemplate, Sample>();
            for (int seed = 0; seed < SampleCount; seed++)
            {
                var layout = FloorGenerator.Generate(config, ChildhoodCampaign.SecondSeed(seed), null, FloorModifier.None, true);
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

        private static void CaptureRoom(RoomTemplate template, Sample sample, RoomCameraFrame frame, Camera camera,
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
                var fill = new GameObject("Room fill").AddComponent<Light>();
                fill.transform.SetParent(room.transform, false);
                fill.transform.localPosition = new Vector3(.3f, 5.8f, -.6f);
                fill.type = LightType.Point;
                fill.range = 15f;
                fill.intensity = 7.1f;
                fill.color = template.FillColor;
                fill.shadows = LightShadows.None;

                bool boss = (kind & RoomKind.Boss) != 0;
                follow.localPosition = Vector3.zero;
                // This is the runtime's regular post-intro room framing, using the authored dimensions.
                Bounds bounds = new Bounds(Vector3.up, new Vector3(template.RoomSize.x, boss ? 3.75f : 3f, template.RoomSize.y));
                frame.FrameRoom(bounds, .45f, !boss, boss);
                Vector3 position = (Vector3)typeof(RoomCameraFrame).GetMethod("RoomTarget", Hidden).Invoke(frame, null);
                camera.transform.SetPositionAndRotation(position, (Quaternion)Member("orientation").GetValue(frame));
                camera.orthographicSize = (float)Member("destinationZoom").GetValue(frame);
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply();
                string path = Path.Combine(output, id + ".png");
                if (File.Exists(path))
                    throw new InvalidOperationException("Duplicate active room identifier: " + id);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                manifest.Add(string.Join(",", id, ((int)kind).ToString(CultureInfo.InvariantCulture),
                    ((int)exits).ToString(CultureInfo.InvariantCulture),
                    sample.Room == null ? "" : sample.Seed.ToString(CultureInfo.InvariantCulture),
                    boss ? "arena" : "tracked-center", camera.orthographicSize.ToString("F3", CultureInfo.InvariantCulture)));
            }
            finally
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(room);
            }
        }
    }
}
