using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // Keep Unity's pointer, scrolling, directional repeat and Slider navigation. Route only
    // submit/back through the shared bindings so the serialized UI action cannot submit twice.
    internal static class UiNavigation
    {
        internal static void Prepare()
        {
            EventSystem events = EventSystem.current;
            if (events == null || !events.TryGetComponent(out InputSystemUIInputModule module))
                return;
            if (module.submit != null)
                module.submit = null;
            if (module.cancel != null)
                module.cancel = null;
            module.deselectOnBackgroundClick = false;
        }

        internal static void Tick(Transform scope, Selectable fallback = null)
        {
            Prepare();
            EventSystem events = EventSystem.current;
            if (events == null || !events.sendNavigationEvents || ControlSettingsPanel.IsCapturing)
                return;
            bool confirm = GameControls.Pressed(ControlAction.Confirm);
            if (Mouse.current?.leftButton.wasPressedThisFrame == true &&
                GameControls.BindingPath(ControlAction.Confirm, ControlSlot.Desktop) == "<Mouse>/leftButton")
                confirm = false; // Native pointer click is already responsible for left click.
            var active = events.currentSelectedGameObject;
            if (scope != null && !BelongsTo(active, scope))
            {
                if (fallback == null || !fallback.IsActive() || !fallback.IsInteractable())
                    foreach (var option in scope.GetComponentsInChildren<Selectable>())
                        if (option.IsActive() && option.IsInteractable())
                        {
                            fallback = option;
                            break;
                        }
                if (fallback != null && fallback.IsActive() && fallback.IsInteractable())
                    events.SetSelectedGameObject(fallback.gameObject);
                active = events.currentSelectedGameObject;
            }
            if (confirm && (scope == null || BelongsTo(active, scope)) &&
                active != null && active.TryGetComponent(out Selectable target) &&
                target.IsActive() && target.IsInteractable())
                ExecuteEvents.Execute(active, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        private static bool BelongsTo(GameObject active, Transform scope)
        {
            if (active == null || !active.activeInHierarchy ||
                !active.TryGetComponent(out Selectable selected) || !selected.IsInteractable())
                return false;
            return active.transform == scope || active.transform.IsChildOf(scope);
        }

        internal static Button CloneSettingsButton(Button back, params Selectable[] settings)
        {
            if (back == null)
                return null;
            Button opener = Object.Instantiate(back, back.transform.parent, false);
            opener.name = "Управление";
            opener.transform.SetSiblingIndex(back.transform.GetSiblingIndex());
            opener.onClick = new Button.ButtonClickedEvent();
            if (opener.GetComponentInChildren<Text>(true) is Text text)
                text.text = "Управление";

            var parent = back.transform.parent;
            bool sharedRow = !parent.TryGetComponent(out LayoutGroup _);
            if (sharedRow)
            {
                var old = (RectTransform)back.transform;
                var added = (RectTransform)opener.transform;
                MenuPanel panel = back.GetComponentInParent<MenuPanel>(true);
                Vector2 rest = panel != null ? panel.RestPosition(old) : old.anchoredPosition;
                Vector2 displaced = rest + 168f * Vector2.right;
                old.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 134f);
                added.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 152f);
                FitCaption(back);
                FitCaption(opener);
                if (panel != null)
                {
                    panel.PlaceRow(old, displaced);
                    panel.PlaceRow(added, rest, old);
                }
                else
                {
                    added.anchoredPosition = rest;
                    old.anchoredPosition = displaced;
                }
            }

            Selectable previous = null;
            foreach (Selectable setting in settings)
            {
                if (setting == null)
                    continue;
                setting.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous };
                if (previous != null)
                {
                    var path = previous.navigation;
                    path.selectOnDown = setting;
                    previous.navigation = path;
                }
                previous = setting;
            }
            if (previous != null)
            {
                var path = previous.navigation;
                path.selectOnDown = opener;
                previous.navigation = path;
            }
            opener.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous,
                selectOnDown = back, selectOnRight = sharedRow ? back : null };
            back.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = sharedRow ? previous : opener, selectOnLeft = sharedRow ? opener : null };
            return opener;
        }

        private static void FitCaption(Button button)
        {
            if (!(button.GetComponentInChildren<Text>(true) is Text text))
                return;
            RectTransform rect = text.rectTransform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ((RectTransform)button.transform).rect.width - 22f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = text.fontSize;
        }

        private static int hintRevision = -1;
        private static InputDevice hintDevice;
        private static string confirmHint, backHint;

        internal static string Hint(bool showBack)
        {
            InputDevice device = GameControls.UsingGamepad ? GameControls.Pad : Keyboard.current;
            if (hintRevision != GameControls.BindingRevision || hintDevice != device)
            {
                hintRevision = GameControls.BindingRevision;
                hintDevice = device;
                confirmHint = $"[{GameControls.Prompt(ControlAction.Confirm)}] выбрать";
                backHint = $"{confirmHint}   [{GameControls.Prompt(ControlAction.Back)}] назад";
            }
            return showBack ? backHint : confirmHint;
        }
    }
}
