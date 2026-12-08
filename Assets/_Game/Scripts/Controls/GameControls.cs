using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FamilyPortrait.Controls
{
    public enum ControlAction
    {
        MoveUp, MoveDown, MoveLeft, MoveRight, Attack, Interact, ActiveItem, Pause, Map, Debug,
        Confirm, Back, MoveStick, AimStick
    }

    public enum ControlSlot { Desktop, Gamepad }

    /// <summary>One input snapshot per frame; gameplay, prompts and menus share the same bindings.</summary>
    public static partial class GameControls
    {
        private struct PadSample
        {
            public Vector2 Move, Aim;
            public float LeftTrigger, RightTrigger;
        }

        private static readonly Dictionary<int, PadSample> samples = new();
        private static readonly Dictionary<(int device, string path), InputControl> resolved = new();
        private static readonly string[] arrowAliases = { "upArrow", "downArrow", "leftArrow", "rightArrow" };
        private static int sampledFrame = -1;
        private static Gamepad activePad, connectedHintPad;
        private static bool usingPad, disconnected, hasFired, attackPressed, attackHeld;
        private static bool aimEngaged, attackButtonHeld, attackButtonPressed;
        private static int inputContextRevision;
        private static Vector2 moveVector, aimVector;
        private static Gamepad shakingPad;
        private static float vibrationUntil, vibrationLow, vibrationHigh;

        public static bool UsingGamepad { get { Sample(); return usingPad; } }
        public static Gamepad Pad { get { Sample(); return activePad; } }
        // A newly connected pad can change a drawing before its first press.
        // This is presentation only: it never changes the active input scheme.
        internal static Gamepad FloorHintPad
        {
            get
            {
                Sample();
                return usingPad ? activePad : connectedHintPad?.added == true && connectedHintPad.enabled
                    ? connectedHintPad : null;
            }
        }
        public static Vector2 MoveVector { get { Sample(); return moveVector; } }
        public static Vector2 AimVector { get { Sample(); return aimVector; } }
        public static bool AttackHeld { get { Sample(); return attackHeld; } }
        public static bool AttackPressed { get { Sample(); return attackPressed; } }
        // In toggle mode the dedicated attack binding is a switch; aim inputs never toggle it.
        internal static bool AttackButtonHeld { get { Sample(); return attackButtonHeld; } }
        internal static bool AttackButtonPressed { get { Sample(); return attackButtonPressed; } }
        internal static int InputContextRevision { get { Sample(); return inputContextRevision; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            StopRumble();
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;
            Application.focusChanged -= OnFocusChanged;
            Application.focusChanged += OnFocusChanged;
            Application.quitting -= StopRumble;
            Application.quitting += StopRumble;
            samples.Clear();
            resolved.Clear();
            sampledFrame = -1;
            activePad = null;
            inputContextRevision++;
            attackButtonHeld = attackButtonPressed = false;
            connectedHintPad = Gamepad.current;
            ResetDirectionalAim();
            usingPad = disconnected = hasFired = attackPressed = attackHeld = aimEngaged = false;
            moveVector = aimVector = Vector2.zero;
            preferences = null;
        }

        public static bool Held(ControlAction action)
        {
            Sample();
            if (action == ControlAction.Attack)
                return attackHeld;
            return DesktopButton(action)?.isPressed == true ||
                PadButton(action)?.isPressed == true || LegacyPadButton(action)?.isPressed == true;
        }

        public static bool Pressed(ControlAction action)
        {
            Sample();
            if (action == ControlAction.Attack)
                return attackPressed;
            return DesktopButton(action)?.wasPressedThisFrame == true ||
                PadButton(action)?.wasPressedThisFrame == true || LegacyPadButton(action)?.wasPressedThisFrame == true;
        }

        public static bool ConsumeDisconnect()
        {
            Sample();
            bool wasDisconnected = disconnected;
            disconnected = false;
            return wasDisconnected;
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad hintPad)
            {
                if (change is InputDeviceChange.Added or InputDeviceChange.Reconnected or InputDeviceChange.Enabled)
                    connectedHintPad = hintPad;
                else if (connectedHintPad == hintPad &&
                    change is InputDeviceChange.Disabled or InputDeviceChange.Removed or InputDeviceChange.Disconnected)
                    connectedHintPad = null;
            }

            // Removed/disabled devices can re-use their ids on a later connection.
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected ||
                change == InputDeviceChange.Disabled || change == InputDeviceChange.Reconnected)
            {
                resolved.Clear();
                samples.Remove(device.deviceId);
                if (change != InputDeviceChange.Reconnected && device == activePad)
                    DropPad();
            }
        }

        private static void OnFocusChanged(bool focused)
        {
            if (!focused)
            {
                inputContextRevision++;
                StopRumble();
            }
        }

        private static void DropPad()
        {
            disconnected |= usingPad;
            inputContextRevision++;
            attackButtonHeld = attackButtonPressed = false;
            activePad = null;
            ResetDirectionalAim();
            usingPad = false;
            aimEngaged = false;
            moveVector = aimVector = Vector2.zero;
            hasFired = attackPressed = attackHeld = false;
            StopRumble();
        }

        private static void Sample()
        {
            if (sampledFrame == Time.frameCount)
                return;
            sampledFrame = Time.frameCount;
            _ = Preferences;
            if (activePad != null && (!activePad.added || !activePad.enabled))
                DropPad();
            if (shakingPad != null && Time.unscaledTime >= vibrationUntil)
                StopRumble();

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            bool keyboardPress = AnyKeyboardPress(keyboard);
            bool mousePress = mouse?.leftButton.wasPressedThisFrame == true || mouse?.rightButton.wasPressedThisFrame == true ||
                mouse?.middleButton.wasPressedThisFrame == true || mouse?.forwardButton.wasPressedThisFrame == true ||
                mouse?.backButton.wasPressedThisFrame == true;
            bool pointerMotion = mouse != null && (mouse.delta.ReadValue().sqrMagnitude >= 4f ||
                mouse.scroll.ReadValue().sqrMagnitude > .01f);

            bool faceMode = AimMode == PadAimMode.FaceButtons;
            Gamepad candidate = null;
            int candidateRank = 0;
            foreach (var pad in Gamepad.all)
            {
                if (!pad.enabled)
                    continue;
                samples.TryGetValue(pad.deviceId, out var previous);
                var value = new PadSample
                {
                    Move = ReadStick(pad, ControlAction.MoveStick),
                    Aim = faceMode ? Vector2.zero : ReadStick(pad, ControlAction.AimStick),
                    LeftTrigger = pad.leftTrigger.ReadValue(),
                    RightTrigger = pad.rightTrigger.ReadValue()
                };
                samples[pad.deviceId] = value;
                bool button = PadPressed(pad);
                bool axis = Intent(value.Move, previous.Move, MoveDeadzone) ||
                    Intent(value.Aim, previous.Aim, AimDeadzone) ||
                    value.LeftTrigger >= .56f && previous.LeftTrigger < .56f ||
                    value.RightTrigger >= .56f && previous.RightTrigger < .56f;
                int rank = button ? 2 : axis ? 1 : 0;
                if (rank > 0 && (rank > candidateRank || rank == candidateRank && pad == activePad))
                {
                    candidate = pad;
                    candidateRank = rank;
                }
            }

            if (keyboardPress || mousePress)
                SwitchToDesktop();
            else if (candidate != null && (candidateRank == 2 || !pointerMotion))
            {
                if (candidate != activePad || !usingPad)
                {
                    inputContextRevision++;
                    StopRumble();
                    aimEngaged = false;
                    ResetDirectionalAim();
                }
                activePad = candidate;
                usingPad = true;
            }
            else if (pointerMotion)
                SwitchToDesktop();

            bool faceTap = false;
            if (usingPad && activePad != null && samples.TryGetValue(activePad.deviceId, out var active))
            {
                moveVector = Radial(active.Move, MoveDeadzone);
                if (faceMode)
                {
                    aimVector = FaceAim(activePad, out aimEngaged);
                    faceTap = !aimEngaged && aimVector.sqrMagnitude > .5f;
                }
                else
                {
                    aimVector = Radial(active.Aim, AimDeadzone);
                    if (AimMode == PadAimMode.FourDirections)
                        aimVector = previousCardinal = SnapCardinal(aimVector, previousCardinal);
                    // Hysteresis prevents a controller hovering on the threshold issuing repeated taps.
                    float start = Mathf.Min(.66f, AimDeadzone + .075f);
                    float stop = Mathf.Min(start, AimDeadzone + .025f);
                    aimEngaged = active.Aim.sqrMagnitude >= (aimEngaged ? stop * stop : start * start);
                }
            }
            else
            {
                float x = (DesktopDirection(ControlAction.MoveRight) ? 1f : 0f) -
                    (DesktopDirection(ControlAction.MoveLeft) ? 1f : 0f);
                float y = (DesktopDirection(ControlAction.MoveUp) ? 1f : 0f) -
                    (DesktopDirection(ControlAction.MoveDown) ? 1f : 0f);
                moveVector = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
                aimVector = Vector2.zero;
                aimEngaged = false;
            }
            var fire = usingPad ? PadButton(ControlAction.Attack) : DesktopButton(ControlAction.Attack);
            attackButtonHeld = fire?.isPressed == true;
            attackButtonPressed = fire?.wasPressedThisFrame == true;
            attackHeld = aimEngaged || attackButtonHeld;
            attackPressed = !hasFired && (attackHeld || faceTap || attackButtonPressed);
            hasFired = attackHeld;
        }

        private static void SwitchToDesktop()
        {
            if (usingPad)
            {
                inputContextRevision++;
                StopRumble();
                ResetDirectionalAim();
            }
            usingPad = false;
            connectedHintPad = null;
        }

        private static bool Intent(Vector2 current, Vector2 previous, float deadzone)
        {
            float floor = Mathf.Min(.68f, deadzone + .07f);
            return current.sqrMagnitude >= floor * floor &&
                (previous.sqrMagnitude < floor * floor || (current - previous).sqrMagnitude >= .085f * .085f);
        }

        public static Vector2 Radial(Vector2 input, float deadzone)
        {
            deadzone = Mathf.Clamp(deadzone, 0f, .99f);
            float length = input.magnitude;
            return length <= deadzone ? Vector2.zero :
                input * (Mathf.Clamp01((length - deadzone) / (1f - deadzone)) / length);
        }

        private static bool AnyKeyboardPress(Keyboard keyboard)
        {
            if (keyboard == null)
                return false;
            if (keyboard.anyKey.wasPressedThisFrame)
                return true;
            // "Any key" stays held until the last key is released. Detect new chords too.
            if (keyboard.anyKey.isPressed)
                foreach (var key in keyboard.allKeys)
                    if (key.wasPressedThisFrame)
                        return true;
            return false;
        }

        private static bool PadPressed(Gamepad pad) =>
            pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame ||
            pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
            pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
            pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
            pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame ||
            pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
            pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
            pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame;

        private static bool DesktopDirection(ControlAction action)
        {
            if (DesktopButton(action)?.isPressed == true)
                return true;
            var key = "<Keyboard>/" + arrowAliases[(int)action];
            return IsDefault(action, ControlSlot.Desktop) && !UsedByAnother(action, ControlSlot.Desktop, key) &&
                Find(Keyboard.current, key) is ButtonControl alternate && alternate.isPressed;
        }

        private static StickControl Stick(Gamepad pad, ControlAction action) =>
            Find(pad, BindingPath(action, ControlSlot.Gamepad)) as StickControl;

        private static Vector2 ReadStick(Gamepad pad, ControlAction action) =>
            Stick(pad, action)?.ReadUnprocessedValue() ?? Vector2.zero;

        private static ButtonControl DesktopButton(ControlAction action)
        {
            string path = BindingPath(action, ControlSlot.Desktop);
            InputDevice device = path.StartsWith("<Mouse>", StringComparison.Ordinal) ? Mouse.current : Keyboard.current;
            return Find(device, path) as ButtonControl;
        }

        private static ButtonControl PadButton(ControlAction action) =>
            Find(activePad, BindingPath(action, ControlSlot.Gamepad)) as ButtonControl;

        private static ButtonControl LegacyPadButton(ControlAction action)
        {
            if (AimMode == PadAimMode.FaceButtons || !IsDefault(action, ControlSlot.Gamepad))
                return null;
            string path = action == ControlAction.Interact ? "<Gamepad>/buttonSouth" :
                action == ControlAction.ActiveItem ? "<Gamepad>/buttonWest" : null;
            return path != null && !UsedByAnother(action, ControlSlot.Gamepad, path) ?
                Find(activePad, path) as ButtonControl : null;
        }

        private static InputControl Find(InputDevice device, string path)
        {
            if (device == null || string.IsNullOrEmpty(path))
                return null;
            var key = (device.deviceId, path);
            if (resolved.TryGetValue(key, out var control))
                return control;
            int end = path.IndexOf('/');
            return resolved[key] = end >= 0 ? device.TryGetChildControl<InputControl>(path.Substring(end + 1)) : null;
        }

        public static void Rumble(float low, float high, float seconds)
        {
            Sample();
            if (!usingPad || activePad == null || Vibration <= 0f || seconds <= 0f)
                return;
            if (shakingPad != null && shakingPad != activePad)
                StopRumble();
            shakingPad = activePad;
            vibrationUntil = Mathf.Max(vibrationUntil, Time.unscaledTime + seconds);
            vibrationLow = Mathf.Max(vibrationLow, Mathf.Clamp01(low));
            vibrationHigh = Mathf.Max(vibrationHigh, Mathf.Clamp01(high));
            RefreshRumbleIntensity();
        }

        private static void RefreshRumbleIntensity()
        {
            if (shakingPad == null)
                return;
            if (Vibration <= 0f || Time.unscaledTime >= vibrationUntil)
                StopRumble();
            else
                SetMotors(shakingPad, vibrationLow * Vibration, vibrationHigh * Vibration);
        }

        public static void StopRumble()
        {
            if (shakingPad != null)
                SetMotors(shakingPad, 0f, 0f);
            shakingPad = null;
            vibrationUntil = vibrationLow = vibrationHigh = 0f;
        }

        private static void SetMotors(Gamepad pad, float low, float high)
        {
            if (!pad.added)
                return;
            try { pad.SetMotorSpeeds(low, high); }
            catch (NotSupportedException) { } // Generic controllers can lack a rumble backend.
            catch (InvalidOperationException) { } // Device removal can race a pulse.
        }
    }
}
