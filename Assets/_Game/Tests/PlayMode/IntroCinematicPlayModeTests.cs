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
                (1.3, "dinner"), (11.8, "viktor"), (15.1, "adam-table"), (20.60, "sonya"),
                (30.65, "reaction"), (45.20, "family-photo"), (54.65, "hall"),
                (65.70, "phone"), (76.50, "bedroom"), (89.48, "scream"),
                (92.28, "doorway-title"), (96.50, "game-camera-transition")
            };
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
                Capture(view, Path.Combine(target, name), title.GetComponentInParent<Canvas>());
                index.AppendLine(name + "\t" + time.ToString("F2", CultureInfo.InvariantCulture));
            }
            File.WriteAllText(Path.Combine(target, "intro-frames.tsv"), index.ToString());
        }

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
