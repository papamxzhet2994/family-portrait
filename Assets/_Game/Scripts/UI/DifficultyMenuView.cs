using System;
using System.Linq;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    internal sealed class DifficultyMenuView
    {
        private const float Width = 770f, Height = 402f;
        private static readonly Color32 Ink = new(62, 33, 25, 255);
        private static readonly Color32 Rust = new(134, 57, 41, 255);
        private static readonly Color32 Muted = new(97, 72, 59, 255);
        private readonly Text notice;
        private readonly Button normal, hard;
        private readonly Font font;
        internal GameObject Panel { get; }
        internal Selectable First { get; }

        internal static string Name(RunDifficulty difficulty) =>
            difficulty == RunDifficulty.Hard ? "Hard" : "Normal";

        internal DifficultyMenuView(Transform canvas, GameObject credits, Font headingFont,
            Action<RunDifficulty> begin, Action close)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform panel = Node("Difficulty panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            Sprite paper = credits.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(candidate => candidate.name.EndsWith("paper", StringComparison.OrdinalIgnoreCase))?.sprite;
            var sheet = Panel.AddComponent<Image>();
            sheet.sprite = paper;
            sheet.color = paper != null ? Color.white : new Color32(214, 188, 152, 255);
            Tint(panel, 0, 0, Width, Height, new Color32(224, 201, 168, 218));
            Label(panel, "НОВАЯ ИГРА", 15, Rust, 29, 15, 310, 24);
            var heading = Label(panel, "Выбор сложности", 37, Ink, 29, 41, 712, 48);
            heading.font = headingFont != null ? headingFont : font;
            Tint(panel, 29, 100, 712, 2, new Color32(130, 70, 47, 150));

            normal = ModeCard(panel, RunDifficulty.Normal,
                "Привычный темп CHILDHOOD I: обычные враги, ресурсы и награды.",
                29, () => begin(RunDifficulty.Normal));
            hard = ModeCard(panel, RunDifficulty.Hard,
                "Больше смешанных групп и элит, новые связки у боссов. Меньше лечения, дороже покупки.",
                395, () => begin(RunDifficulty.Hard));
            Button back = MakeButton(panel, "Назад", close, 29, 338, 141, 42);
            Label(back.transform, "Назад", 17, Ink, 10, 0, 121, 42, TextAnchor.MiddleCenter);
            notice = Label(panel, "", 16, Rust, 192, 336, 544, 45, TextAnchor.MiddleLeft);
            Link(normal, down: back, right: hard);
            Link(hard, down: back, left: normal);
            Link(back, up: normal);
            First = normal;
            Panel.SetActive(false);
        }

        internal GameObject ModeTarget(RunDifficulty difficulty) =>
            (difficulty == RunDifficulty.Hard ? hard : normal).gameObject;

        internal void Say(string text) => notice.text = text ?? string.Empty;

        private Button ModeCard(Transform parent, RunDifficulty difficulty, string body, int x, Action launch)
        {
            string key = difficulty == RunDifficulty.Hard ? "Hard difficulty option" : "Normal difficulty option";
            Button button = MakeButton(parent, key, launch, x, 125, 346, 184);
            var title = Label(button.transform, Name(difficulty), 26, Ink, 17, 15, 312, 44);
            title.fontStyle = FontStyle.Bold;
            Tint(button.transform, 17, 64, 311, 1, new Color32(130, 70, 47, 167));
            Label(button.transform, body, 17, Muted, 17, 77, 312, 75, TextAnchor.UpperLeft);
            Label(button.transform, "Начать", 15, Rust, 17, 151, 312, 24, TextAnchor.MiddleRight);
            return button;
        }

        private static Button MakeButton(Transform parent, string name, Action clicked,
            float x, float y, float width, float height)
        {
            var rect = Node(name, parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color32(163, 128, 97, 255);
            Button button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color32(238, 216, 190, 219);
            colors.highlightedColor = new Color32(255, 229, 193, 255);
            colors.selectedColor = new Color32(255, 226, 178, 255);
            colors.pressedColor = new Color32(195, 141, 106, 255);
            button.colors = colors;
            button.targetGraphic = image;
            button.onClick.AddListener(() => clicked());
            return button;
        }

        private Text Label(Transform parent, string content, int size, Color ink,
            float x, float y, float width, float height, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var rect = Node("Текст", parent);
            Place(rect, x, y, width, height);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = ink;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }

        private static void Tint(Transform parent, float x, float y, float width, float height, Color color)
        {
            var rect = Node("Бумага / чернила", parent);
            Place(rect, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Link(Selectable control, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private static RectTransform Node(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
