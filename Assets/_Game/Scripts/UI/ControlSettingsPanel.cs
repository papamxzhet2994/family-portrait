using System;
using System.Collections.Generic;
using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // One instance per settings page. The modal is a canvas sibling so a dimmer
    // always covers the page, including its animated, independently masked rows.
    [DisallowMultipleComponent]
    internal sealed class ControlSettingsPanel : MonoBehaviour
    {
        private const int Rows = 6;
        private const float CaptureSeconds = 12f;
        private static readonly Color Ink = new Color32(62, 33, 25, 255);
        private static readonly Color Faded = new Color32(96, 68, 51, 255);
        private static readonly Color Paper = new Color32(222, 201, 168, 255);
        private static readonly Color Surface = new Color32(187, 153, 114, 255);
        private static readonly Color Accent = new Color32(136, 55, 42, 255);
        private static readonly (ControlAction action, string label)[] Actions =
        {
            (ControlAction.MoveUp, "Движение вверх"), (ControlAction.MoveDown, "Движение вниз"),
            (ControlAction.MoveLeft, "Движение влево"), (ControlAction.MoveRight, "Движение вправо"),
            (ControlAction.MoveStick, "Стик движения"), (ControlAction.AimStick, "Стик прицела и атаки"),
            (ControlAction.Attack, "Атака"), (ControlAction.Interact, "Взаимодействие"),
            (ControlAction.ActiveItem, "Активный предмет"), (ControlAction.Pause, "Пауза"),
            (ControlAction.Map, "Карта этажа"), (ControlAction.Debug, "Отладочный HUD"),
            (ControlAction.Confirm, "Меню: подтвердить"), (ControlAction.Back, "Меню: назад")
        };

        private static ControlSettingsPanel active;
        private readonly Button[] tabs = new Button[3];
        private readonly Button[] rows = new Button[Rows];
        private readonly Text[] actionText = new Text[Rows];
        private readonly Text[] bindingText = new Text[Rows];
        private readonly List<(ControlAction action, string label)> available = new();
        private readonly Slider[] tuning = new Slider[4];
        private readonly Text[] values = new Text[4];
        private Button previous, next, reset, close, cancelCapture, aimModeButton;
        private RectTransform card;
        private Text status, pageLabel, resetCaption, captureTitle, captureMessage, aimModeCaption;
        private GameObject bindingsPage, tuningPage, captureCard;
        private CanvasGroup body;
        private Transform settingsPage;
        private Selectable opener, returnToBinding;
        private EventSystem suspendedEventSystem;
        private bool restoreNavigation, capturing, stickCentered, confirmReset;
        private int tab, page, lastRevision, lastPad = -1, suppressCaptureThroughFrame = -1;
        private ControlAction captureAction;
        private ControlSlot captureSlot;
        private float canCaptureAt, deadline, backHeldAt;
        private ButtonControl pendingBackButton;
        private Font font;

        internal static bool IsOpen => active != null && active.gameObject.activeInHierarchy;
        internal static bool IsCapturing => IsOpen && (active.capturing || Time.frameCount <= active.suppressCaptureThroughFrame);
        internal static bool TryClose()
        {
            if (!IsOpen)
                return false;
            if (!IsCapturing)
            {
                if (active.confirmReset)
                {
                    active.ClearReset();
                    active.Render();
                }
                else
                    active.Close();
            }
            return true;
        }

        internal static ControlSettingsPanel Install(Transform settingsPage, Selectable opener)
        {
            if (settingsPage == null || opener == null || settingsPage.GetComponentInParent<Canvas>(true) is not Canvas canvas)
                return null;
            var root = Rect("Control settings modal", canvas.rootCanvas.transform);
            root.gameObject.SetActive(false);
            Fill(root);
            var view = root.gameObject.AddComponent<ControlSettingsPanel>();
            view.settingsPage = settingsPage;
            view.opener = opener;
            view.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            view.Build(root);
            return view;
        }

        internal void Open()
        {
            if (IsOpen || settingsPage == null || !settingsPage.gameObject.activeInHierarchy)
                return;
            active = this;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            FitCard();
            OpenTab(0);
            Select(tabs[0]);
        }

        private void Close()
        {
            gameObject.SetActive(false);
            Select(opener);
        }

        private void OnDisable()
        {
            RestoreNavigation();
            capturing = false;
            suppressCaptureThroughFrame = -1;
            confirmReset = false;
            if (captureCard != null)
                captureCard.SetActive(false);
            if (body != null)
                body.interactable = body.blocksRaycasts = true;
            if (active == this)
                active = null;
        }

        private void OnRectTransformDimensionsChange() => FitCard();

        private void FitCard()
        {
            if (card == null)
                return;
            Rect area = ((RectTransform)transform).rect;
            float scale = Mathf.Min(1f, Mathf.Min((area.width - 26f) / 820f, (area.height - 26f) / 550f));
            card.localScale = Vector3.one * Mathf.Max(.12f, scale);
        }

        private void Update()
        {
            if (settingsPage == null || !settingsPage.gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }
            if (!capturing)
            {
                if (lastRevision != GameControls.BindingRevision ||
                    tab == 1 && lastPad != ((GameControls.Pad ?? Gamepad.current)?.deviceId ?? -1))
                    Render();
                return;
            }

            // Do not let the submit used to open capture bind itself, or let a
            // newly captured face button also submit the selected menu row.
            if (Time.unscaledTime < canCaptureAt)
                return;
            if (Keyboard.current?.escapeKey is KeyControl escape && escape.wasPressedThisFrame)
            {
                if (captureSlot == ControlSlot.Gamepad)
                    EndCapture("Назначение отменено");
                else
                {
                    pendingBackButton = escape;
                    backHeldAt = Time.unscaledTime;
                }
                return;
            }
            if (pendingBackButton != null)
            {
                if (!pendingBackButton.device.added)
                    pendingBackButton = null;
                else if (pendingBackButton.isPressed)
                {
                    if (Time.unscaledTime - backHeldAt >= .65f)
                        EndCapture("Назначение отменено");
                    return;
                }
                else
                {
                    var tapped = pendingBackButton;
                    pendingBackButton = null;
                    if ((captureSlot == ControlSlot.Desktop && tapped.device is Keyboard) ||
                        (captureSlot == ControlSlot.Gamepad && tapped.device is Gamepad &&
                         captureAction is not (ControlAction.MoveStick or ControlAction.AimStick)))
                    {
                        AcceptCandidate(tapped);
                        return;
                    }
                }
            }
            foreach (var pad in Gamepad.all)
                if (pad.buttonEast.wasPressedThisFrame)
                {
                    // A tap is still available as a binding; holding it gives pad-only cancel.
                    pendingBackButton = pad.buttonEast;
                    backHeldAt = Time.unscaledTime;
                    return;
                }
            int seconds = Mathf.CeilToInt(deadline - Time.unscaledTime);
            if (seconds <= 0)
            {
                EndCapture("Время для назначения вышло");
                return;
            }
            bool stick = captureAction is ControlAction.MoveStick or ControlAction.AimStick;
            captureMessage.text = (stick ? "Наклони нужный стик" :
                captureSlot == ControlSlot.Gamepad ? "Нажми кнопку геймпада" : "Нажми клавишу или кнопку мыши") +
                $"  ·  {seconds} с";
            var candidate = FindCandidate(stick);
            if (candidate != null)
                AcceptCandidate(candidate);
        }

        private void AcceptCandidate(InputControl candidate)
        {
            if (GameControls.TryRebind(captureAction, captureSlot, candidate, out string error))
                EndCapture("Назначение сохранено");
            else
                EndCapture(string.IsNullOrWhiteSpace(error) ? "Это назначение недоступно" : error);
        }

        private InputControl FindCandidate(bool stick)
        {
            if (captureSlot == ControlSlot.Desktop)
            {
                if (Keyboard.current is Keyboard keyboard)
                    foreach (var key in keyboard.allKeys)
                        if (key.wasPressedThisFrame)
                            return key;
                if (Mouse.current is Mouse mouse)
                {
                    if (mouse.leftButton.wasPressedThisFrame &&
                        !RectTransformUtility.RectangleContainsScreenPoint(
                            (RectTransform)cancelCapture.transform, mouse.position.ReadValue(),
                            captureCard.GetComponentInParent<Canvas>().worldCamera))
                        return mouse.leftButton;
                    if (mouse.rightButton.wasPressedThisFrame) return mouse.rightButton;
                    if (mouse.middleButton.wasPressedThisFrame) return mouse.middleButton;
                    if (mouse.forwardButton.wasPressedThisFrame) return mouse.forwardButton;
                    if (mouse.backButton.wasPressedThisFrame) return mouse.backButton;
                }
                return null;
            }

            if (stick)
            {
                bool centered = true;
                foreach (var pad in Gamepad.all)
                {
                    var left = pad.leftStick.ReadValue();
                    var right = pad.rightStick.ReadValue();
                    centered &= Mathf.Max(left.sqrMagnitude, right.sqrMagnitude) < .12f;
                    if (!stickCentered || Mathf.Max(left.sqrMagnitude, right.sqrMagnitude) < .49f)
                        continue;
                    return left.sqrMagnitude >= right.sqrMagnitude ? pad.leftStick : pad.rightStick;
                }
                stickCentered |= centered;
                return null;
            }

            foreach (var pad in Gamepad.all)
            {
                foreach (var button in new ButtonControl[]
                {
                    pad.buttonSouth, pad.buttonWest, pad.buttonNorth,
                    pad.leftTrigger, pad.rightTrigger, pad.leftShoulder, pad.rightShoulder,
                    pad.leftStickButton, pad.rightStickButton, pad.startButton, pad.selectButton,
                    pad.dpad.up, pad.dpad.down, pad.dpad.left, pad.dpad.right
                })
                    if (button.wasPressedThisFrame)
                        return button;
            }
            return null;
        }

        private void BeginCapture(int index)
        {
            ClearReset();
            int offset = page * Rows + index;
            if (tab > 1 || offset >= available.Count)
                return;
            captureAction = available[offset].action;
            captureSlot = (ControlSlot)tab;
            captureTitle.text = available[offset].label;
            captureMessage.text = "Отпусти кнопку";
            returnToBinding = rows[index];
            stickCentered = false;
            pendingBackButton = null;
            capturing = true;
            canCaptureAt = Time.unscaledTime + .22f;
            deadline = canCaptureAt + CaptureSeconds;
            body.interactable = body.blocksRaycasts = false;
            captureCard.SetActive(true);
            suspendedEventSystem = EventSystem.current;
            if (suspendedEventSystem != null)
            {
                restoreNavigation = suspendedEventSystem.sendNavigationEvents;
                suspendedEventSystem.sendNavigationEvents = false;
                suspendedEventSystem.SetSelectedGameObject(null);
            }
        }

        private void EndCapture(string message)
        {
            if (!capturing)
                return;
            suppressCaptureThroughFrame = Time.frameCount;
            pendingBackButton = null;
            capturing = false;
            captureCard.SetActive(false);
            body.interactable = body.blocksRaycasts = true;
            Render();
            status.text = message;
            // Keep navigation off until this frame ends: the captured button/input
            // must not be forwarded to the InputSystemUIInputModule this frame.
            StartCoroutine(RestoreAfterCapture());
        }

        private System.Collections.IEnumerator RestoreAfterCapture()
        {
            yield return null;
            if (!capturing)
            {
                RestoreNavigation();
                Select(returnToBinding);
            }
        }

        private void RestoreNavigation()
        {
            if (suspendedEventSystem != null)
                suspendedEventSystem.sendNavigationEvents = restoreNavigation;
            suspendedEventSystem = null;
        }

        private void OpenTab(int index)
        {
            ClearReset();
            tab = index;
            page = 0;
            Render();
        }

        private void Page(int delta)
        {
            ClearReset();
            page = Mathf.Clamp(page + delta, 0, Mathf.Max(0, (available.Count - 1) / Rows));
            Render();
            // The pager button can become disabled; do not trap controller focus there.
            Select(delta < 0 && previous.interactable ? previous :
                delta > 0 && next.interactable ? next : rows[0]);
        }

        private void Reset()
        {
            if (!confirmReset)
            {
                confirmReset = true;
                resetCaption.text = "Подтвердить сброс";
                status.text = "Сбросит назначения, мёртвые зоны, отклик стика и вибрацию";
                return;
            }
            GameControls.ResetDefaults();
            ClearReset();
            Render();
            status.text = "Заводские назначения восстановлены";
        }

        private void ClearReset()
        {
            confirmReset = false;
            if (resetCaption != null)
                resetCaption.text = "Сбросить";
        }

        private void Render()
        {
            lastRevision = GameControls.BindingRevision;
            lastPad = (GameControls.Pad ?? Gamepad.current)?.deviceId ?? -1;
            available.Clear();
            if (tab < 2)
                foreach (var action in Actions)
                    if (GameControls.CanRebindInCurrentMode(action.action, (ControlSlot)tab))
                        available.Add(action);
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (available.Count - 1) / Rows));
            bool showBindings = tab < 2;
            bindingsPage.SetActive(showBindings);
            tuningPage.SetActive(!showBindings);
            previous.gameObject.SetActive(showBindings);
            next.gameObject.SetActive(showBindings);
            previous.interactable = showBindings && page > 0;
            next.interactable = showBindings && (page + 1) * Rows < available.Count;
            pageLabel.text = showBindings ? $"Страница {page + 1} / {Mathf.Max(1, (available.Count + Rows - 1) / Rows)}" : "";
            status.text = showBindings
                ? tab == 1 ? GameControls.AimMode == PadAimMode.FaceButtons
                    ? "Атака кнопками: назначения этого режима хранятся отдельно" :
                        "Нажми строку, чтобы назначить кнопку геймпада" :
                    "Выбери действие, чтобы сменить клавишу или кнопку мыши"
                : GameControls.AimMode switch
                {
                    PadAimMode.FourDirections => "Правый стик: ровно вверх, вниз, влево или вправо",
                    PadAimMode.FaceButtons => "Y/△ ↑   A/× ↓   X/□ ←   B/○ →   ·   взаимодействие: " +
                        GameControls.BindingLabel(ControlAction.Interact, ControlSlot.Gamepad),
                    _ => "Правый стик: свободное направление крика"
                };
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].GetComponentInChildren<Text>().color = i == tab ? Accent : Ink;

            var bodyNodes = new List<Selectable>();
            if (showBindings)
            {
                for (int i = 0; i < Rows; i++)
                {
                    int offset = i + page * Rows;
                    bool show = offset < available.Count;
                    rows[i].gameObject.SetActive(show);
                    if (!show)
                        continue;
                    actionText[i].text = available[offset].label;
                    bindingText[i].text = GameControls.BindingLabel(available[offset].action, (ControlSlot)tab);
                    bodyNodes.Add(rows[i]);
                }
            }
            else
            {
                SyncTuning();
                aimModeCaption.text = GameControls.AimMode switch
                {
                    PadAimMode.FourDirections => "Стик: 4 направления  ›",
                    PadAimMode.FaceButtons => "Кнопки: 4 направления  ›",
                    _ => "Свободный прицел  ›"
                };
                bodyNodes.Add(aimModeButton);
                tuning[1].interactable = GameControls.AimMode != PadAimMode.FaceButtons;
                tuning[2].interactable = GameControls.AimMode == PadAimMode.Analog;
                foreach (var slider in tuning)
                    if (slider.interactable)
                        bodyNodes.Add(slider);
            }

            var foot = new List<Selectable>();
            if (previous.interactable) foot.Add(previous);
            if (next.interactable) foot.Add(next);
            foot.Add(reset);
            foot.Add(close);

            for (int i = 0; i < tabs.Length; i++)
                Link(tabs[i], null, bodyNodes.Count > 0 ? bodyNodes[0] : foot[0],
                    tabs[(i + 2) % 3], tabs[(i + 1) % 3]);
            for (int i = 0; i < bodyNodes.Count; i++)
                Link(bodyNodes[i], i == 0 ? tabs[tab] : bodyNodes[i - 1],
                    i + 1 < bodyNodes.Count ? bodyNodes[i + 1] : foot[0], null, null);
            for (int i = 0; i < foot.Count; i++)
                Link(foot[i], bodyNodes.Count > 0 ? bodyNodes[bodyNodes.Count - 1] : tabs[tab], null,
                    foot[(i + foot.Count - 1) % foot.Count], foot[(i + 1) % foot.Count]);
        }

        private void CycleAimMode()
        {
            ClearReset();
            GameControls.SetPadAimMode((PadAimMode)(((int)GameControls.AimMode + 1) % 3));
            Render();
        }

        private void ReadTuning()
        {
            ClearReset();
            GameControls.SetTuning(tuning[0].value, tuning[1].value, tuning[2].value, tuning[3].value);
            SyncTuning();
        }

        private void SyncTuning()
        {
            float[] saved = { GameControls.MoveDeadzone, GameControls.AimDeadzone,
                GameControls.AimSensitivity, GameControls.Vibration };
            for (int i = 0; i < tuning.Length; i++)
                tuning[i].SetValueWithoutNotify(saved[i]);
            values[0].text = $"{saved[0]:P0}";
            values[1].text = $"{saved[1]:P0}";
            values[2].text = $"{saved[2]:0.00}×";
            values[3].text = saved[3] <= .001f ? "ВЫКЛ" : $"{saved[3]:P0}";
        }

        private void Build(RectTransform root)
        {
            var dim = Tint("Background dimmer", root, new Color32(13, 9, 8, 217), true);
            Fill(dim.rectTransform);

            card = Rect("Control settings paper", root);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            card.sizeDelta = new Vector2(820f, 550f);
            Fill(Tint("Paper", card, Paper, true).rectTransform);

            var screen = Rect("Control settings contents", card);
            Fill(screen);
            body = screen.gameObject.AddComponent<CanvasGroup>();
            Place(Label(screen, "Управление", 37, Ink, TextAnchor.MiddleLeft).rectTransform, 24, 10, 772, 50);
            var rules = Tint("Section rule", screen, Accent);
            Place(rules.rectTransform, 24, 67, 772, 2);
            string[] headings = { "Клавиатура и мышь", "Геймпад", "Прицел и вибрация" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = ButtonAt(screen, headings[i], 24 + i * 260, 82, 252, 39,
                    () => OpenTab(index));
            }

            RectTransform bindings = Rect("Action bindings", screen);
            Fill(bindings);
            bindingsPage = bindings.gameObject;
            for (int i = 0; i < Rows; i++)
            {
                int index = i;
                rows[i] = ButtonAt(bindings, "", 24, 142 + i * 47, 772, 41, () => BeginCapture(index));
                var handle = rows[i].transform;
                actionText[i] = Label(handle, "", 20, Ink, TextAnchor.MiddleLeft);
                Place(actionText[i].rectTransform, 13, 1, 485, 39);
                bindingText[i] = Label(handle, "", 19, Accent, TextAnchor.MiddleRight);
                Place(bindingText[i].rectTransform, 500, 1, 255, 39);
            }
            RectTransform adjustment = Rect("Stick and rumble settings", screen);
            Fill(adjustment);
            tuningPage = adjustment.gameObject;
            Place(Label(adjustment, "Режим атаки", 21, Ink, TextAnchor.MiddleLeft).rectTransform, 24, 145, 370, 38);
            aimModeButton = ButtonAt(adjustment, "", 399, 143, 397, 40, CycleAimMode);
            aimModeCaption = aimModeButton.GetComponentInChildren<Text>();
            string[] names = { "Мёртвая зона движения", "Мёртвая зона прицела", "Чувствительность прицела", "Сила вибрации" };
            string[] detail = { "Убирает дрейф левого стика", "Убирает дрейф и случайные выстрелы",
                "Скорость доводки направления на правом стике", "Урон, сильные атаки и события боя" };
            for (int i = 0; i < tuning.Length; i++)
            {
                float y = 194 + i * 54;
                Place(Label(adjustment, names[i], 20, Ink, TextAnchor.MiddleLeft).rectTransform, 24, y, 370, 26);
                Place(Label(adjustment, detail[i], 15, Faded, TextAnchor.MiddleLeft).rectTransform, 24, y + 26, 370, 23);
                tuning[i] = MakeSlider(adjustment, names[i], 400, y + 2, i < 2 ? .05f : i == 2 ? .35f : 0f,
                    i < 2 ? .55f : i == 2 ? 2.5f : 1f);
                values[i] = Label(adjustment, "", 20, Accent, TextAnchor.MiddleRight);
                Place(values[i].rectTransform, 702, y, 94, 32);
            }

            status = Label(screen, "", 17, Faded, TextAnchor.MiddleLeft);
            Place(status.rectTransform, 24, 432, 772, 41);
            previous = ButtonAt(screen, "‹", 24, 486, 50, 40, () => Page(-1));
            next = ButtonAt(screen, "›", 78, 486, 50, 40, () => Page(1));
            pageLabel = Label(screen, "", 16, Faded, TextAnchor.MiddleLeft);
            Place(pageLabel.rectTransform, 144, 486, 220, 40);
            reset = ButtonAt(screen, "Сбросить", 404, 486, 198, 40, Reset);
            resetCaption = reset.GetComponentInChildren<Text>();
            close = ButtonAt(screen, "Назад", 614, 486, 182, 40, Close);

            var capture = Rect("Input capture", card);
            capture.anchorMin = capture.anchorMax = new Vector2(.5f, .5f);
            capture.sizeDelta = new Vector2(470f, 210f);
            Fill(Tint("Binding capture paper", capture, new Color32(241, 220, 187, 255), true).rectTransform);
            captureTitle = Label(capture, "", 26, Ink, TextAnchor.MiddleCenter);
            Place(captureTitle.rectTransform, 24, 18, 422, 46);
            captureMessage = Label(capture, "", 19, Faded, TextAnchor.MiddleCenter);
            Place(captureMessage.rectTransform, 22, 75, 426, 40);
            cancelCapture = ButtonAt(capture, "Отмена · удерживай Esc / B / ○", 50, 145, 370, 42, () => EndCapture("Назначение отменено"));
            captureCard = capture.gameObject;
            captureCard.SetActive(false);
        }

        private Slider MakeSlider(RectTransform parent, string title, float x, float y, float minimum, float maximum)
        {
            var rect = Rect(title, parent);
            Place(rect, x, y, 278, 36);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = minimum;
            slider.maxValue = maximum;
            var track = Tint("Track", rect, Surface, true);
            track.rectTransform.anchorMin = new Vector2(0, .35f);
            track.rectTransform.anchorMax = new Vector2(1f, .65f);
            track.rectTransform.sizeDelta = Vector2.zero;
            var fill = Tint("Fill", track.rectTransform, Accent);
            Fill(fill.rectTransform);
            var area = Rect("Handle travel", rect);
            Fill(area);
            area.offsetMin = new Vector2(10f, 0f);
            area.offsetMax = new Vector2(-10f, 0f);
            var knob = Tint("Handle", area, Ink, true);
            knob.rectTransform.sizeDelta = new Vector2(18f, 26f);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            var colors = slider.colors;
            colors.highlightedColor = new Color32(207, 159, 116, 255);
            colors.selectedColor = colors.highlightedColor;
            slider.colors = colors;
            slider.onValueChanged.AddListener(_ => ReadTuning());
            return slider;
        }

        private Button ButtonAt(Transform parent, string title, float x, float y, float width, float height, Action click)
        {
            var rect = Rect(string.IsNullOrEmpty(title) ? "Binding row" : title, parent);
            Place(rect, x, y, width, height);
            Image image = Tint("Selectable paper", rect, Color.white, true);
            Fill(image.rectTransform);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color32(207, 180, 145, 255);
            colors.highlightedColor = new Color32(244, 224, 187, 255);
            colors.selectedColor = new Color32(246, 228, 195, 255);
            colors.pressedColor = new Color32(185, 140, 101, 255);
            colors.disabledColor = new Color32(198, 175, 144, 150);
            colors.fadeDuration = .07f;
            button.colors = colors;
            if (!string.IsNullOrEmpty(title))
                Fill(Label(rect, title, 19, Ink, TextAnchor.MiddleCenter).rectTransform);
            button.onClick.AddListener(() => click());
            return button;
        }

        private static void Link(Selectable item, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            var nav = item.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = up;
            nav.selectOnDown = down;
            nav.selectOnLeft = left;
            nav.selectOnRight = right;
            item.navigation = nav;
        }

        private static void Select(Selectable item)
        {
            if (item != null && item.gameObject.activeInHierarchy && item.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(item.gameObject);
        }

        private Text Label(Transform parent, string value, int size, Color color, TextAnchor align)
        {
            var text = Rect("Label", parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        private static Image Tint(string name, Transform parent, Color color, bool input = false)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = input;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
