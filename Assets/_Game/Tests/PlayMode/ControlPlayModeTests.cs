#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    /// <summary>Exercises the normal Childhood scene with synthetic devices, not physical hardware.</summary>
    public sealed class ControlPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private const string HasSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private const string SeedKey = "FamilyPortrait.FloorPreview.Seed";
        private const string OverrideRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string PrefsKey = "family-portrait.controls.v1";
        private Gamepad pad;
        private Keyboard keyboard;
        private Component run, floor, player;
        private string directory, previousRoot, previousSettings;
        private bool hadSettings, previousAttackMode;
        private static PropertyInfo ToggleAttack => TypeOf("AccessibilitySettings").GetProperty("ToggleAttack", Members);
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private int firedCount;
        private static Type Controls => TypeOf("Controls.GameControls");

        [SetUp]
        public void SetUp()
        {
            firedCount = 0;
            previousAttackMode = (bool)ToggleAttack.GetValue(null);
            ToggleAttack.SetValue(null, false);
            previousRoot = System.Environment.GetEnvironmentVariable(OverrideRoot);
            directory = Path.Combine(Path.GetTempPath(), "fp-input-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            System.Environment.SetEnvironmentVariable(OverrideRoot, directory);
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            SaveAndResetSettings();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null)
                player.GetType().GetEvent("Fired", Members).RemoveEventHandler(player, (Action<bool>)OnFired);
            if (pad?.added == true) InputSystem.RemoveDevice(pad);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            SessionState.EraseBool(HasSeed);
            SessionState.EraseInt(SeedKey);
            SessionState.EraseInt(FloorModifierRules.PreviewOverrideKey);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            System.Environment.SetEnvironmentVariable(OverrideRoot, previousRoot);
            RestoreSettings();
            ToggleAttack.SetValue(null, previousAttackMode);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Directory.Delete(directory, recursive: true);
        }

        [UnityTest]
        public IEnumerator FractionalHealthStaysVisibleInsideTheHeartOutline()
        {
            yield return OpenChildhood();
            var health = Prop<Component>(run, "Health");
            var view = (Component)UnityEngine.Object.FindFirstObjectByType(TypeOf("Childhood.Stage02HudView"));
            var fills = (RectTransform[])view.GetType().GetField("pulseFill", Members).GetValue(view);
            var first = fills[0].GetComponent<Image>();
            var second = fills[1].GetComponent<Image>();

            void SetHealth(float hp) => Call(health, "RestoreCheckpoint", 6f, 0f, hp);

            SetHealth(0f);
            Assert.That(first.fillAmount, Is.Zero);
            SetHealth(.01f);
            Assert.That(first.fillAmount, Is.GreaterThan(.2f), "Clear the paper edge and dark outline.");
            float trace = first.fillAmount;
            SetHealth(.1f);
            float tenth = first.fillAmount;
            Assert.That(tenth, Is.InRange(.25f, .35f));
            Assert.That(tenth, Is.GreaterThan(trace));
            Assert.That(second.fillAmount, Is.Zero);
            Call(health, "Heal", .4f);
            Assert.That(first.fillAmount, Is.EqualTo(.5f).Within(.001f));
            SetHealth(.9f);
            Assert.That(first.fillAmount, Is.InRange(.65f, .75f), "Leave a visible gap before full health.");
            SetHealth(1f);
            Assert.That(first.fillAmount, Is.EqualTo(1f));
            Assert.That(second.fillAmount, Is.Zero);
            SetHealth(1.0000001f);
            Assert.That(second.fillAmount, Is.Zero, "Rounding noise must not light another heart.");
            SetHealth(1.1f);
            Assert.That(first.fillAmount, Is.EqualTo(1f));
            Assert.That(second.fillAmount, Is.EqualTo(tenth).Within(.001f));
        }

        [UnityTest]
        public IEnumerator LiveChargeRingTracksAdamAndHeaderKeepsItsOwnResources()
        {
            yield return OpenChildhood();
            yield return Until(() => Prop<bool>(player, "CanControl"), "Adam must be playable.");
            EquipPhoto();
            Assert.That(Call(player, "EquipItem", "deep_breath"), Is.True);
            yield return null;
            var hud = (Component)UnityEngine.Object.FindFirstObjectByType(TypeOf("Childhood.Stage02Hud"));
            var view = (Component)UnityEngine.Object.FindFirstObjectByType(TypeOf("Childhood.Stage02HudView"));
            var area = ((GameObject)view.GetType().GetField("gameplay", Members).GetValue(view)).GetComponent<RectTransform>();
            var healthLabel = (Text)view.GetType().GetField("healthCount", Members).GetValue(view);
            var active = area.Find("\u0421\u043b\u043e\u0442 \u0430\u043a\u0442\u0438\u0432\u043d\u043e\u0433\u043e \u043f\u0440\u0435\u0434\u043c\u0435\u0442\u0430") as RectTransform;
            var hearts = healthLabel.transform.parent as RectTransform;
            var resources = area.Find("Collectibles") as RectTransform;
            Assert.That(active, Is.Not.Null);
            Assert.That(active.gameObject.activeSelf, Is.True);
            Assert.That(hearts.anchoredPosition.x, Is.GreaterThanOrEqualTo(active.anchoredPosition.x + active.rect.width));
            Assert.That(resources.anchoredPosition.y, Is.LessThan(active.anchoredPosition.y - active.rect.height + .01f));
            Assert.That(healthLabel.enabled, Is.False, "Visible health is represented only by the heart cells.");
            Assert.That(healthLabel.text, Does.Contain("/"), "The underlying exact health remains available.");
            var chargeCount = active.Find("Charge count").GetComponent<Text>();
            Assert.That(chargeCount.enabled, Is.True, "Active-item charge remains separate from health.");

            Pad(new GamepadState { rightTrigger = 1f, rightStick = Vector2.right });
            yield return Until(() => Prop<float>(player, "BreathCharge") > .30f, "Inhale");
            yield return null;
            var meter = (Graphic)hud.GetType().GetField("chargeRing", Members).GetValue(hud);
            Assert.That(meter, Is.Not.Null);
            Assert.That(meter.gameObject.activeInHierarchy, Is.True);
            Assert.That(meter.transform.parent, Is.SameAs(area));
            Assert.That(meter.raycastTarget, Is.False);
            Assert.That(Prop<float>(meter,"Fraction"), Is.EqualTo(Prop<float>(player,"BreathCharge")).Within(.035f));
            Assert.That(hearts.Find("Scream charge meter"), Is.Null, "No old health-row charge bar remains.");
            var camera = Camera.main;
            var parentCanvas = area.GetComponentInParent<Canvas>().rootCanvas;
            Camera uiCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
            Vector3 body = player.GetComponent<CharacterController>().bounds.center;
            var screen = camera.WorldToScreenPoint(body);
            Assert.That(RectTransformUtility.ScreenPointToLocalPointInRectangle(area,screen,uiCamera,out Vector2 anchor), Is.True);
            Vector2 meterPosition = meter.rectTransform.anchoredPosition + area.rect.center;
            Assert.That(Vector2.Distance(anchor,meterPosition), Is.InRange(20f,65f));
            Assert.That(area.rect.Contains(meterPosition), Is.True);
            yield return Until(() => Prop<float>(player, "BreathCharge") >= 1f, "Full inhale");
            yield return null;
            Assert.That(Prop<float>(meter, "Fraction"), Is.EqualTo(1f).Within(.001f));
            using (var mesh = new VertexHelper())
            {
                var populate = meter.GetType().GetMethod("OnPopulateMesh", Members, null, new[]{typeof(VertexHelper)}, null);
                populate.Invoke(meter, new object[]{mesh});
                Assert.That(mesh.currentVertCount, Is.GreaterThan(500), "The ring is actual arc geometry, not a rectangular bar.");
            }
            // Optional real game-camera screenshot for visual review. It does
            // not alter the player, camera or scene when not explicitly enabled.
            string capture = System.Environment.GetEnvironmentVariable("FP_HUD_CAPTURE_PNG");
            if (!string.IsNullOrEmpty(capture))
            {
                // The ordinary ScreenCapture API skips frames in batch mode.
                // For QA only, render the actual HUD canvas with the actual
                // gameplay camera into the same native render target.
                var oldMode = parentCanvas.renderMode;
                var oldCamera = parentCanvas.worldCamera;
                float oldDistance = parentCanvas.planeDistance;
                try
                {
                    parentCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    parentCanvas.worldCamera = camera;
                    parentCanvas.planeDistance = Mathf.Max(camera.nearClipPlane + .15f, .35f);
                    Canvas.ForceUpdateCanvases();
                    SchoolRoomPresentationPlayModeTests.Capture(camera,capture);
                }
                finally
                {
                    parentCanvas.renderMode = oldMode;
                    parentCanvas.worldCamera = oldCamera;
                    parentCanvas.planeDistance = oldDistance;
                    Canvas.ForceUpdateCanvases();
                }

                yield return null;
            }
            Pad(default);
            yield return Until(() => Prop<float>(player,"BreathCharge") == 0f, "Released inhale");
            yield return null;
            Assert.That(meter.gameObject.activeSelf, Is.False);
            Call(run, "SetPaused", true);
            yield return null;
            Assert.That(meter.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator DeepBreathChargesWithoutAutoFireReleasesOnceAndCancels()
        {
            yield return OpenChildhood();
            yield return Until(() => Prop<bool>(player, "CanControl"), "Adam must be playable.");
            Assert.That(Call(player, "EquipItem", "deep_breath"), Is.True);
            Assert.That(Call(player, "EquipItem", "overdrive"), Is.True);
            var held = new GamepadState { rightTrigger = 1f, rightStick = Vector2.right };
            Pad(held);
            yield return Until(() => Prop<float>(player, "BreathCharge") >= 1f, "No full inhale");
            yield return new WaitForSeconds(.2f);
            Assert.That(firedCount, Is.Zero);
            Assert.That(Prop<bool>(player, "BreathActive"), Is.False);
            Vector3 direction = Camera.main.transform.right;
            Pad(default);
            yield return Until(() => firedCount > 0, "Letting go must fire");
            Assert.That(Prop<bool>(player, "LastShotCharged"), Is.True);
            Assert.That(Vector3.Dot(Prop<Vector3>(player, "LastPrimaryHeading"), direction), Is.GreaterThan(.94f));
            Assert.That(Prop<bool>(player, "BreathActive"), Is.True);
            yield return new WaitForSeconds(.61f);
            Assert.That(Prop<bool>(player, "BreathActive"), Is.False);
            Assert.That(firedCount, Is.EqualTo(1));
            Pad(held);
            yield return Until(() => Prop<float>(player, "BreathCharge") > .12f, "Second inhale");
            Call(player, "SetControlEnabled", false);
            Pad(default);
            yield return null;
            Call(player, "SetControlEnabled", true);
            yield return null;
            Assert.That(Prop<float>(player, "BreathCharge"), Is.Zero);
            Assert.That(firedCount, Is.EqualTo(1));
            yield return TriggerTap(false);
            Assert.That(firedCount, Is.EqualTo(2));
            Assert.That(Prop<float>(player, "LastBreathCharge"), Is.LessThan(.5f));
            Assert.That(Prop<bool>(player, "LastShotCharged"), Is.False);
        }

        [UnityTest]
        public IEnumerator DeepBreathTriggerReleasesWhileAimingAndPauseDisarms()
        {
            yield return OpenChildhood();
            Assert.That(Call(player, "EquipItem", "deep_breath"), Is.True);
            Pad(new GamepadState { rightTrigger = 1f, rightStick = Vector2.left });
            yield return Until(() => Prop<float>(player, "BreathCharge") > .30f, "Inhale");
            Pad(new GamepadState { rightStick = Vector2.left });
            yield return Until(() => firedCount == 1, "Trigger release should not require recentering");
            yield return new WaitForSeconds(.65f);
            Assert.That(Prop<float>(player, "BreathCharge"), Is.Zero, "Aim alone cannot retrigger it");
            Pad(default);
            yield return null;
            Pad(new GamepadState { rightStick = Vector2.left });
            yield return Until(() => Prop<float>(player, "BreathCharge") > .1f, "Stick-only inhale");
            Call(run, "SetPaused", true);
            Assert.That(Prop<float>(player, "BreathCharge"), Is.Zero);
            Pad(default);
            yield return null;
            Call(run, "SetPaused", false);
            yield return null;
            yield return null;
            Assert.That(firedCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DeepBreathToggleReleasesOnSecondPress()
        {
            ToggleAttack.SetValue(null, true);
            yield return OpenChildhood();
            Assert.That(Call(player, "EquipItem", "deep_breath"), Is.True);
            yield return TriggerTap(false);
            yield return Until(() => Prop<float>(player, "BreathCharge") > .24f, "Toggle should hold the inhale");
            Assert.That(firedCount, Is.Zero);
            yield return TriggerTap(false);
            yield return null;
            Assert.That(firedCount, Is.EqualTo(1));
            Assert.That(Prop<float>(player, "BreathCharge"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator StockScreamStartsPromptlyAndCanBeHeldWhileMoving()
        {
            yield return OpenChildhood();
            yield return Until(() => Prop<bool>(player, "CanControl"), "Adam must be playable.");
            float previousStep = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                yield return null;
                Vector3 start = player.transform.position;
                float pressed = Time.time;
                float NextStat(string field)
                {
                    var stats = Prop<object>(player, "Stats");
                    return (float)stats.GetType().GetField(field).GetValue(stats);
                }
                Pad(new GamepadState { rightTrigger = 1f, leftStick = Vector2.left });
                while (firedCount == 0 && Time.time - pressed < .20f)
                    yield return null;
                Assert.That(firedCount, Is.EqualTo(1));
                Assert.That(Time.time - pressed, Is.LessThan(.20f), "First shot includes the turn and windup only.");
                Assert.That(Vector3.Distance(start, player.transform.position), Is.GreaterThan(.01f));
                Assert.That(NextStat("Damage"), Is.EqualTo(3.2f).Within(.001f));

                Pad(new GamepadState { rightTrigger = 1f });
                for (int shot = 2; shot <= 13; shot++)
                {
                    float last = Time.time;
                    while (firedCount < shot && Time.time - last < .60f)
                        yield return null;
                    Assert.That(firedCount, Is.EqualTo(shot));
                    Assert.That(Time.time - last, Is.InRange(.499f, .55f), $"Shot {shot}");
                    if (shot == 3)
                    {
                        Assert.That(NextStat("Damage"), Is.EqualTo(2.8f).Within(.001f));
                        Assert.That(NextStat("Range"), Is.EqualTo(7f).Within(.001f));
                    }
                    if (shot >= 6)
                    {
                        Assert.That(NextStat("Damage"), Is.EqualTo(1.6f).Within(.001f));
                        Assert.That(NextStat("Range"), Is.EqualTo(4f).Within(.001f));
                    }
                }
                Pad(default);
                yield return new WaitForSeconds(.65f);
                Assert.That(firedCount, Is.EqualTo(13));
                Assert.That(NextStat("Damage"), Is.EqualTo(1.6f).Within(.001f));
                yield return new WaitForSeconds(.30f);
                Assert.That(NextStat("Damage"), Is.EqualTo(3.2f).Within(.001f));

                Pad(new GamepadState { rightTrigger = 1f });
                yield return new WaitForSeconds(1.35f);
                Assert.That(NextStat("Damage"), Is.LessThan(3.2f));
                Pad(new GamepadState { rightTrigger = 1f, leftStick = Vector2.left });
                yield return new WaitForSeconds(.70f);
                Assert.That(NextStat("Damage"), Is.EqualTo(3.2f).Within(.001f));
                Assert.That(NextStat("Range"), Is.EqualTo(8f));
                Pad(default);
            }
            finally
            {
                Time.captureDeltaTime = previousStep;
            }
        }

        [UnityTest]
        public IEnumerator OpposingSticksKeepMovementIndependentAndOverlappingAttackSourcesDoNotDoubleFire()
        {
            yield return OpenChildhood();
            Vector3 start = player.transform.position;
            Pad(new GamepadState { rightStick = Vector2.right * .075f });
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(firedCount, Is.Zero, "Stick drift must not fire.");
            Pad(new GamepadState { leftStick = Vector2.left, rightStick = Vector2.right, rightTrigger = 1f });
            yield return new WaitForSecondsRealtime(.14f);

            var aimArgs = new object[] { Vector3.zero };
            Assert.That(Call(player, "TryGetAim", aimArgs), Is.True);
            Vector3 aim = (Vector3)aimArgs[0];
            var motor = player.GetComponent(TypeOf("Characters.GameplayHeroMotor"));
            Vector3 velocity = (Vector3)motor.GetType().GetField("velocity", Members).GetValue(motor);
            Assert.That(velocity.magnitude, Is.GreaterThan(.1f));
            Assert.That(Vector3.Dot(velocity.normalized, aim), Is.LessThan(-.65f),
                $"Left stick must move away from the simultaneous direction of fire (started at {start}).");
            Assert.That(Prop<bool>(run, "UsingGamepad"), Is.True);

            Pad(default);
            yield return new WaitForSecondsRealtime(.30f);
            Assert.That(firedCount, Is.EqualTo(1), "Stick and RT must feed one attack stream.");

            Pad(new GamepadState { rightStick = Vector2.right });
            yield return new WaitForSecondsRealtime(.11f);
            Pad(default);
            yield return Until(() => firedCount == 2, "Right stick alone must fire once.");
            yield return new WaitForSecondsRealtime(.40f);

            // RT fires even after the right stick goes back to neutral, using the last direction.
            Pad(new GamepadState { rightTrigger = 1f });
            yield return new WaitForSecondsRealtime(.11f);
            Assert.That(Call(player, "TryGetAim", aimArgs), Is.True);
            Assert.That(Vector3.Dot(aim, (Vector3)aimArgs[0]), Is.GreaterThan(.9f));
            Pad(default);
            yield return Until(() => firedCount == 3, "RT alone must fire once.");
        }

        [UnityTest]
        public IEnumerator DirectionalModesKeepTriggersAndPreventFaceButtonsFromAlsoInteracting()
        {
            yield return OpenChildhood();
            SetAimMode("FourDirections");
            Pad(new GamepadState { rightStick = new Vector2(.85f, .52f) });
            yield return null;
            Assert.That((Vector2)Controls.GetProperty("AimVector", Members).GetValue(null), Is.EqualTo(Vector2.right));
            Pad(new GamepadState { rightStick = new Vector2(.69f, .72f) });
            yield return null;
            Assert.That((Vector2)Controls.GetProperty("AimVector", Members).GetValue(null), Is.EqualTo(Vector2.right),
                "A tiny change at the diagonal must not flip the cardinal direction.");
            Pad(new GamepadState { rightStick = new Vector2(.40f, .88f) });
            yield return null;
            Assert.That((Vector2)Controls.GetProperty("AimVector", Members).GetValue(null), Is.EqualTo(Vector2.up));
            Pad(default);
            yield return new WaitForSecondsRealtime(.42f);

            SetAimMode("FaceButtons");
            Pad(new GamepadState { rightStick = Vector2.right });
            yield return null;
            Assert.That((bool)Controls.GetProperty("AttackHeld", Members).GetValue(null), Is.False);
            Pad(new GamepadState(GamepadButton.East));
            yield return null;
            Assert.That((Vector2)Controls.GetProperty("AimVector", Members).GetValue(null), Is.EqualTo(Vector2.right));
            Assert.That((bool)Controls.GetProperty("AttackHeld", Members).GetValue(null), Is.True);
            Assert.That(InputActionValue("Held", "Interact"), Is.False);
            Pad(new GamepadState(GamepadButton.West) { rightTrigger = 1f });
            yield return null;
            Assert.That((Vector2)Controls.GetProperty("AimVector", Members).GetValue(null), Is.EqualTo(Vector2.left));
            Assert.That(InputActionValue("Held", "ActiveItem"), Is.False);
            Assert.That(InputActionValue("Pressed", "Attack"), Is.False,
                "RT and direction buttons share the same held attack.");
            Pad(new GamepadState(GamepadButton.RightShoulder));
            yield return null;
            Assert.That(InputActionValue("Held", "Interact"), Is.True);
            Assert.That((bool)Controls.GetProperty("AttackHeld", Members).GetValue(null), Is.False);
        }

        [UnityTest]
        public IEnumerator FaceButtonModeKeepsASeparateSavedProfileAndDoesNotStealMenuControls()
        {
            Assert.That(Rebind("Interact", "Gamepad", pad.buttonNorth, out _), Is.True);
            SetAimMode("FaceButtons");
            Assert.That(BindingPath("Interact"), Does.EndWith("rightShoulder"));
            Assert.That(BindingPath("Back"), Does.EndWith("buttonEast"));
            Assert.That(Rebind("ActiveItem", "Gamepad", pad.buttonWest, out _), Is.False);
            Assert.That(Rebind("ActiveItem", "Gamepad", pad.rightShoulder, out _), Is.False);
            Assert.That(Rebind("Interact", "Gamepad", pad.leftShoulder, out _), Is.True);
            CallControls("ReloadPreferences");
            Assert.That(Controls.GetProperty("AimMode", Members).GetValue(null).ToString(), Is.EqualTo("FaceButtons"));
            Assert.That(BindingPath("Interact"), Does.EndWith("leftShoulder"));
            SetAimMode("Analog");
            Assert.That(BindingPath("Interact"), Does.EndWith("buttonNorth"));
            yield return null;
        }

        private static void SetAimMode(string mode) => Controls.GetMethod("SetPadAimMode", Members)
            .Invoke(null, new[] { Enum.Parse(TypeOf("Controls.PadAimMode"), mode) });

        private static bool InputActionValue(string method, string action) =>
            (bool)Controls.GetMethod(method, Members).Invoke(null, new[] { Enum.Parse(TypeOf("Controls.ControlAction"), action) });

        private static string BindingPath(string action) =>
            (string)Controls.GetMethod("BindingPath", Members).Invoke(null,
                new[] { Enum.Parse(TypeOf("Controls.ControlAction"), action), Enum.Parse(TypeOf("Controls.ControlSlot"), "Gamepad") });

        [UnityTest]
        public IEnumerator KeyboardTakesOverAndRemovingTheActivePadPausesWithoutStuckFire()
        {
            yield return OpenChildhood();
            Pad(new GamepadState { leftStick = Vector2.right });
            yield return Until(() => Prop<bool>(run, "UsingGamepad"), "Left stick should select the pad.");
            Pad(default);
            yield return null;
            yield return KeyTap(Key.W);
            Assert.That(Prop<bool>(run, "UsingGamepad"), Is.False, "WASD must take over without scene reload.");

            Pad(new GamepadState { rightTrigger = 1f });
            yield return Until(() => firedCount > 0 && Prop<bool>(run, "UsingGamepad"), "RT should take over again.");
            InputSystem.RemoveDevice(pad);
            yield return Until(() => Prop<bool>(run, "Paused"), "Unplugging the active pad should pause.");
            int prior = firedCount;
            yield return KeyTap(Key.Escape);
            Assert.That(Prop<bool>(run, "Paused"), Is.False, "Keyboard must recover from a disconnected controller.");
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(firedCount, Is.EqualTo(prior), "A removed trigger must not remain held.");
        }

        [UnityTest]
        public IEnumerator ToggleFireUsesTheRemappedButtonAndDisarmsOnPauseAndDisconnect()
        {
            ToggleAttack.SetValue(null, true);
            Assert.That(Rebind("Attack", "Gamepad", pad.rightShoulder, out string error), Is.True, error);
            yield return OpenChildhood();

            Pad(new GamepadState { rightStick = Vector2.left, rightTrigger = 1f });
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(firedCount, Is.Zero, "Aiming or using the old binding must not toggle fire.");
            Pad(default);
            yield return null;

            yield return PadTap(GamepadButton.RightShoulder);
            yield return Until(() => firedCount >= 2, "Shots must continue after releasing the toggle.");
            Pad(new GamepadState { rightStick = Vector2.right });
            int beforeAim = firedCount;
            yield return Until(() => firedCount > beforeAim, "Aiming must not interrupt toggled fire.");

            yield return PadTap(GamepadButton.RightShoulder);
            int afterToggleOff = firedCount;
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(firedCount, Is.EqualTo(afterToggleOff), "The next press must stop the attack.");

            yield return PadTap(GamepadButton.RightShoulder);
            yield return Until(() => firedCount > afterToggleOff, "The attack should start again.");
            yield return PadTap(GamepadButton.Start);
            Assert.That(Prop<bool>(run, "Paused"), Is.True);
            yield return PadTap(GamepadButton.Start);
            Assert.That(Prop<bool>(run, "Paused"), Is.False);
            int afterPause = firedCount;
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(firedCount, Is.EqualTo(afterPause), "Unpausing must not restart the attack.");

            yield return PadTap(GamepadButton.RightShoulder);
            yield return Until(() => firedCount > afterPause, "A fresh button press should arm fire again.");
            InputSystem.RemoveDevice(pad);
            yield return Until(() => Prop<bool>(run, "Paused"), "An active pad disconnect should pause.");
            yield return KeyTap(Key.Escape);
            int afterDisconnect = firedCount;
            yield return new WaitForSecondsRealtime(.42f);
            Assert.That(firedCount, Is.EqualTo(afterDisconnect), "The removed pad must not leave the attack armed.");
        }

        [UnityTest]
        public IEnumerator DefaultPadActionsReachGameplayAndRebindingDoesNotChangeOtherActions()
        {
            yield return OpenChildhood();
            EquipPhoto();
            Component health = Prop<Component>(run, "Health");
            Assert.That(Call(health, "ApplyDamage", 2f, Vector3.zero, null), Is.True);
            int charges = Prop<int>(player, "ActiveCharges");
            yield return TriggerTap(left: true);
            Assert.That(Prop<int>(player, "ActiveCharges"), Is.LessThan(charges), "LT uses the equipped active item.");

            var graph = Prop<FloorLayout>(floor, "Layout");
            FloorRoom treasure = graph.Rooms.First(r => r.Kind == RoomKind.Treasure);
            RoomExits entrance = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(s => graph.TryGetNeighbor(treasure, s, out FloorRoom neighbor) && neighbor.Kind != RoomKind.Secret);
            Call(floor, "Enter", treasure, FloorGrid.Opposite(entrance));
            yield return null;
            Component reward = Prop<Component>(floor, "CurrentReward");
            Assert.That(reward, Is.Not.Null);
            Place(reward.transform.position);
            yield return PadTap(GamepadButton.East);
            Assert.That(reward.gameObject.activeSelf, Is.False, "B interacts with a real floor reward.");

            Assert.That(Rebind("Pause", "Desktop", keyboard[Key.P], out string error), Is.True, error);
            CallControls("ReloadPreferences");
            yield return KeyTap(Key.P);
            Assert.That(Prop<bool>(run, "Paused"), Is.True);
            yield return KeyTap(Key.P);
            Assert.That(Prop<bool>(run, "Paused"), Is.False);

            Assert.That(Rebind("Interact", "Desktop", keyboard[Key.P], out _), Is.False,
                "Two gameplay actions must not share the same key.");
            Assert.That(Rebind("ActiveItem", "Gamepad", pad.rightShoulder, out error), Is.True, error);
            yield return new WaitForSecondsRealtime(1.1f); // Respect ordinary post-hit invulnerability.
            EquipPhoto();
            Assert.That(Call(health, "ApplyDamage", 2f, Vector3.zero, null), Is.True);
            charges = Prop<int>(player, "ActiveCharges");
            yield return TriggerTap(left: true);
            Assert.That(Prop<int>(player, "ActiveCharges"), Is.EqualTo(charges), "Old binding must stop triggering.");
            yield return PadTap(GamepadButton.RightShoulder);
            Assert.That(Prop<int>(player, "ActiveCharges"), Is.LessThan(charges), "Remapped input activates the same item.");
        }

        [UnityTest]
        public IEnumerator GamepadOpensArchiveNavigatesItsTabsAndReturnsToHomeFocus()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            GameObject archiveEntry = null;
            yield return Until(() => (archiveEntry = GameObject.Find("Profile archive button")) != null &&
                EventSystem.current?.currentSelectedGameObject != null, "Menu default selection and archive must initialize.");
            yield return SelectWithPad(GamepadButton.DpadDown, selected => selected == archiveEntry);
            yield return PadTap(GamepadButton.South);
            GameObject archive = GameObject.Find("Archive panel");
            Assert.That(archive, Is.Not.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Предметы"));

            // Album tabs are vertical. Right enters the current page or its paging controls.
            yield return PadTap(GamepadButton.DpadDown);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Бестиарий"));
            yield return PadTap(GamepadButton.South);
            var bossNext = archive.GetComponentsInChildren<Button>().Single(b => b.name == "Следующая");
            Assert.That(bossNext.interactable, Is.True, "Bestiary paging must remain available.");

            yield return PadTap(GamepadButton.East);
            Assert.That(archive.activeSelf, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(archiveEntry));
            yield return SelectWithPad(GamepadButton.DpadDown, selected =>
            {
                Button button = selected?.GetComponent<Button>();
                return button != null && Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                    .Any(i => button.onClick.GetPersistentMethodName(i) == "ShowSettings");
            });
            yield return PadTap(GamepadButton.South);
            yield return SelectWithPad(GamepadButton.DpadDown, selected => selected?.name == "Управление");
            yield return PadTap(GamepadButton.South);
            var panel = TypeOf("UI.ControlSettingsPanel");
            Assert.That(panel.GetProperty("IsOpen", Members).GetValue(null), Is.True);
            yield return PadTap(GamepadButton.East);
            Assert.That(panel.GetProperty("IsOpen", Members).GetValue(null), Is.False);
        }

        private IEnumerator SelectWithPad(GamepadButton direction, Func<GameObject, bool> desired)
        {
            for (int attempt = 0; attempt < 12 && !desired(EventSystem.current?.currentSelectedGameObject); attempt++)
                yield return PadTap(direction);
            Assert.That(desired(EventSystem.current?.currentSelectedGameObject), Is.True,
                $"D-pad {direction} could not reach the expected control.");
        }

        private IEnumerator OpenChildhood()
        {
            SessionState.SetInt(SeedKey, 41);
            SessionState.SetBool(HasSeed, true);
            SessionState.SetInt(FloorModifierRules.PreviewOverrideKey, 0);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return Until(() => (run = (Component)UnityEngine.Object.FindFirstObjectByType(
                TypeOf("Childhood.Stage02Run"))) != null && Prop<Component>(run, "Player") != null,
                "Childhood did not initialize.");
            floor = Prop<Component>(run, "Floor");
            player = Prop<Component>(run, "Player");
            Assert.That(floor, Is.Not.Null);
            player.GetType().GetEvent("Fired", Members).AddEventHandler(player, (Action<bool>)OnFired);
            yield return null;
        }

        private void OnFired(bool _) => firedCount++;

        private void EquipPhoto()
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", TypeOf("Childhood.ItemRewardCatalog"));
            object photo = Call(catalog, "FindActive", "old-photograph");
            Assert.That(photo, Is.Not.Null);
            Call(player, "EquipActiveItem", photo, Prop<int>(photo, "Capacity"));
        }

        private void Place(Vector3 position)
        {
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = new Vector3(position.x, player.transform.position.y, position.z);
            capsule.enabled = true;
            Physics.SyncTransforms();
        }

        private void Pad(GamepadState state)
        {
            pad.MakeCurrent();
            InputSystem.QueueStateEvent(pad, state);
        }

        private IEnumerator TriggerTap(bool left)
        {
            Pad(left ? new GamepadState { leftTrigger = 1f } : new GamepadState { rightTrigger = 1f });
            yield return new WaitForSecondsRealtime(.06f);
            Pad(default);
            yield return new WaitForSecondsRealtime(.08f);
        }

        private IEnumerator PadTap(GamepadButton button)
        {
            Pad(new GamepadState(button));
            yield return new WaitForSecondsRealtime(.06f);
            Pad(default);
            yield return new WaitForSecondsRealtime(.08f);
        }

        private IEnumerator KeyTap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return new WaitForSecondsRealtime(.06f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.08f);
        }

        private void SaveAndResetSettings()
        {
            hadSettings = PlayerPrefs.HasKey(PrefsKey);
            previousSettings = PlayerPrefs.GetString(PrefsKey);
            CallControls("ResetDefaults");
            SetAimMode("Analog"); // Existing analogue-specific tests choose the optional profile explicitly.
        }

        [Test]
        public void FreshDefaultsUseFourFaceButtonDirectionsWithAnOptionalAnalogProfile()
        {
            CallControls("ResetDefaults");
            Assert.That(Controls.GetProperty("AimMode").GetValue(null).ToString(),Is.EqualTo("FaceButtons"));
            SetAimMode("Analog");
            Assert.That(Controls.GetProperty("AimMode").GetValue(null).ToString(),Is.EqualTo("Analog"));
        }

        private void RestoreSettings()
        {
            if (hadSettings)
                PlayerPrefs.SetString(PrefsKey, previousSettings);
            else
                PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            CallControls("ReloadPreferences");
        }

        private static void CallControls(string method) => Controls.GetMethod(method, Members).Invoke(null, null);

        private static bool Rebind(string action, string slot, InputControl next, out string error)
        {
            var args = new object[] { Enum.Parse(TypeOf("Controls.ControlAction"), action),
                Enum.Parse(TypeOf("Controls.ControlSlot"), slot), next, null };
            bool applied = (bool)Controls.GetMethod("TryRebind", Members).Invoke(null, args);
            error = (string)args[3];
            return applied;
        }

        private static IEnumerator Until(Func<bool> done, string failure)
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(done(), Is.True, failure);
        }

        private static Type TypeOf(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static T Prop<T>(object target, string member) =>
            (T)target.GetType().GetProperty(member, Members).GetValue(target);
        private static object Call(object target, string member, params object[] args) =>
            target.GetType().GetMethod(member, Members).Invoke(target, args);
    }
}
#endif
