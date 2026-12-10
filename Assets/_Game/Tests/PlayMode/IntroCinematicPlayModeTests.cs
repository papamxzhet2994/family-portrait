using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class IntroCinematicPlayModeTests
    {
        private const string SaveOverride = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string CaptureDirectory = "FP_INTRO_CAPTURE_DIR";
        private const string FullPlayback = "FP_INTRO_FULL_PLAYBACK";
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string directory, previous;
        private InputSettings.BackgroundBehavior background;
        private Gamepad pad;

        [SetUp]
        public void SetUp()
        {
            previous = System.Environment.GetEnvironmentVariable(SaveOverride);
            directory = Path.Combine(Path.GetTempPath(), "fp-intro-tests-" + Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(SaveOverride, directory);
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(SaveOverride, previous);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }

        [UnityTest]
        public IEnumerator DinnerBlockingMovesActorsAndChairsBeforeThePhotograph()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var nodes = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform sonya = nodes.Single(t => t.name == "Соня · сестра").Find("Aunt");
            Transform elena = nodes.Single(t => t.name == "Елена · мать").Find("Mother");
            Transform chair = nodes.Single(t => t.name == "Walnut dining chair · 4");
            Transform left = sonya.Find("Left hip/Left knee/Foot");
            Transform right = sonya.Find("Right hip/Right knee/Foot");
            director.time = 17.50;
            director.Evaluate();
            yield return null;
            Vector3 seated = sonya.position;
            Vector3 motherSeated = elena.position;
            const string modelName = "Family dining chair - fitted visual";
            var replacements = nodes.Where(t => t.name == modelName).ToArray();
            Assert.That(replacements.Length, Is.EqualTo(7));
            Transform chairVisual = chair.Find(modelName);
            Assert.That(chairVisual, Is.Not.Null, "The authored chair keeps its matching Timeline target.");
            Assert.That(chairVisual.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            Assert.That(chair.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled), Is.EqualTo(1));
            Vector3 chairVisualStart = chairVisual.position;
            Vector3 chairStart = chair.position;
            director.time = 21.67;
            director.Evaluate();
            yield return null;
            Assert.That(sonya.position.y - seated.y, Is.GreaterThan(.26f), "Sonya stands, not just moves her arms.");
            Assert.That(Vector3.Distance(chair.position, chairStart), Is.GreaterThan(.48f), "Her chair moves with the rise.");
            Assert.That(Vector3.Distance(chairVisual.position, chairVisualStart), Is.GreaterThan(.46f), "The new visual follows the chair movement.");
            float span = 0f, floor = float.MaxValue, travel = 0f;
            Vector3 previous = sonya.position;
            for (double t = 21.7; t < 26; t += 1.0 / 24)
            {
                director.time = t;
                director.Evaluate();
                yield return null;
                span = Mathf.Max(span, Mathf.Abs(left.position.y - right.position.y));
                floor = Mathf.Min(floor, left.position.y, right.position.y);
                Assert.That(Vector3.Distance(sonya.position, previous), Is.LessThan(.15f), "No teleport during the crossing.");
                travel += Vector3.Distance(sonya.position, previous);
                previous = sonya.position;
            }
            Assert.That(span, Is.GreaterThan(.035f), "Feet lift separately during the actual steps.");
            Assert.That(floor, Is.GreaterThan(-.06f), "Sole contacts must not sink through the floor.");
            Assert.That(Vector3.Distance(sonya.position, seated), Is.GreaterThan(1.15f), "She has moved around the table.");
            Assert.That(travel, Is.GreaterThan(1.0f), "After standing, Sonya walks at least a metre before the invitation.");
            director.time = 36.68;
            director.Evaluate();
            yield return null;
            Assert.That(elena.position.y - motherSeated.y, Is.GreaterThan(.27f));
            Assert.That(Vector3.Distance(elena.position, motherSeated), Is.GreaterThan(1.4f));
            Vector3 settled = elena.position;
            director.time = 17.50;
            director.Evaluate();
            yield return null;
            Assert.That(Vector3.Distance(sonya.position, seated), Is.LessThan(.005f));
            director.time = 36.68;
            director.Evaluate();
            yield return null;
            Assert.That(Vector3.Distance(elena.position, settled), Is.LessThan(.005f));
        }


        [UnityTest]
        public IEnumerator DirectorCutStartsOnMovingCandlesAndOpensOutToTheFamily()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            var camera = Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var cake = GameObject.Find("Birthday cake and candles").transform;
            var flame = cake.Find("Candle flame · film 1");
            Assert.That(flame, Is.Not.Null);

            director.time = .61;
            director.Evaluate();
            yield return null;
            float detail = Vector3.Distance(camera.transform.position, cake.position);
            Assert.That(detail, Is.InRange(.35f, 1.60f));
            Assert.That(flame.localScale.x, Is.InRange(.008f, .036f));
            Assert.That(flame.localScale.z, Is.InRange(.008f, .036f));
            var firstFlame = flame.localRotation;

            director.time = 1.20;
            director.Evaluate();
            yield return null;
            Assert.That(Quaternion.Angle(firstFlame, flame.localRotation), Is.GreaterThan(.3f));

            director.time = 1.88;
            director.Evaluate();
            yield return null;
            Assert.That(Vector3.Distance(camera.transform.position, cake.position), Is.GreaterThan(detail + 1.7f),
                "Cut from the local candle detail to a composed wide of the family.");
            Assert.That(camera.orthographic, Is.False);
        }

        [UnityTest]
        public IEnumerator ListeningBeatsStayContinuousAndCanBeSought()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);

            var cast = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Joint(string name, string path) => cast.Single(node => node.name == name).Find(path);
            Transform sonyaHead = Joint("Соня · сестра", "Aunt/Head");
            Transform sonyaElbow = Joint("Соня · сестра", "Aunt/Left shoulder/Left elbow");
            Transform elenaHead = Joint("Елена · мать", "Mother/Head");
            Transform viktorHead = Joint("Виктор · отец", "Father/Head");
            var actors = new[] { sonyaHead, sonyaElbow, elenaHead, viktorHead };
            Assert.That(actors.All(bone => bone != null), Is.True);

            director.time = 18.30;
            director.Evaluate();
            yield return null;
            var initial = actors.Select(bone => bone.localRotation).ToArray();
            var previous = (Quaternion[])initial.Clone();
            var motion = new float[actors.Length];
            Quaternion[] interruption = null;
            for (int i = 1; i <= 105; i++)
            {
                director.time = 18.30 + i / 30.0;
                director.Evaluate();
                yield return null;
                if (i == 39)
                    interruption = actors.Select(bone => bone.localRotation).ToArray();
                for (int j = 0; j < actors.Length; j++)
                {
                    Quaternion pose = actors[j].localRotation;
                    Assert.That(Quaternion.Angle(previous[j], pose), Is.LessThan(10f), actors[j].name);
                    motion[j] = Mathf.Max(motion[j], Quaternion.Angle(initial[j], pose));
                    previous[j] = pose;
                }
            }

            Assert.That(motion[0], Is.GreaterThan(19f), "Sonya should visibly redirect her attention.");
            Assert.That(motion[1], Is.GreaterThan(12f), "Her interrupted gesture needs real elbow movement.");
            Assert.That(motion[2], Is.GreaterThan(10f), "Elena reacts while Sonya speaks.");
            Assert.That(motion[3], Is.GreaterThan(10f), "Viktor reacts even without a line.");
            director.time = 19.60;
            director.Evaluate();
            yield return null;
            for (int j = 0; j < actors.Length; j++)
                Assert.That(Quaternion.Angle(interruption[j], actors[j].localRotation), Is.LessThan(.15f),
                    "The pose must come from the film time, not previous animation history.");
        }

        [UnityTest]
        public IEnumerator TimelinePlaybackAndNaturalHandoffRestoreControl()
        {
            yield return EnterThroughMainMenu();
            PlayableDirector director = Director();
            Assert.That(director.duration, Is.EqualTo(100.2).Within(.12),
                "Preserve the accepted duration and the dialogue/pulse timing.");
            Assert.That(Find("FamilyPortrait.Combat.PlayerCombat"), Is.Null,
                "The additively loaded player must not activate during the film.");
            double first = director.time;
            yield return new WaitForSecondsRealtime(.32f);
            Assert.That(director.time, Is.GreaterThan(first));

            bool full = System.Environment.GetEnvironmentVariable(FullPlayback) == "1";
            if (!full)
            {
                // Seek into the camera handoff, then let the actual Timeline end signal perform the transition.
                director.time = director.duration - .55;
                director.Evaluate();
            }
            if (full)
                yield return ObserveContinuousPlayback(director);
            else
                yield return Until(GameplayReady, 20f, "natural Intro-to-Childhood handoff");
            Assert.That(Camera.main.orthographic, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(GameObject.Find("Floor map"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator IntroCanBeReopenedAndHeldSkipDoesNotPauseChildhood()
        {
            pad = InputSystem.AddDevice<Gamepad>();
            yield return EnterThroughMainMenu();
            PlayableDirector first = Director();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Until(() => first == null && !SceneManager.GetSceneByName("Childhood").isLoaded,
                20f, "clean up the first cinema and its preloaded bedroom");
            yield return EnterThroughMainMenu();

            PlayableDirector replay = Director();
            Assert.That(replay.time, Is.LessThan(6.0), "Restart the film instead of resuming its old Timeline time.");
            InputSystem.QueueStateEvent(pad, default(GamepadState));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.Start));
            yield return Until(GameplayReady, 20f, "hold Start to skip the replay");
            InputSystem.QueueStateEvent(pad, default(GamepadState));
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f), "Skip must not spill into the pause menu.");
            Assert.That(AudioListener.pause, Is.False);
        }

        [UnityTest]
        public IEnumerator CaptureIntroMovieCameraAtAuthoredBeats()
        {
            string target = System.Environment.GetEnvironmentVariable(CaptureDirectory);
            if (string.IsNullOrWhiteSpace(target) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore(CaptureDirectory + " and a graphics device are required for native camera captures.");

            yield return EnterThroughMainMenu();
            var director = Director();
            Camera view = Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            Directory.CreateDirectory(target);
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            (double time, string key)[] beats =
            {
                (.72, "candle-insert"), (2.27, "dinner"), (5.88, "elena"), (11.8, "viktor"), (15.1, "adam-table"), (20.60, "sonya"),
                (17.31, "comparison"), (18.28, "comparison-adam"), (19.66, "sonya-interrupts"), (21.16, "after-interruption"), (23.12, "elena-answers"), (25.61, "invitation"), (30.65, "reaction"), (32.34, "elena-rises"), (34.70, "elena-crosses"), (40.82, "father-rises"), (45.20, "family-photo"), (47.16, "photo-print"), (54.65, "hall"), (58.04, "door-latch"),
                (65.70, "phone"), (71.05, "headphones-voices"), (73.55, "desk-tv-reveal"), (74.24, "desk-tv-signal"), (76.50, "bedroom"), (80.07, "first-knock"), (83.87, "hold-breath"), (89.48, "scream"),
                (92.28, "doorway-title"), (96.50, "game-camera-transition")
            };
            var bedroom = SceneManager.GetSceneByName("Childhood").GetRootGameObjects()
                .Single(root => root.name == "Apartment \u00B7 adult bedroom").transform;
            var bed = bedroom.Find("Adam bedroom bed - authored visual");
            Assert.That(bed, Is.Not.Null);
            Assert.That(bed.gameObject.activeInHierarchy, Is.True);
            Assert.That(bed.GetComponentsInChildren<Renderer>().Length, Is.GreaterThanOrEqualTo(4));
            var seat = bedroom.InverseTransformPoint(bed.Find("SitAnchor").position);
            Assert.That(seat.x, Is.EqualTo(11.24f).Within(.002f));
            Assert.That(seat.z, Is.EqualTo(-.94f).Within(.002f));

            var television = bedroom.Find("Desk insert \u00B7 childhood television/TelevisionScreen")
                .GetComponentInChildren<MeshRenderer>(true);
            Assert.That(television.sharedMaterial.shader.name, Is.EqualTo("FamilyPortrait/Intro Bedroom CRT Signal"));
            bool sawBedroomTelevision = false;
            var index = new StringBuilder("frame\tseconds\n");
            foreach (var (time, key) in beats)
            {
                // Manual time keeps expensive renders from advancing the DSP clock after a seek.
                director.time = time;
                director.Evaluate();
                yield return null; // late acting, lighting, and pose constraints evaluate before capture
                Assert.That(director.time, Is.EqualTo(time).Within(.02), key);
                Assert.That(view.isActiveAndEnabled, Is.True, key);
                string name = (time * 100).ToString("00000", CultureInfo.InvariantCulture) + "-" + key + ".png";
                CanvasGroup title = GameObject.Find("FAMILY PORTRAIT — title")?.GetComponent<CanvasGroup>();
                bool titleBeat = time >= 92 && time < 93;
                Assert.That(title, Is.Not.Null, "Intro title must be connected to the active camera pass.");
                Assert.That(title.alpha, titleBeat ? Is.GreaterThan(.1f) : Is.LessThan(.01f), key);
                if (key == "elena-answers")
                {
                    var model = GameObject.Find("Family CRT - fitted cabinet");
                    Assert.That(model, Is.Not.Null);
                    var cabinet = model.transform.Find("Cabinet").GetComponent<MeshRenderer>();
                    var glass = model.transform.parent.Find("Phosphor glass").GetComponent<MeshRenderer>();
                    Assert.That(cabinet.gameObject.activeInHierarchy && cabinet.enabled, Is.True);
                    Assert.That(glass.gameObject.activeInHierarchy && glass.enabled, Is.True);
                    Assert.That(GameObject.Find("Sideboard \u00B7 original beveled CRT"), Is.Null);
                    Assert.That(GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view), cabinet.bounds),
                        Is.True, "The Model 21 cabinet must be in the actual intro camera shot.");
                }
                if (television.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(
                    GeometryUtility.CalculateFrustumPlanes(view), television.bounds))
                    sawBedroomTelevision = true;
                Capture(view, Path.Combine(target, name), title.GetComponentInParent<Canvas>());
                index.AppendLine(name + "\t" + time.ToString("F2", CultureInfo.InvariantCulture));
            }
            Assert.That(sawBedroomTelevision, Is.True, "The bedroom CRT must be in at least one authored frame.");
            File.WriteAllText(Path.Combine(target, "intro-frames.tsv"), index.ToString());
