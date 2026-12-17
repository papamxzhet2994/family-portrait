using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // One sheet for the two settings entry points. Opening it does not change run state.
    [DisallowMultipleComponent]
    internal sealed class AccessibilitySettingsPanel : MonoBehaviour
    {
        private const float Width = 720f, Height = 656f;
        private static AccessibilitySettingsPanel active;
        private readonly List<Selectable> rows = new();
        private readonly List<Action> refresh = new();
        private Transform settingsPage;
        private RectTransform card;
        private Button opener, close, reset;
        private Font bodyFont;
        private Action playSound;

        internal static bool IsOpen => active != null && active.gameObject.activeInHierarchy;

        internal static void Tick()
        {
            if (IsOpen)
                UiNavigation.Tick(active.transform, active.rows[0]);
        }

        internal static bool TryClose()
        {
            if (!IsOpen)
                return false;
            active.Close();
            return true;
        }

        internal static Button Install(Transform settingsPage, Selectable previous, Selectable next,
            Toggle legacyFlashes, Button back, Action sound, Font title = null, Sprite paper = null)
        {
            if (settingsPage == null || back == null ||
                settingsPage.GetComponentInParent<Canvas>(true) is not Canvas canvas)
                return null;

            Font body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = MenuPaper.Box(canvas.rootCanvas.transform, "Accessibility settings modal", 0, 0, 0, 0);
            root.gameObject.SetActive(false);
            Stretch(root);
            var view = root.gameObject.AddComponent<AccessibilitySettingsPanel>();
            view.settingsPage = settingsPage;
            view.playSound = sound;
            view.bodyFont = body;
            view.Build(root, title, paper);
            view.opener = MenuPaper.Action(settingsPage, "Accessibility settings entry", "Доступность    ›",
                body, view.Open);

            // Reuse the authored reduced-flashes row rather than adding a second control
            // for the same preference or widening the settings page.
            var rect = (RectTransform)view.opener.transform;
            var slot = legacyFlashes != null ? (RectTransform)legacyFlashes.transform : null;
            var animation = settingsPage.GetComponent<MenuPanel>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, .5f);
            rect.sizeDelta = slot != null ? slot.sizeDelta : new Vector2(330f, 48f);
            Vector2 position = slot != null
                ? (animation != null ? animation.RestPosition(slot) : slot.anchoredPosition)
                : new Vector2(0f, -172f);
            if (animation == null)
                rect.anchoredPosition = position;
            else
                animation.PlaceRow(rect, position, slot);
            if (legacyFlashes != null)
                legacyFlashes.gameObject.SetActive(false);

            MenuPaper.Link(view.opener, previous, next ?? back);
            ReplaceDown(previous, view.opener);
            ReplaceUp(next, view.opener);
            ReplaceUp(back, view.opener);
            return view.opener;
        }

        private static void ReplaceUp(Selectable node, Selectable replacement)
        {
            if (node == null)
                return;
            var path = node.navigation;
            path.selectOnUp = replacement;
            node.navigation = path;
        }

        private static void ReplaceDown(Selectable node, Selectable replacement)
        {
            if (node == null)
                return;
            var path = node.navigation;
            path.selectOnDown = replacement;
            node.navigation = path;
        }

        private void Open()
        {
            if (IsOpen || ControlSettingsPanel.IsOpen || !settingsPage.gameObject.activeInHierarchy)
                return;
            playSound?.Invoke();
            active = this;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            FitCard();
            Refresh();
            EventSystem.current?.SetSelectedGameObject(rows[0].gameObject);
        }

        private void Close()
        {
            playSound?.Invoke();
            gameObject.SetActive(false);
            if (opener != null && opener.gameObject.activeInHierarchy)
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);
        }

        private void Update()
        {
            if (settingsPage == null || !settingsPage.gameObject.activeInHierarchy)
                gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (active == this)
                active = null;
        }

        private void OnRectTransformDimensionsChange() => FitCard();

        private void FitCard()
        {
            if (card == null)
                return;
            Rect area = ((RectTransform)transform).rect;
            float scale = Mathf.Min(1f, Mathf.Min((area.width - 26f) / Width, (area.height - 26f) / Height));
            card.localScale = Vector3.one * Mathf.Max(.12f, scale);
        }

        private void Build(RectTransform root, Font titleFont, Sprite paper)
        {
            var dim = MenuPaper.Box(root, "Dim", 0, 0, 0, 0).gameObject.AddComponent<Image>();
            Stretch(dim.rectTransform);
            dim.color = new Color32(13, 9, 8, 217);
            dim.raycastTarget = true;

            card = MenuPaper.Box(root, "Accessibility paper", 0, 0, Width, Height);
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.anchoredPosition = Vector2.zero;
            MenuPaper.Surface(card, paper);
            MenuPaper.Title(MenuPaper.Text(card, "Heading", "Доступность", bodyFont, 40,
                28, 12, 660, 54), titleFont);
            AlbumKit.Paste(card, "Pencil", AlbumKit.Mark(36), 275, 286, 80, 66, -13);
            MenuPaper.Line(card, 28, 70, 664);

            Heading("БОЙ", 77);
            Scale("Camera shake", "Тряска камеры", 101, 0, 100,
                () => AccessibilitySettings.CameraShake, v => AccessibilitySettings.CameraShake = v);
            Scale("Flashes", "Вспышки", 136, 0, 100,
                () => AccessibilitySettings.FlashIntensity, v => AccessibilitySettings.FlashIntensity = v);
            Scale("Effects", "Интенсивность эффектов", 171, 0, 100,
                () => AccessibilitySettings.EffectsIntensity, v => AccessibilitySettings.EffectsIntensity = v);
            Scale("Projectile contrast", "Контраст вражеских снарядов", 206, 0, 100,
                () => AccessibilitySettings.ProjectileContrast, v => AccessibilitySettings.ProjectileContrast = v);
            Choice("Color mode", "Цветовой режим", 241, ColorLabel, CycleColor);

            Heading("ЭКРАН", 280);
            Scale("HUD scale", "Масштаб интерфейса", 304, 80, 130,
                () => AccessibilitySettings.HudScale, v => AccessibilitySettings.HudScale = v);
            Choice("Subtitles", "Субтитры", 339, () => AccessibilitySettings.SubtitlesEnabled ? "Включены" : "Выключены",
                () => AccessibilitySettings.SubtitlesEnabled = !AccessibilitySettings.SubtitlesEnabled);
            Scale("Subtitle size", "Размер субтитров", 374, 80, 150,
                () => AccessibilitySettings.SubtitleScale, v => AccessibilitySettings.SubtitleScale = v);

            Choice("HUD stats", "Характеристики", 409,
                () => AccessibilitySettings.ShowStats ? "Показывать" : "Скрыть",
                () => AccessibilitySettings.ShowStats = !AccessibilitySettings.ShowStats);
            Choice("HUD items", "Пассивные предметы", 444,
                () => AccessibilitySettings.ShowItems ? "Показывать" : "Скрыть",
                () => AccessibilitySettings.ShowItems = !AccessibilitySettings.ShowItems);

            Heading("УПРАВЛЕНИЕ", 483);
            Scale("Gamepad vibration", "Вибрация геймпада", 507, 0, 100,
                () => AccessibilitySettings.VibrationIntensity, v => AccessibilitySettings.VibrationIntensity = v);
            Choice("Attack activation", "Способ атаки", 542, () => AccessibilitySettings.ToggleAttack ? "Переключение" : "Удержание",
                () => AccessibilitySettings.ToggleAttack = !AccessibilitySettings.ToggleAttack);

            MenuPaper.Line(card, 28, 592, 664);
            reset = MenuPaper.Action(card, "Reset accessibility", "По умолчанию", bodyFont, () =>
            {
                playSound?.Invoke();
                AccessibilitySettings.ResetDefaults();
                Refresh();
            });
            Position(reset, 28, 605, 216, 39);
            close = MenuPaper.Action(card, "Close accessibility", "Назад", bodyFont, Close, true);
            Position(close, 550, 605, 142, 39);
            for (int i = 0; i < rows.Count; i++)
                MenuPaper.Link(rows[i], i > 0 ? rows[i - 1] : null, i + 1 < rows.Count ? rows[i + 1] : close);
            MenuPaper.Link(reset, rows[rows.Count - 1], right: close);
            MenuPaper.Link(close, rows[rows.Count - 1], left: reset);
        }

        private void Heading(string label, float y)
        {
            var text = MenuPaper.Text(card, label, label, bodyFont, 13, 28, y, 640, 22);
            text.color = MenuPaper.Muted;
        }

        private void Scale(string name, string label, float y, int minimum, int maximum,
            Func<float> read, Action<float> write)
        {
            MenuPaper.Text(card, name + " label", label, bodyFont, 19, 28, y, 360, 32);
            var number = MenuPaper.Text(card, name + " value", "", bodyFont, 18, 601, y, 90, 32);
            number.alignment = TextAnchor.MiddleRight;

            var rect = MenuPaper.Box(card, name, 400, y, 191, 32);
            // The whole row slider track is a pointer target, not just its 8-pixel visible line.
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = minimum;
            slider.maxValue = maximum;
            slider.wholeNumbers = true;

            var track = MenuPaper.Box(rect, "Track", 0, 12, 191, 8).gameObject.AddComponent<Image>();
            track.color = new Color32(177, 152, 124, 255);
            track.raycastTarget = false;
            var fill = MenuPaper.Box(track.transform, "Fill", 0, 0, 0, 0).gameObject.AddComponent<Image>();
            Stretch(fill.rectTransform);
            fill.color = MenuPaper.Accent;
            fill.raycastTarget = false;
            var travel = MenuPaper.Box(rect, "Handle area", 0, 0, 0, 0);
            Stretch(travel);
            travel.offsetMin = new Vector2(9f, 0f);
            travel.offsetMax = new Vector2(-9f, 0f);
            var grip = MenuPaper.Box(travel, "Handle", 0, 0, 17, 24).gameObject.AddComponent<Image>();
            grip.rectTransform.anchorMin = grip.rectTransform.anchorMax = grip.rectTransform.pivot = Vector2.one * .5f;
            grip.rectTransform.anchoredPosition = Vector2.zero;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = grip.rectTransform;
            slider.targetGraphic = grip;
            var colors = slider.colors;
            colors.normalColor = MenuPaper.Ink;
            colors.highlightedColor = new Color32(143, 67, 55, 255);
            colors.selectedColor = new Color32(174, 76, 57, 255);
            colors.pressedColor = colors.selectedColor;
            colors.fadeDuration = .08f;
            slider.colors = colors;
            AlbumKit.StyleSlider(slider);

            void UpdateValue()
            {
                int value = Mathf.RoundToInt(read() * 100f);
                slider.SetValueWithoutNotify(value);
                number.text = value + "%";
            }
            slider.onValueChanged.AddListener(value =>
            {
                write(value / 100f);
                UpdateValue();
            });
            refresh.Add(UpdateValue);
            rows.Add(slider);
        }

        private void Choice(string name, string label, float y, Func<string> read, Action write)
        {
            MenuPaper.Text(card, name + " label", label, bodyFont, 19, 28, y, 360, 32);
            var button = MenuPaper.Action(card, name, "", bodyFont, () =>
            {
                write();
                playSound?.Invoke();
                Refresh();
            });
            Position(button, 400, y, 292, 32);
            var caption = button.GetComponentInChildren<Text>(true);
            caption.fontSize = caption.resizeTextMaxSize = 19;
            refresh.Add(() => caption.text = read() + "   ›");
            rows.Add(button);
        }

        private static string ColorLabel() => AccessibilitySettings.ColorMode switch
        {
            AccessibilityColorMode.Protanopia => "Протанопия",
            AccessibilityColorMode.Deuteranopia => "Дейтеранопия",
            AccessibilityColorMode.Tritanopia => "Тританопия",
            _ => "Обычный"
        };

        private static void CycleColor() => AccessibilitySettings.ColorMode = AccessibilitySettings.ColorMode switch
        {
            AccessibilityColorMode.Protanopia => AccessibilityColorMode.Deuteranopia,
            AccessibilityColorMode.Deuteranopia => AccessibilityColorMode.Tritanopia,
            AccessibilityColorMode.Tritanopia => AccessibilityColorMode.Standard,
            _ => AccessibilityColorMode.Protanopia
        };

        private void Refresh()
        {
            foreach (Action update in refresh)
                update();
        }

        private static void Position(Selectable item, float x, float y, float width, float height)
        {
            var rect = (RectTransform)item.transform;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
