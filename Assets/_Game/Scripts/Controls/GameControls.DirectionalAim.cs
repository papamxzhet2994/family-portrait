using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FamilyPortrait.Controls
{
    public enum PadAimMode { Analog, FourDirections, FaceButtons }

    public static partial class GameControls
    {
        private static Vector2 previousCardinal;
        private static int faceIndex = -1;

        private static void ResetDirectionalAim()
        {
            aimEngaged = false;
            previousCardinal = Vector2.zero;
            faceIndex = -1;
        }

        private static Vector2 Cardinal(int index) => index switch
        {
            0 => new Vector2(0f, -1f),
            1 => new Vector2(1f, 0f),
            2 => new Vector2(-1f, 0f),
            3 => new Vector2(0f, 1f),
            _ => Vector2.zero
        };

        // Euclidean angles in camera space, with a small hysteresis near the 45 degree boundary.
        internal static Vector2 SnapCardinal(Vector2 input, Vector2 last)
        {
            if (input.sqrMagnitude < .000001f)
                return Vector2.zero;
            Vector2 unit = input * (1f / input.magnitude);
            Vector2 choice = Mathf.Abs(unit.x) >= Mathf.Abs(unit.y)
                ? new Vector2(unit.x >= 0f ? 1f : -1f, 0f)
                : new Vector2(0f, unit.y >= 0f ? 1f : -1f);
            return last.sqrMagnitude > .5f && Vector2.Dot(unit, choice) - Vector2.Dot(unit, last) < .13f
                ? last : choice;
        }

        private static ButtonControl FaceButton(Gamepad pad, int index) => index switch
        {
            0 => pad.buttonSouth,
            1 => pad.buttonEast,
            2 => pad.buttonWest,
            3 => pad.buttonNorth,
            _ => null
        };

        private static Vector2 FaceAim(Gamepad pad, out bool held)
        {
            int newPress = -1;
            for (int i = 0; i < 4; i++)
                if (FaceButton(pad, i).wasPressedThisFrame)
                    newPress = i;
            if (newPress >= 0)
                faceIndex = newPress;
            if (FaceButton(pad, faceIndex)?.isPressed != true && newPress < 0)
            {
                faceIndex = -1;
                for (int i = 0; i < 4; i++)
                    if (FaceButton(pad, i).isPressed)
                        faceIndex = i;
            }
            held = FaceButton(pad, faceIndex)?.isPressed == true;
            return Cardinal(faceIndex);
        }
    }
}