#if UNITY_EDITOR
            if (System.Environment.GetEnvironmentVariable("FP_INTRO_DIRECTOR_REEL") == "1")
            {
                var overlay = GameObject.Find("FAMILY PORTRAIT — title").GetComponentInParent<Canvas>();
                yield return ExportDirectorReel(director, view, overlay, Path.Combine(target, "family-portrait-director-reel.mp4"));
            }
#endif
        }


#if UNITY_EDITOR
        private static IEnumerator ExportDirectorReel(PlayableDirector director, Camera camera, Canvas overlay, string output)
        {
            const int Width = 960, Height = 540, Rate = 24;
            var attributes = new UnityEditor.Media.VideoTrackAttributes
            {
                width = Width, height = Height, frameRate = new UnityEditor.Media.MediaRational(Rate)
            };
            var previousActive = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var priorMode = overlay.renderMode;
            var priorCamera = overlay.worldCamera;
            float priorDistance = overlay.planeDistance;
            var target = RenderTexture.GetTemporary(Width, Height, 24);
            var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var sections = new[] { (from: 18.35, length: 9.40), (from: 31.52, length: 5.18) };
            try
            {
                overlay.renderMode = RenderMode.ScreenSpaceCamera;
                overlay.worldCamera = camera;
                overlay.planeDistance = Mathf.Max(.12f, camera.nearClipPlane + .02f);
                using var encoder = new UnityEditor.Media.MediaEncoder(output, attributes);
                var request = new RenderPipeline.StandardRequest { destination = target };
                foreach (var section in sections)
                for (int i = 0; i < Mathf.RoundToInt((float)section.length * Rate); i++)
                {
                    director.time = section.from + i / (double)Rate;
                    director.Evaluate();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    image.Apply(false, false);
                    RenderTexture.active = previousActive;
                    Assert.That(encoder.AddFrame(image), Is.True, "Could not encode the current Unity camera frame.");
                }
            }
            finally
            {
                overlay.renderMode = priorMode;
                overlay.worldCamera = priorCamera;
                overlay.planeDistance = priorDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }
#endif

        private static IEnumerator ObserveContinuousPlayback(PlayableDirector director)
        {
            var samples = new System.Collections.Generic.List<float>(8192);
            float deadline = Time.realtimeSinceStartup + 125f;
            while (!GameplayReady() && Time.realtimeSinceStartup < deadline)
            {
                if (director != null && director.time > 2 && director.time < 99)
                    samples.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
            Assert.That(GameplayReady(), Is.True, "Timed out: full uninterrupted Intro handoff");
            Assert.That(samples.Count, Is.GreaterThan(30));
            samples.Sort();
            string target = System.Environment.GetEnvironmentVariable(CaptureDirectory);
            string measure = FormattableString.Invariant($"editor-batch samples={samples.Count}, p50={samples[samples.Count / 2]:F2}ms, p95={samples[(samples.Count - 1) * 95 / 100]:F2}ms");
            TestContext.WriteLine(measure);
            if (!string.IsNullOrEmpty(target))
            {
                Directory.CreateDirectory(target);
                File.WriteAllText(Path.Combine(target, "intro-editor-frametimes.txt"), measure);
            }
        }

        private static IEnumerator EnterThroughMainMenu()
        {
            if (SceneManager.GetActiveScene().name != "MainMenu")
                yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Until(() => Find("FamilyPortrait.UI.MainMenuController") != null, 20f, "main menu");
            yield return null;
            Component menu = Find("FamilyPortrait.UI.MainMenuController");
            menu.GetType().GetMethod("NewGame", Instance).Invoke(menu, null);
            var normal = GameObject.Find("Normal difficulty option");
            Assert.That(normal, Is.Not.Null, "normal difficulty option after New Game");
            normal.GetComponent<Button>().onClick.Invoke();
            yield return Until(() =>
            {
                if (SceneManager.GetActiveScene().name != "Intro")
                    return false;
                var sequence = Find("FamilyPortrait.Cinematics.IntroSequence");
                return sequence != null && sequence.GetType().GetProperty("Destination", Instance).GetValue(sequence)
                    is Component && sequence.GetComponent<PlayableDirector>().state == PlayState.Playing;
            }, 45f, "Intro scene and the preloaded Childhood room");
        }

        private static Component Find(string name) =>
            UnityEngine.Object.FindFirstObjectByType(Type.GetType(name + ", Assembly-CSharp", true)) as Component;

        private static PlayableDirector Director() =>
            Find("FamilyPortrait.Cinematics.IntroSequence").GetComponent<PlayableDirector>();

        private static bool GameplayReady()
        {
            if (SceneManager.GetActiveScene().name != "Childhood" || SceneManager.GetSceneByName("Intro").isLoaded)
                return false;
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            return player != null && (bool)player.GetType().GetProperty("CanControl", Instance).GetValue(player);
        }

        private static IEnumerator Until(Func<bool> ready, float wait, string step)
        {
            float end = Time.realtimeSinceStartup + wait;
            while (!ready() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(ready(), Is.True, "Timed out: " + step);
        }

        private static void Capture(Camera camera, string output, Canvas overlay)
        {
            const int Width = 1280, Height = 720;
            RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var priorMode = overlay.renderMode;
            var priorCamera = overlay.worldCamera;
            float priorDistance = overlay.planeDistance;
            try
            {
                overlay.renderMode = RenderMode.ScreenSpaceCamera;
                overlay.worldCamera = camera;
                overlay.planeDistance = Mathf.Max(.12f, camera.nearClipPlane + .02f);
                Canvas.ForceUpdateCanvases();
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
                Assert.That(image.GetPixels32().Where((_, i) => (i & 511) == 0)
                    .Select(pixel => ((int)pixel.r + pixel.g + pixel.b) / 3).Distinct().Count(),
                    Is.GreaterThan(15), "Blank camera frame: " + output);
                File.WriteAllBytes(output, image.EncodeToPNG());
            }
            finally
            {
                overlay.renderMode = priorMode;
                overlay.worldCamera = priorCamera;
                overlay.planeDistance = priorDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }
    }
}
