using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class PolishRouteTests
    {
        private Gamepad pad;
        private const string OverrideRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private string directory, previous;
        private InputSettings.BackgroundBehavior background;

        [SetUp]
        public void SetUp()
        {
            previous = System.Environment.GetEnvironmentVariable(OverrideRoot);
            directory = Path.Combine(Path.GetTempPath(), "fp-polish-" + Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(OverrideRoot, directory);
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        // The game lives in Assembly-CSharp. Resolve the component at the test boundary.
        private static Component Find(string type) =>
            (Component)UnityEngine.Object.FindFirstObjectByType(Type.GetType(type + ", Assembly-CSharp", true));

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            pad = null;
            InputSystem.settings.backgroundBehavior = background;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(OverrideRoot, previous);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }

        [UnityTest]
        public IEnumerator HeldSkipDoesNotPauseAndPauseSettingsKeepTheGameFrozen()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Invoke(Find("FamilyPortrait.UI.MainMenuController"), "NewGame");
            GameObject.Find("Normal difficulty option").GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Intro", "new game opens intro");
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Childhood", "held Start skips intro");
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            Assert.That(run, Is.Not.Null);
            Assert.That(run.GetType().GetProperty("Floor").GetValue(run), Is.Not.Null);
            Assert.That(GameObject.Find("Floor map"), Is.Not.Null);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return WaitUntil(() => Time.timeScale == 0f, "a second Start press opens pause");
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Does.StartWith("Продолжить"));
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text,
                Is.EqualTo("Продолжить"), "The caption must not assume a fixed keyboard pause binding.");
            var settings = GameObject.Find("Настройки").GetComponent<Button>();
            settings.onClick.Invoke();
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponent<Slider>(), Is.Not.Null);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(AudioListener.pause, Is.True);
            var camera = Camera.main;
            Vector3 position = camera.transform.position;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(camera.transform.position, Is.EqualTo(position));

            Queue();
            yield return null;
            Queue(GamepadButton.East);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(settings.gameObject));
            Assert.That(Time.timeScale, Is.Zero);

            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return WaitUntil(() => Time.timeScale == 1f, "Start closes pause settings");
            Assert.That(AudioListener.pause, Is.False);
        }

        [UnityTest]
        public IEnumerator FamilyAlbumAssetsLoadOnMenuAndGameplay()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var cover = UnityEngine.Object.FindObjectsByType<Image>(FindObjectsSortMode.None)
                .Single(x => x.name == "Album / Cover paper");
            Assert.That(cover.sprite, Is.SameAs(Resources.Load<Sprite>("Ink/Spread")));
            Assert.That(cover.sprite, Is.Not.Null);
            Assert.That(cover.raycastTarget, Is.False);
            foreach (string clip in new[] { "Ink/Page", "Ink/Graphite" })
                Assert.That(Resources.Load<AudioClip>(clip), Is.Not.Null, clip);
            Assert.That(GameObject.Find("Album / Cover annotation"), Is.Null);
            Assert.That(GameObject.Find("Album / Cover page no."), Is.Null);
            var edition = GameObject.Find("Demo version").GetComponent<Text>();
            Assert.That(edition.text, Does.Contain(Application.version));
            Assert.That(edition.raycastTarget, Is.False);
            var title = GameObject.Find("Title line 1").GetComponent<Text>();
            Assert.That(title.font, Is.Not.Null);
            Assert.That(title.font.HasCharacter('Ж'), Is.True, "Album headings support Cyrillic.");
            yield return new WaitForSecondsRealtime(.55f); // Allow the menu's title entrance to finish.
            Canvas.ForceUpdateCanvases();
            var secondLine = GameObject.Find("Title line 2").GetComponent<Text>();
            foreach (var line in new[] { title, secondLine })
            {
                Assert.That(line.canvasRenderer.GetInheritedAlpha(), Is.GreaterThan(.9f));
                Assert.That(line.cachedTextGenerator.vertexCount, Is.GreaterThanOrEqualTo(line.text.Length * 4),
                    $"The canvas must produce glyph geometry for {line.text}.");
            }
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Новая игра"));

            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return null;
            Assert.That(GameObject.Find("Pulse label"), Is.Null);
            Assert.That(GameObject.Find("Hit points").GetComponent<Text>().text, Is.EqualTo("6 / 6"));
            var stitch = GameObject.Find("Pulse cell 1").transform.Find("Fill").GetComponent<Image>();
            Assert.That(stitch.sprite, Is.Not.Null);
            Assert.That(stitch.type, Is.EqualTo(Image.Type.Filled));
            var hollow = stitch.transform.parent.GetComponent<Image>();
            Assert.That(hollow.sprite, Is.Not.Null);
            Assert.That(hollow.sprite, Is.Not.SameAs(stitch.sprite));
            Assert.That(stitch.sprite.texture, Is.SameAs(Resources.Load<Texture2D>("Ink/Marks")));
            Assert.That(GameObject.Find("Coins").GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(GameObject.Find("Torn plan").GetComponent<Image>().raycastTarget, Is.False);
            var map = GameObject.Find("Floor map").GetComponent<Graphic>();
            Assert.That(map.raycastTarget, Is.False);
            bool memoryLost = (bool)map.GetType().GetProperty("MemoryLost",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map);
            Assert.That(map.transform.Find("Заголовок схемы").GetComponent<Text>().text,
                Is.EqualTo(memoryLost ? "План по памяти" : "План квартиры"));
        }

        [Test]
        public void RunResultNeverShowsInternalNamesForUnknownDamageSources()
        {
            var presenter = Type.GetType("FamilyPortrait.Childhood.RunReportPresentation, Assembly-CSharp", true);
            var opponent = presenter.GetMethod("Opponent", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(opponent.Invoke(null, new object[] { "unmapped_internal_id" }), Is.EqualTo("Неизвестный источник"));
            Assert.That(opponent.Invoke(null, new object[] { "electrical_fault" }), Is.EqualTo("Повреждённый удлинитель"));
        }

        [UnityTest]
        public IEnumerator ScreamRepeatsPulseWithoutRestartingVoice()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitUntil(() => GameObject.Find("Adam scream - attack") != null);
            var audio = Find("FamilyPortrait.Audio.Stage02Audio");
            var attack = GameObject.Find("Adam scream - attack").GetComponent<AudioSource>();
            var resonance = GameObject.Find("Adam scream - resonance").GetComponent<AudioSource>();
            var pressure = GameObject.Find("Adam scream - air pressure").GetComponent<AudioSource>();
            var origin = new Vector3(1f, 1.4f, 0f);

            Invoke(audio, "PlayScream", origin, false, 1f / 2.2f);
            Assert.That(attack.clip.name, Is.EqualTo("Scream Attack"));
            Assert.That(resonance.clip.name, Is.EqualTo("Scream Resonance"));
            Assert.That(resonance.loop, Is.True);
            Assert.That(pressure.isPlaying, Is.True);

            // A sentinel pitch proves the repeat does not reset either source.
            attack.pitch = .8f;
            resonance.pitch = .8f;
            Invoke(audio, "PlayScream", origin + Vector3.right, false, 1f / 2.2f);
            Assert.That(attack.pitch, Is.EqualTo(.8f));
            Assert.That(resonance.pitch, Is.EqualTo(.8f));
            Assert.That(resonance.transform.position, Is.EqualTo(origin + Vector3.right));
            Assert.That(pressure.transform.position, Is.EqualTo(origin + Vector3.right));

            Invoke(audio, "EndScream");
            Invoke(audio, "PlayScream", origin, true, 1f / 2.2f);
            Assert.That(attack.clip.name, Is.EqualTo("Scream Attack"),
                "A quick re-press intentionally stitches the previous vocal phrase.");
            Invoke(audio, "CutScream");
            Invoke(audio, "PlayScream", origin, true, 1f / 2.2f);
            Assert.That(attack.clip.name, Is.EqualTo("Overdrive Attack"));
            Assert.That(resonance.clip.name, Is.EqualTo("Overdrive Resonance"));
            Assert.That(attack.pitch, Is.InRange(.975f, 1.025f));
            Invoke(audio, "CutScream");
            Assert.That(resonance.volume, Is.Zero);
            Assert.That(pressure.isPlaying, Is.False);
        }

        [UnityTest]
        public IEnumerator ItemVoiceUsesBoundedSourcesWithoutReopeningTheThroat()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitUntil(() => GameObject.Find("Adam scream - attack") != null);
            var audio = Find("FamilyPortrait.Audio.Stage02Audio");
            var attack = GameObject.Find("Adam scream - attack").GetComponent<AudioSource>();
            var throat = GameObject.Find("Adam scream - resonance");
            var echo = GameObject.Find("Adam scream - Delay tap").GetComponent<AudioSource>();
            var accent = GameObject.Find("Adam scream - charge accent").GetComponent<AudioSource>();
            var method = audio.GetType().GetMethod("PlayItemScream", BindingFlags.Instance | BindingFlags.NonPublic);
            var tap = audio.GetType().GetMethod("PlayScreamEcho", BindingFlags.Instance | BindingFlags.NonPublic);
            Vector3 position = new Vector3(1f, 1.4f, 0f);

            method.Invoke(audio, new object[] { position, false, .45f, true, true, false, false });
            Assert.That(throat.GetComponent<AudioChorusFilter>().enabled, Is.True);
            Assert.That(throat.GetComponent<AudioLowPassFilter>().enabled, Is.True);
            Assert.That(attack.pitch, Is.LessThan(.91f));
            attack.pitch = .79f;
            method.Invoke(audio, new object[] { position, false, .45f, true, true, true, false });
            Assert.That(attack.pitch, Is.EqualTo(.79f), "Overdrive must not reopen an existing phrase");
            Assert.That(accent.clip.name, Is.EqualTo("Scream Charge Accent"));

            tap.Invoke(audio, new object[] { position });
            Assert.That(echo.clip.name, Is.EqualTo("Scream Delay Tap"));
            Invoke(audio, "CutScream");
            Assert.That(accent.isPlaying, Is.False);
            Assert.That(echo.isPlaying, Is.False);
            Assert.That(throat.GetComponent<AudioSource>().volume, Is.Zero);
        }

        [UnityTest]
        public IEnumerator RecordedFoleyPlaysFromTheLiveRunAndHonorsPause()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitUntil(() => GameObject.Find("Gameplay SFX 1") != null, "gameplay audio");
            var audio = Find("FamilyPortrait.Audio.Stage02Audio");
            var voices = audio.GetComponentsInChildren<AudioSource>()
                .Where(source => source.name.StartsWith("Gameplay SFX ", StringComparison.Ordinal)).ToArray();
            Assert.That(voices.Length, Is.GreaterThanOrEqualTo(4));
            var position = new Vector3(1f, 0f, 1f);
            string lastStep = null;
            for (int i = 0; i < 6; i++)
            {
                foreach (var voice in voices) voice.Stop();
                Invoke(audio, "PlayStep", position);
                var step = voices.Single(voice => voice.isPlaying);
                Assert.That(step.clip.name, Does.StartWith("Step").And.Not.EqualTo(lastStep));
                Assert.That(step.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
                lastStep = step.clip.name;
            }

            foreach (var (method, name, args) in new[] {
                ("PlayDoor", "DoorOpen", new object[] { position, false }),
                ("PlayDoor", "DoorClose", new object[] { position, true }),
                ("PlayHit", "Hit", new object[] { position }),
                ("PlayHurt", "Adam Hurt", new object[] { position }),
                ("PlayPickup", "Pickup", new object[] { position }),
                ("PlayRoomClear", "Room Clear", new object[] { position }),
                ("PlayBreak", "Break", new object[] { position })
            })
            {
                foreach (var voice in voices) voice.Stop();
                Invoke(audio, method, args);
                var played = voices.Single(voice => voice.isPlaying);
                Assert.That(played.clip.name, Is.EqualTo(name));
                Assert.That(played.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
            }

            Invoke(audio, "SetPaused", true);
            Assert.That(voices.Any(voice => voice.isPlaying), Is.False);
            Invoke(audio, "PlayHit", position);
            Assert.That(voices.Any(voice => voice.isPlaying), Is.False);
            var ui = GameObject.Find("Interface").GetComponent<AudioSource>();
            AudioListener.pause = true;
            try
            {
                Invoke(audio, "PlayUi");
                Assert.That(ui.isPlaying, Is.True);
                Assert.That(ui.outputAudioMixerGroup.name, Is.EqualTo("UI"));
            }
            finally
            {
                AudioListener.pause = false;
                Invoke(audio, "SetPaused", false);
            }
        }

        [UnityTest]
        public IEnumerator LiveRunUsesDifferentRewardsAndDoesNotStackDoorSlams()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitUntil(() => GameObject.Find("Gameplay SFX 1") != null, "gameplay audio");
            var audio = Find("FamilyPortrait.Audio.Stage02Audio");
            var voices = audio.GetComponentsInChildren<AudioSource>()
                .Where(source => source.name.StartsWith("Gameplay SFX ", StringComparison.Ordinal)).ToArray();
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            var addCoins = player.GetType().GetMethod("AddCoins", BindingFlags.Instance | BindingFlags.NonPublic);
            var health = (Component)player.GetType().GetProperty("Health").GetValue(player);
            bool Heard(string clip) => voices.Any(source => source.isPlaying && source.clip.name == clip);
            void Clear() { foreach(var source in voices) source.Stop(); }

            Clear();
            Assert.That(addCoins.Invoke(player, new object[] { 2 }), Is.EqualTo(2));
            Assert.That(Heard("Coin on wood"), Is.True);
            Assert.That(Heard("Pickup"), Is.False);
            Clear();
            Assert.That(addCoins.Invoke(player, new object[] { -1 }), Is.EqualTo(-1));
            Assert.That(Heard("Coin on wood"), Is.False);
            Invoke(health, "Heal", 1f);
            Assert.That(Heard("Bandage fabric"), Is.False, "A full health bar makes no recovery sound.");
            Invoke(health, "ApplyDamage", 1f, Vector3.zero, null);
            Clear();
            Invoke(health, "Heal", 1f);
            Assert.That(Heard("Bandage fabric"), Is.True);
            Assert.That(Heard("Coin on wood"), Is.False);

            var host = new GameObject("Test door");
            host.SetActive(false);
            host.transform.position = new Vector3(24f, 4f, 24f);
            var hinge = new GameObject("Test leaf");
            hinge.transform.SetParent(host.transform, false);
            var leaf = hinge.AddComponent<BoxCollider>();
            var indicator = new GameObject("Test lock");
            indicator.transform.SetParent(host.transform, false);
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var type = Type.GetType("FamilyPortrait.Environment.RoomDoor, Assembly-CSharp", true);
            var door = host.AddComponent(type);
            var state = type.GetField("state", instance);
            type.GetField("leaf", instance).SetValue(door, leaf);
            type.GetField("lockIndicator", instance).SetValue(door, indicator);
            state.SetValue(door, Enum.Parse(state.FieldType, "Open"));
            host.SetActive(true);
            try
            {
                Clear();
                type.GetMethod("SetStateWithRoomCue", instance).Invoke(door, new[] { Enum.Parse(state.FieldType, "Closed") });
                yield return new WaitForSecondsRealtime(.06f);
                Assert.That(Quaternion.Angle(hinge.transform.localRotation, Quaternion.identity), Is.GreaterThan(.1f));
                Assert.That(Heard("DoorClose"), Is.False, "Don't slam before the leaf touches its frame.");
                yield return WaitUntil(() => Heard("DoorClose"), "door closes");
                Assert.That(Quaternion.Angle(hinge.transform.localRotation, Quaternion.identity), Is.LessThan(.1f));
                Assert.That(Heard("DoorOpen"), Is.False, "A normally closed door is still a closing sound.");
                var play = audio.GetType().GetMethod("PlayRoomHinge", instance);
                Assert.That(play.Invoke(audio, new object[] { host.transform.position, true }), Is.EqualTo(false));
                Assert.That(play.Invoke(audio, new object[] { host.transform.position, false }), Is.EqualTo(true));
                Assert.That(play.Invoke(audio, new object[] { host.transform.position, false }), Is.EqualTo(false));
            }
            finally
            {
                UnityEngine.Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator BothPairsOfOppositeDoorsShareTheirHingesAtEveryAngle()
        {
            var full = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Environment/Modules/Door.prefab");
            var cut = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Environment/Modules/DoorCut.prefab");
            Assert.That(full && cut, Is.True);
            var host = new GameObject("Paired door QA");
            host.SetActive(false);
            host.transform.position = new Vector3(90f, 4f, 90f);
            const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            try
            {
                foreach (float yaw in new[] { 0f, 90f })
                {
                    var first = UnityEngine.Object.Instantiate(full, host.transform, false);
                    var other = UnityEngine.Object.Instantiate(yaw == 0f ? cut : full, host.transform, false);
                    first.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    other.transform.localRotation = Quaternion.Euler(0f, yaw + 180f, 0f);
                    var a = first.GetComponents<Component>().Single(c => c.GetType().Name == "RoomDoor");
                    var b = other.GetComponents<Component>().Single(c => c.GetType().Name == "RoomDoor");
                    var type = a.GetType();
                    var leafA = (BoxCollider)type.GetProperty("Leaf", members).GetValue(a);
                    var leafB = (BoxCollider)type.GetProperty("Leaf", members).GetValue(b);
                    Vector3 sizeA = leafA.size, sizeB = leafB.size;
                    type.GetMethod("ConfigurePairedSide", members).Invoke(a, new object[] { false });
                    type.GetMethod("ConfigurePairedSide", members).Invoke(b, new object[] { true });
                    foreach (float angle in new[] { 0f, 26f, 82f, 102f })
                    {
                        type.GetMethod("SetPose", members).Invoke(a, new object[] { angle });
                        type.GetMethod("SetPose", members).Invoke(b, new object[] { angle });
                        Assert.That(Vector3.Distance(leafA.transform.position, leafB.transform.position),
                            Is.LessThan(.001f));
                        Assert.That(Quaternion.Angle(leafA.transform.rotation, leafB.transform.rotation),
                            Is.LessThan(.1f));
                        Vector3 FlatCenter(BoxCollider leaf) => Vector3.ProjectOnPlane(
                            leaf.transform.TransformPoint(leaf.center), Vector3.up);
                        Assert.That(Vector3.Distance(FlatCenter(leafA), FlatCenter(leafB)), Is.LessThan(.001f));
                        Assert.That(leafA.size, Is.EqualTo(sizeA));
                        Assert.That(leafB.size, Is.EqualTo(sizeB));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(host);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovingDoorYieldsToAStopAndAReversalWithoutUnlockingCombat() =>
            CheckDoorSafety(false);

        [UnityTest]
        public IEnumerator OppositeDoorYieldsToAStopAndAReversalWithoutUnlockingCombat() =>
            CheckDoorSafety(true);

        private IEnumerator CheckDoorSafety(bool reverse)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Environment/Modules/Door.prefab");
            Assert.That(prefab, Is.Not.Null);
            var host = new GameObject("Door safety QA");
            host.SetActive(false);
            host.transform.position = new Vector3(90f, 4f, 90f);
            host.transform.rotation = Quaternion.Euler(0, 90f, 0);
            host.transform.localScale = new Vector3(1.13f, 1f, 1.22f);
            var instance = UnityEngine.Object.Instantiate(prefab, host.transform, false);
            var door = instance.GetComponents<Component>().Single(component => component.GetType().Name == "RoomDoor");
            const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var type = door.GetType();
            var state = type.GetProperty("State").PropertyType;
            var leaf = (BoxCollider)type.GetField("leaf", members).GetValue(door);
            var actor = new GameObject("Door safety capsule");
            var controller = actor.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, .9f, 0f);
            controller.height = 1.8f;
            controller.radius = .32f;
            var set = type.GetMethod("SetState", new[] { state, typeof(bool) });
            var angle = type.GetField("angle", members);
            var passable = type.GetProperty("Passable", members);
            void PlaceActor(float z)
            {
                controller.enabled = false;
                actor.transform.position = instance.transform.TransformPoint(new Vector3(reverse ? -.04f : .04f, .02f, reverse ? -z : z));
                controller.enabled = true;
            }

            try
            {
                type.GetMethod("ConfigurePairedSide", members).Invoke(door, new object[] { reverse });
                set.Invoke(door, new object[] { Enum.Parse(state, "Open"), false });
                type.GetMethod("ProtectActor", members).Invoke(door, new object[] { controller });
                PlaceActor(-.64f);
                host.SetActive(true);
                float open = (float)angle.GetValue(door);
                Assert.That(open, Is.GreaterThan(90f));
                set.Invoke(door, new object[] { Enum.Parse(state, "Blocked"), false });
                yield return new WaitForSecondsRealtime(.18f);
                Assert.That((float)angle.GetValue(door), Is.EqualTo(open).Within(.01f), "wait for the entire capsule");
                Assert.That(passable.GetValue(door), Is.EqualTo(false), "physical clearance doesn't reopen the combat route");
                Assert.That(leaf.enabled, Is.True);

                PlaceActor(-2.8f);
                yield return WaitUntil(() => (float)angle.GetValue(door) < open - 9f, "door starts closing");
                PlaceActor(-.64f);
                yield return WaitUntil(() => !leaf.enabled, "door yields to the returning actor");
                yield return WaitUntil(() => (float)angle.GetValue(door) > open - .05f, "safety reopening");
                Assert.That(passable.GetValue(door), Is.EqualTo(false));
                Vector3 before = actor.transform.position;
                controller.Move(instance.transform.TransformVector(new Vector3(0f, 0f, reverse ? 2.2f : -2.2f)));
                Assert.That(Vector3.Distance(before, actor.transform.position), Is.GreaterThan(1.5f),
                    "The capsule can actually move away without an invisible door collision.");
                yield return WaitUntil(() => leaf.enabled && (float)angle.GetValue(door) < .05f, "clean closure after Adam clears the sweep");
            }
            finally
            {
                UnityEngine.Object.Destroy(host);
                UnityEngine.Object.Destroy(actor);
            }
        }

        [UnityTest]
        public IEnumerator RestartResetsMicrophoneAndPlayerHealth()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            Assert.That(Invoke(player, "EquipBrokenMicrophone"), Is.EqualTo(true));
            Assert.That(Invoke(player, "EquipBrokenMicrophone"), Is.EqualTo(false));
            var health = (Component)player.GetType().GetProperty("Health").GetValue(player);
            Invoke(health, "ApplyDamage", 1f, Vector3.zero, null);
            Assert.That(health.GetType().GetProperty("Current").GetValue(health), Is.EqualTo(5f));

            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            var floor = run.GetType().GetProperty("Floor").GetValue(run);
            Assert.That(floor, Is.Not.Null);
            Invoke(run, "Restart");
            yield return WaitUntil(() => run == null);
            player = Find("FamilyPortrait.Combat.PlayerCombat");
            Assert.That(player, Is.Not.Null);
            Assert.That(player.GetType().GetProperty("Overloaded").GetValue(player), Is.EqualTo(false));
            health = (Component)player.GetType().GetProperty("Health").GetValue(player);
            Assert.That(health.GetType().GetProperty("Current").GetValue(health), Is.EqualTo(6f));
            var newRun = Find("FamilyPortrait.Childhood.Stage02Run");
            Assert.That(newRun.GetType().GetProperty("Floor").GetValue(newRun), Is.Not.SameAs(floor));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        private void Queue(params GamepadButton[] buttons) =>
            InputSystem.QueueStateEvent(pad, new GamepadState(buttons));

        private static object Invoke(Component component, string method, params object[] arguments) =>
            component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public).Invoke(component, arguments);

        private static IEnumerator WaitUntil(Func<bool> condition, string stage = "game state")
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, $"Timed out: {stage}.");
        }
    }
}
