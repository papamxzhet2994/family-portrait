using FamilyPortrait.Controls;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Childhood
{
    internal static class BedroomChalkBindings
    {
        internal readonly struct Labels
        {
            internal readonly string Move, Attack, Active, Spend, Interact;

            internal Labels(string move, string attack, string active, string spend, string interact)
            {
                Move = move;
                Attack = attack;
                Active = active;
                Spend = spend;
                Interact = interact;
            }
        }

        internal static Labels Read(Gamepad pad, bool silent, bool noCoins)
        {
            bool gamepad = pad != null;
            string Key(ControlAction action) => gamepad ? GameControls.FloorPadBindingLabel(action, pad) :
                GameControls.BindingLabel(action, ControlSlot.Desktop);

            string move = gamepad ? Key(ControlAction.MoveStick) : DesktopMovement();
            string fire = Key(ControlAction.Attack);
            string attack = !gamepad ? $"Мышь + {fire}" : GameControls.AimMode switch
            {
                PadAimMode.FaceButtons => $"{GameControls.FaceAimBindingLabel(pad)}\nили {fire}",
                PadAimMode.FourDirections => $"{Key(ControlAction.AimStick)} · 4 напр.\nили {fire}",
                _ => $"{Key(ControlAction.AimStick)}\nили {fire}"
            };
            if (AccessibilitySettings.ToggleAttack)
            {
                string aim = !gamepad ? "Мышь" : GameControls.AimMode == PadAimMode.FaceButtons
                    ? GameControls.FaceAimBindingLabel(pad) : Key(ControlAction.AimStick);
                attack = $"{aim}\n{fire} · вкл/выкл";
            }
            string interact = Key(ControlAction.Interact);
            return new Labels(move, silent ? "Здесь недоступно" : attack,
                Key(ControlAction.ActiveItem), noCoins ? "Здесь недоступно" : interact, interact);
        }

        private static string DesktopMovement()
        {
            string Label(ControlAction action) => GameControls.BindingLabel(action, ControlSlot.Desktop);
            // Do not assume a QWERTY layout or a WASD-shaped custom assignment.
            return $"↑ {Label(ControlAction.MoveUp)}   ← {Label(ControlAction.MoveLeft)}\n" +
                   $"↓ {Label(ControlAction.MoveDown)}   → {Label(ControlAction.MoveRight)}";
        }
    }
}
