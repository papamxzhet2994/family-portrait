using System;
using System.Linq;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    internal sealed class DifficultyMenuView
    {
        private const float Width = 900f, Height = 570f;
        private readonly Text notice;
        private readonly Button normal, hard;
        private readonly Font font;
        internal GameObject Panel { get; }
        internal Selectable First { get; }

        internal static string Name(RunDifficulty difficulty) =>
            difficulty == RunDifficulty.Hard ? "Высокая" : "Обычная";

        internal DifficultyMenuView(Transform canvas, GameObject credits, Font headingFont,
            Action<RunDifficulty> begin, Action close)
            : this(canvas, credits.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(candidate => candidate.name.EndsWith("paper", StringComparison.OrdinalIgnoreCase))?.sprite,
                headingFont, begin, close) { }

        internal DifficultyMenuView(Transform canvas, Sprite paper, Font headingFont,
            Action<RunDifficulty> begin, Action close)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform panel = Node("Difficulty panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            MenuPaper.Surface(panel, paper);
            MenuPaper.Title(Label(panel, "Сложность", 42, MenuPaper.Ink, 36, 16, 828, 56), headingFont);
            Line(panel, 81);
            AlbumKit.Scrap(panel, "Portrait paper", -285, 6, 225, 297, 5);
            var adam = MakeButton(panel, "Adam", SelectAdam, 58, 135, 211, 271);
            MenuPaper.Button(adam, null);
            AlbumKit.Paste(adam.transform, "Adam sketch", AlbumKit.Mark(12), 0, 51, 166, 166, 7);
            Label(adam.transform, "Крик", 25, MenuPaper.Muted, 10, 170, 190, 35, TextAnchor.MiddleCenter).font = AlbumKit.Art.hand;
            Label(panel, "Адам", 46, MenuPaper.Accent, 45, 349, 240, 66, TextAnchor.MiddleCenter).font = AlbumKit.Art.hand;

            normal = ModeRow(panel, RunDifficulty.Normal,
                "Обычные встречи и больше возможностей восстановить здоровье.",
                137, () => begin(RunDifficulty.Normal));
            hard = ModeRow(panel, RunDifficulty.Hard,
                "Сложнее группы врагов и атаки боссов. Меньше лечения, дороже покупки.",
                239, () => begin(RunDifficulty.Hard));

            notice = Label(panel, "", 18, MenuPaper.Accent, 301, 357, 563, 135);
            Line(panel, 506);
            Button back = MakeButton(panel, "Назад", close, 36, 517, 132, 38);
            Text backLabel = Label(back.transform, "Назад", 17, MenuPaper.Ink, 4, 0, 124, 38, TextAnchor.MiddleCenter);
            MenuPaper.Button(back, backLabel);
            Link(adam, right: normal, down: back);
            Link(normal, down: hard, right: hard, left: adam);
            Link(hard, up: normal, left: adam, down: back);
            Link(back, up: adam, right: normal);
            First = normal;
            Panel.SetActive(false);
        }

        private void SelectAdam()
        {
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(normal.gameObject);
            PaperSounds.Play(true);
        }

        internal GameObject ModeTarget(RunDifficulty difficulty) =>
            (difficulty == RunDifficulty.Hard ? hard : normal).gameObject;

        internal void Say(string text) => notice.text = text ?? string.Empty;

        private Button ModeRow(Transform parent, RunDifficulty difficulty, string body, int y, Action launch)
        {
            string key = difficulty == RunDifficulty.Hard ? "Hard difficulty option" : "Normal difficulty option";
            Button button = MakeButton(parent, key, launch, 292, y, 570, 92);
            var title = Label(button.transform, Name(difficulty), 33, MenuPaper.Ink, 16, 0, 134, 90);
            title.fontStyle = FontStyle.Bold;
            MenuPaper.Button(button, title);
            Label(button.transform, body, 18, MenuPaper.Muted, 151, 0, 364, 90);
            Label(button.transform, "›", 28, MenuPaper.Accent, 524, 0, 28, 90, TextAnchor.MiddleRight);
            return button;
        }

        private static Button MakeButton(Transform parent, string name, Action clicked,
            float x, float y, float width, float height)
        {
            var rect = Node(name, parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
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
            text.resizeTextMinSize = size - 3;
            text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }

        private static void Line(Transform parent, float y)
        {
            var rect = Node("Сгиб бумаги", parent);
            Place(rect, 36, y, Width - 72, 1);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = MenuPaper.Rule;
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
