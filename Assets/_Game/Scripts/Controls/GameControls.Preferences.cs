using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FamilyPortrait.Controls
{
    public static partial class GameControls
    {
        public const string PreferencesKey = "family-portrait.controls.v1";
        private const int Slots = 2, Count = (int)ControlAction.AimStick + 1;
        private const float DefaultMoveDeadzone = .20f, DefaultAimDeadzone = .20f;
        private const float DefaultAimSensitivity = 1f;
        public const float DefaultVibration = .65f;

        [Serializable]
        private sealed class SavedControls
        {
            public string[] paths = new string[Count * Slots];
            public string[] facePaths = new string[Count];
            public int padAimMode = (int)PadAimMode.FaceButtons;
            public float moveDeadzone = DefaultMoveDeadzone;
            public float aimDeadzone = DefaultAimDeadzone;
            public float aimSensitivity = DefaultAimSensitivity;
            public float vibration = DefaultVibration;
        }

        private static SavedControls preferences;
        private static SavedControls Preferences => preferences ??= Load();
        public static int BindingRevision { get; private set; }
        public static float MoveDeadzone => Preferences.moveDeadzone;
        public static float AimDeadzone => Preferences.aimDeadzone;
        public static float AimSensitivity => Preferences.aimSensitivity;
        public static float Vibration => Preferences.vibration;
        public static PadAimMode AimMode => (PadAimMode)Preferences.padAimMode;

        public static void SetPadAimMode(PadAimMode mode)
        {
            if ((uint)mode > (uint)PadAimMode.FaceButtons || mode == AimMode)
                return;
            Preferences.padAimMode = (int)mode;
            ChangedBindings();
            Save();
        }

        public static bool CanRebindInCurrentMode(ControlAction action, ControlSlot slot) =>
            CanBind(action, slot) &&
            (slot != ControlSlot.Gamepad || AimMode != PadAimMode.FaceButtons || action != ControlAction.AimStick);

        private static bool UsesFaceProfile(ControlAction action, ControlSlot slot) =>
            slot == ControlSlot.Gamepad && AimMode == PadAimMode.FaceButtons && IsFaceProfileAction(action);

        private static bool IsFaceProfileAction(ControlAction action) =>
            action is ControlAction.Attack or ControlAction.Interact or ControlAction.ActiveItem or
                ControlAction.Pause or ControlAction.Map;

        private static string FaceDefault(ControlAction action) => action == ControlAction.Interact
            ? "<Gamepad>/rightShoulder" : DefaultPath(action, ControlSlot.Gamepad);

        private static bool IsFaceButton(string path) => path is "<Gamepad>/buttonSouth" or "<Gamepad>/buttonEast" or
            "<Gamepad>/buttonWest" or "<Gamepad>/buttonNorth";

        // Separate contexts allow Interact/B during a run and Back/B in a menu.
        internal static bool IsMenuAction(ControlAction action) => action is ControlAction.Confirm or ControlAction.Back;

        public static bool CanBind(ControlAction action, ControlSlot slot)
        {
            if ((int)action < 0 || (int)action >= Count || (uint)slot >= Slots)
                return false;
            if (action is ControlAction.MoveStick or ControlAction.AimStick)
                return slot == ControlSlot.Gamepad;
            if ((int)action <= (int)ControlAction.MoveRight || action == ControlAction.Debug)
                return slot == ControlSlot.Desktop;
            return true;
        }

        public static string BindingPath(ControlAction action, ControlSlot slot)
        {
            if (!CanBind(action, slot))
                return string.Empty;
            return UsesFaceProfile(action, slot)
                ? Preferences.facePaths[(int)action] ?? FaceDefault(action)
                : Preferences.paths[(int)action * Slots + (int)slot] ?? DefaultPath(action, slot);
        }

        private static string DefaultPath(ControlAction action, ControlSlot slot)
        {
            if (slot == ControlSlot.Desktop)
                return action switch
                {
                    ControlAction.MoveUp => "<Keyboard>/w",
                    ControlAction.MoveDown => "<Keyboard>/s",
                    ControlAction.MoveLeft => "<Keyboard>/a",
                    ControlAction.MoveRight => "<Keyboard>/d",
                    ControlAction.Attack => "<Mouse>/leftButton",
                    ControlAction.Interact => "<Keyboard>/e",
                    ControlAction.ActiveItem => "<Keyboard>/q",
                    ControlAction.Pause or ControlAction.Back => "<Keyboard>/escape",
                    ControlAction.Map => "<Keyboard>/tab",
                    ControlAction.Debug => "<Keyboard>/f3",
                    ControlAction.Confirm => "<Keyboard>/enter",
                    _ => string.Empty
                };
            return action switch
            {
                ControlAction.MoveStick => "<Gamepad>/leftStick",
                ControlAction.AimStick => "<Gamepad>/rightStick",
                ControlAction.Attack => "<Gamepad>/rightTrigger",
                ControlAction.Interact or ControlAction.Back => "<Gamepad>/buttonEast",
                ControlAction.ActiveItem => "<Gamepad>/leftTrigger",
                ControlAction.Pause => "<Gamepad>/start",
                ControlAction.Map => "<Gamepad>/select",
                ControlAction.Confirm => "<Gamepad>/buttonSouth",
                _ => string.Empty
            };
        }

        private static bool IsDefault(ControlAction action, ControlSlot slot) =>
            BindingPath(action, slot) == DefaultPath(action, slot);

        private static bool UsedByAnother(ControlAction action, ControlSlot slot, string path)
        {
            for (int i = 0; i < Count; i++)
            {
                var other = (ControlAction)i;
                if (other != action && IsMenuAction(other) == IsMenuAction(action) &&
                    string.Equals(BindingPath(other, slot), path, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static bool TryRebind(ControlAction action, ControlSlot slot, InputControl control, out string error)
        {
            error = "Эту кнопку нельзя назначить.";
            if (!CanRebindInCurrentMode(action, slot) || control == null || !TryPath(action, slot, control, out var path))
                return false;
            if (UsesFaceProfile(action, slot) && IsFaceButton(path))
            {
                error = "Эти четыре кнопки заняты направлениями атаки.";
                return false;
            }
            if (UsedByAnother(action, slot, path))
            {
                if (action is ControlAction.MoveStick or ControlAction.AimStick)
                {
                    var other = action == ControlAction.MoveStick ? ControlAction.AimStick : ControlAction.MoveStick;
                    StorePath(other, slot, BindingPath(action, slot));
                }
                else
                {
                    error = "Кнопка уже назначена другому действию.";
                    return false;
                }
            }
            StorePath(action, slot, path);
            ChangedBindings();
            Save();
            error = string.Empty;
            return true;
        }

        private static void StorePath(ControlAction action, ControlSlot slot, string path)
        {
            if (UsesFaceProfile(action, slot))
                Preferences.facePaths[(int)action] = path == FaceDefault(action) ? null : path;
            else
                Preferences.paths[(int)action * Slots + (int)slot] = path == DefaultPath(action, slot) ? null : path;
        }

        private static bool TryPath(ControlAction action, ControlSlot slot, InputControl control, out string path)
        {
            path = null;
            if (slot == ControlSlot.Gamepad && control.device is Gamepad pad)
            {
                if (action is ControlAction.MoveStick or ControlAction.AimStick)
                {
                    if (control == pad.leftStick) path = "<Gamepad>/leftStick";
                    if (control == pad.rightStick) path = "<Gamepad>/rightStick";
                    return path != null;
                }
                if (control is not ButtonControl)
                    return false;
                string name = control == pad.startButton ? "start" : control == pad.selectButton ? "select" :
                    control == pad.buttonSouth ? "buttonSouth" : control == pad.buttonEast ? "buttonEast" :
                    control == pad.buttonWest ? "buttonWest" : control == pad.buttonNorth ? "buttonNorth" :
                    control == pad.leftStickButton ? "leftStickPress" : control == pad.rightStickButton ? "rightStickPress" :
                    control == pad.leftTrigger ? "leftTrigger" : control == pad.rightTrigger ? "rightTrigger" :
                    control == pad.leftShoulder ? "leftShoulder" : control == pad.rightShoulder ? "rightShoulder" :
                    !IsMenuAction(action) && control.parent == pad.dpad ? "dpad/" + control.name : null;
                if (name != null) path = "<Gamepad>/" + name;
                return path != null;
            }
            if (slot != ControlSlot.Desktop)
                return false;
            if (control is KeyControl key && key.keyCode != Key.None && key.device is Keyboard)
            {
                if (IsMenuAction(action) && IsNavigationKey(key.name))
                    return false;
                path = "<Keyboard>/" + key.name;
            }
            else if (!IsMenuAction(action) && control is ButtonControl && control.device is Mouse pointer &&
                (control == pointer.leftButton || control == pointer.rightButton || control == pointer.middleButton ||
                 control == pointer.forwardButton || control == pointer.backButton))
                path = "<Mouse>/" + control.name;
            return path != null;
        }

        private static bool IsNavigationKey(string name) =>
            name is "w" or "a" or "s" or "d" or "upArrow" or "leftArrow" or "downArrow" or "rightArrow";

        public static string Prompt(ControlAction action) =>
            BindingLabel(action, UsingGamepad && CanBind(action, ControlSlot.Gamepad) ? ControlSlot.Gamepad : ControlSlot.Desktop);

        public static string BindingLabel(ControlAction action, ControlSlot slot)
        {
            string path = BindingPath(action, slot);
            if (path.Length == 0)
                return "−";
            int slash = path.IndexOf('/');
            string name = path.Substring(slash + 1);
            if (slot == ControlSlot.Gamepad)
                return PadBindingLabel(name);
            return name switch
            {
                "leftButton" => "ЛКМ",
                "rightButton" => "ПКМ",
                "middleButton" => "СКМ",
                "forwardButton" => "Мышь 5",
                "backButton" => "Мышь 4",
                "escape" => "Esc",
                "tab" => "Tab",
                "space" => "Пробел",
                "enter" => "Enter",
                _ => Find(Keyboard.current, path)?.shortDisplayName ??
                    Find(Keyboard.current, path)?.displayName ?? name.ToUpperInvariant()
            };
        }

        internal static string FloorPadBindingLabel(ControlAction action, Gamepad pad)
        {
            string path = BindingPath(action, ControlSlot.Gamepad);
            return path.Length == 0 ? "−" : PadBindingLabel(path.Substring(path.IndexOf('/') + 1), pad);
        }

        internal static string FaceAimBindingLabel(Gamepad pad) =>
            $"↑ {PadBindingLabel("buttonNorth", pad)}   ← {PadBindingLabel("buttonWest", pad)}   " +
            $"↓ {PadBindingLabel("buttonSouth", pad)}   → {PadBindingLabel("buttonEast", pad)}";

        private static string PadBindingLabel(string name, Gamepad pad = null)
        {
            pad ??= Pad ?? Gamepad.current;
            string label = pad == null ? "" : pad.layout + " " + pad.description.product + " " + pad.description.manufacturer;
            bool dualSense = label.IndexOf("dualsense", StringComparison.OrdinalIgnoreCase) >= 0;
            bool ps = dualSense || label.IndexOf("dualshock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                label.IndexOf("playstation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                label.IndexOf("sony", StringComparison.OrdinalIgnoreCase) >= 0;
            return name switch
            {
                "buttonSouth" => ps ? "×" : "A",
                "buttonEast" => ps ? "○" : "B",
                "buttonWest" => ps ? "□" : "X",
                "buttonNorth" => ps ? "△" : "Y",
                "leftTrigger" => ps ? "L2" : "LT",
                "rightTrigger" => ps ? "R2" : "RT",
                "leftShoulder" => ps ? "L1" : "LB",
                "rightShoulder" => ps ? "R1" : "RB",
                "leftStickPress" => ps ? "L3" : "LS",
                "rightStickPress" => ps ? "R3" : "RS",
                "leftStick" => "Левый стик",
                "rightStick" => "Правый стик",
                "start" => ps ? "Options" : "Menu",
                "select" => dualSense ? "Create" : ps ? "Share" : "View",
                "dpad/up" => "D-pad ↑",
                "dpad/down" => "D-pad ↓",
                "dpad/left" => "D-pad ←",
                "dpad/right" => "D-pad →",
                _ => name.ToUpperInvariant()
            };
        }

        public static void SetTuning(float moveDeadzone, float aimDeadzone, float aimSensitivity, float vibration)
        {
            var p = Preferences;
            p.moveDeadzone = ClampValue(moveDeadzone, .05f, .55f, DefaultMoveDeadzone);
            p.aimDeadzone = ClampValue(aimDeadzone, .05f, .55f, DefaultAimDeadzone);
            p.aimSensitivity = ClampValue(aimSensitivity, .35f, 2.5f, DefaultAimSensitivity);
            SetVibration(vibration);
        }

        public static void SetVibration(float value)
        {
            Preferences.vibration = ClampValue(value, 0f, 1f, DefaultVibration);
            RefreshRumbleIntensity();
            Save();
        }

        public static void ResetDefaults() => ResetControls(DefaultVibration);
        public static void ResetBindingsDefaults() => ResetControls(Vibration);

        private static void ResetControls(float vibration)
        {
            preferences = new SavedControls { vibration = vibration };
            ChangedBindings();
            StopRumble();
            Save();
        }

        public static void ReloadPreferences()
        {
            preferences = Load();
            ChangedBindings();
            RefreshRumbleIntensity();
        }

        private static void ChangedBindings()
        {
            BindingRevision++;
            inputContextRevision++;
            resolved.Clear();
            samples.Clear();
            ResetDirectionalAim();
        }

        private static SavedControls Load()
        {
            var d = new SavedControls();
            var json = PlayerPrefs.GetString(PreferencesKey, "");
            if (string.IsNullOrEmpty(json))
                return d;
            SavedControls old;
            try { old = JsonUtility.FromJson<SavedControls>(json); }
            catch (ArgumentException) { return d; }
            if (old == null)
                return d;
            d.moveDeadzone = ClampValue(old.moveDeadzone, .05f, .55f, DefaultMoveDeadzone);
            d.aimDeadzone = ClampValue(old.aimDeadzone, .05f, .55f, DefaultAimDeadzone);
            d.aimSensitivity = ClampValue(old.aimSensitivity, .35f, 2.5f, DefaultAimSensitivity);
            d.vibration = ClampValue(old.vibration, 0f, 1f, DefaultVibration);
            if ((uint)old.padAimMode <= (uint)PadAimMode.FaceButtons)
                d.padAimMode = old.padAimMode;
            RestoreFaceProfile(old, d);
            if (old.paths == null || old.paths.Length != Count * Slots)
                return d;
            for (int slot = 0; slot < Slots; slot++)
                for (int i = 0; i < Count; i++)
                {
                    string path = old.paths[i * Slots + slot];
                    var action = (ControlAction)i;
                    if (!CanBind(action, (ControlSlot)slot) || !ValidPath(action, (ControlSlot)slot, path))
                        continue;
                    bool duplicate = false;
                    for (int j = 0; j < Count; j++)
                        if (j != i && CanBind((ControlAction)j, (ControlSlot)slot) &&
                            IsMenuAction(action) == IsMenuAction((ControlAction)j) &&
                            string.Equals(path, old.paths[j * Slots + slot] ?? DefaultPath((ControlAction)j, (ControlSlot)slot),
                                StringComparison.OrdinalIgnoreCase))
                            duplicate = true;
                    if (!duplicate)
                        d.paths[i * Slots + slot] = path;
                }
            return d;
        }

        private static void RestoreFaceProfile(SavedControls old, SavedControls target)
        {
            if (old.facePaths == null || old.facePaths.Length != Count)
                return;
            var valid = new string[Count];
            for (int i = 0; i < Count; i++)
            {
                var action = (ControlAction)i;
                string path = old.facePaths[i];
                if (IsFaceProfileAction(action) && ValidPath(action, ControlSlot.Gamepad, path) && !IsFaceButton(path))
                    valid[i] = path;
            }
            // Validate as a complete profile so a legitimate exchange of assignments survives reload.
            for (int i = 0; i < Count; i++)
            {
                if (valid[i] == null)
                    continue;
                for (int j = 0; j < Count; j++)
                    if (j != i && IsFaceProfileAction((ControlAction)j) &&
                        valid[i] == (valid[j] ?? FaceDefault((ControlAction)j)))
                        return;
            }
            target.facePaths = valid;
        }

        private static bool ValidPath(ControlAction action, ControlSlot slot, string path)
        {
            if (path == null || path.Length < 11 || path.Length > 48 || path.IndexOf('/') < 0)
                return false;
            if (slot == ControlSlot.Gamepad)
            {
                if (!path.StartsWith("<Gamepad>/", StringComparison.Ordinal))
                    return false;
                string button = path.Substring(10);
                if (IsMenuAction(action) && button.StartsWith("dpad/", StringComparison.Ordinal))
                    return false;
                return action is ControlAction.MoveStick or ControlAction.AimStick
                    ? button is "leftStick" or "rightStick"
                    : button is "start" or "select" or "buttonSouth" or "buttonEast" or "buttonWest" or "buttonNorth" or
                        "leftStickPress" or "rightStickPress" or "leftShoulder" or "rightShoulder" or "leftTrigger" or
                        "rightTrigger" or "dpad/up" or "dpad/down" or "dpad/left" or "dpad/right";
            }
            if (path.StartsWith("<Mouse>/", StringComparison.Ordinal))
                return !IsMenuAction(action) &&
                    path.Substring(8) is "leftButton" or "rightButton" or "middleButton" or "forwardButton" or "backButton";
            if (!path.StartsWith("<Keyboard>/", StringComparison.Ordinal))
                return false;
            string key = path.Substring(11);
            if (IsMenuAction(action) && IsNavigationKey(key))
                return false;
            foreach (char ch in key)
                if (!(ch is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9'))
                    return false;
            return key.Length > 0;
        }

        private static float ClampValue(float value, float min, float max, float fallback) =>
            float.IsInfinity(value) || float.IsNaN(value) ? fallback : Mathf.Clamp(value, min, max);

        private static void Save()
        {
            PlayerPrefs.SetString(PreferencesKey, JsonUtility.ToJson(Preferences));
            PlayerPrefs.Save();
        }
    }
}
