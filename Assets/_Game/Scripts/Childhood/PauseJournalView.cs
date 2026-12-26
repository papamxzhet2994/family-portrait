using FamilyPortrait.Controls;
using FamilyPortrait.Floors;
using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // A separate pause composition. The original card still owns death/completion.
    // The existing HUD callbacks remain the sole entry points for run actions.
    internal sealed class PauseJournalView
    {
        internal const float Width = 1040f, Height = 524f;
        private static readonly Color32 Cream = new(239, 220, 187, 255);
        private static readonly Color32 Soft = new(181, 166, 145, 255);
        private static readonly Color32 Red = new(123, 53, 46, 255);
        internal static readonly Color Backdrop = new Color(.065f, .059f, .053f, .79f);
        private readonly RectTransform root, overlay, stats;
        private readonly CanvasGroup group;
        private readonly Button resume, settings, retry, menu;
        private readonly Text floorName, mode, seed, health, coins, hint, rankedNote;
        private readonly Text[] statValues = new Text[6];
        private readonly PauseItemPanel inventory;
        private readonly Font hand, plain;
        private float reveal;
        private Vector2 lastSize;
        internal RectTransform Root => root;
        internal Selectable First => resume;
        internal Selectable Settings => settings;
        internal bool Visible => root.gameObject.activeSelf;

        internal PauseJournalView(Stage02HudView view)
        {
            overlay = (RectTransform)view.overlay.transform;
            hand = AlbumKit.Art.hand;
            plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = Node(overlay, "Pause journal");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.sizeDelta = new Vector2(Width, Height);
            group = root.gameObject.AddComponent<CanvasGroup>();

            Label(root, "Pause title", "Пауза", hand, 78, Cream, 12, 14, 390, 98);
            floorName = Label(root, "Current chapter", "", plain, 21, Soft, 18, 106, 375, 31);
            Line(root, 18, 148, 330, new Color32(145, 110, 82, 155));

            resume = Action("Continue", "Продолжить", view.resume, true);
            settings = Action("Settings", "Настройки", view.openSettings);
            retry = Action("Restart", "Начать заново", view.retry);
            menu = Action("Main menu", "В главное меню", view.menu);

            rankedNote = Label(root, "Ranked run note", "Зачётный забег нельзя начать заново.", plain,
                13, Soft, 23, 365, 350, 28);
            stats = Node(root, "Player stats");
            Place(stats, 20, 417, 350, 62);
            string[] names = { "Damage", "Movement", "Frequency", "Range", "Radius", "Impulses" };
            for (int i = 0; i < statValues.Length; i++)
            {
                float x = i % 3 * 119f, y = i / 3 * 29f;
                Icon(stats, names[i] + " icon", AlbumKit.Mark(i + 4), x, y, 24);
                statValues[i] = Label(stats, names[i] + " value", "", plain, 16, Cream, x + 31, y - 1, 80, 27);
            }
            hint = Label(root, "Pause controls", "", plain, 14, Soft, 18, 482, 376, 28);

            var sheet = Node(root, "Run notebook");
            Place(sheet, 427, 18, 595, 488);
            var paper = sheet.gameObject.AddComponent<Image>();
            AlbumKit.Sheet(paper);
            paper.raycastTarget = false;
            Label(sheet, "Notebook heading", "Текущий забег", hand, 39, MenuPaper.Ink, 48, 23, 470, 48);
            mode = Label(sheet, "Run mode", "", plain, 16, MenuPaper.Muted, 50, 75, 490, 44);
            mode.horizontalOverflow = HorizontalWrapMode.Wrap;
            seed = Label(sheet, "Run seed", "", plain, 15, MenuPaper.Muted, 50, 121, 272, 25);
            Icon(sheet, "Health icon", AlbumKit.Mark(0), 321, 118, 26);
            health = Label(sheet, "Health amount", "", plain, 17, MenuPaper.Ink, 355, 116, 94, 31);
            Icon(sheet, "Coin icon", AlbumKit.Mark(2), 458, 118, 26);
            coins = Label(sheet, "Coin amount", "", plain, 17, MenuPaper.Ink, 491, 116, 58, 31);
            Line(sheet, 49, 151, 505, MenuPaper.Rule);

            var host = Node(sheet, "Inventory area");
            Place(host, 49, 163, PauseItemPanel.JournalWidth, 303);
            inventory = new PauseItemPanel(view, host);
            root.gameObject.SetActive(false);
        }

        internal static float FitScale(Vector2 size)
        {
            return Mathf.Clamp(Mathf.Min(1f, (size.x - 56f) / Width, (size.y - 44f) / Height), .01f, 1f);
        }

        internal void Show(Stage02Run run, bool hasSettings)
        {
            bool opening = !Visible;
            if (opening)
            {
                root.gameObject.SetActive(true);
                reveal = 0f;
                group.alpha = 0f;
                settings.gameObject.SetActive(hasSettings);
                retry.gameObject.SetActive(!run.RankedDaily);
                rankedNote.gameObject.SetActive(run.RankedDaily);
                ArrangeActions();
                floorName.text = run.FloorTitle;
                string difficulty = DifficultyMenuView.Name(run.Difficulty);
                mode.text = string.IsNullOrEmpty(run.RunModeStatus) ? difficulty : run.RunModeStatus + " · " + difficulty;
                if (run.Floor != null)
                    seed.text = $"Сид: {run.CampaignSeed}";
                else
                    seed.text = "CHILDHOOD";
                health.text = run.Health == null ? "—" : $"{run.Health.Current:0.#}/{run.Health.Max:0.#}";
                coins.text = run.Player == null ? "—" : run.Player.Coins.ToString();
                stats.gameObject.SetActive(AccessibilitySettings.ShowStats && run.Player != null);
                if (stats.gameObject.activeSelf)
                {
                    var value = run.Player.Stats;
                    statValues[0].text = value.Damage.ToString("0.##");
                    statValues[1].text = value.MoveSpeed.ToString("0.##");
                    statValues[2].text = value.FireRate.ToString("0.##");
                    statValues[3].text = value.Range.ToString("0.##");
                    statValues[4].text = value.Radius.ToString("0.##");
                    statValues[5].text = value.Impulses.ToString();
                }
                EventSystem.current?.SetSelectedGameObject(resume.gameObject);
            }

            // Refresh hints while visible to handle gamepad/keyboard swaps.
            string prompt = UiNavigation.Hint(true);
            if (hint.text != prompt) hint.text = prompt;
            inventory.Show(true, run.Player, run.Floor?.ActiveModifiers ?? FloorModifier.None);
            // No gameplay-time coroutine: the game deliberately runs at timeScale == 0.
            float effects = AccessibilitySettings.EffectsIntensity;
            reveal = effects <= 0f ? 1f : Mathf.MoveTowards(reveal, 1f,
                Time.unscaledDeltaTime / Mathf.Max(.025f, .16f * effects));
            group.alpha = reveal;
            Vector2 size = overlay.rect.size;
            if (lastSize != size || reveal < 1f || opening)
            {
                lastSize = size;
                root.localScale = Vector3.one * FitScale(size);
            }
            root.anchoredPosition = new Vector2(0f, -6f * (1f - reveal) * effects);
        }

        internal void Hide()
        {
            if (!Visible) return;
            inventory.Show(false, null);
            root.gameObject.SetActive(false);
        }

        internal void Scroll(float axis) => inventory.Scroll(axis);

        private void ArrangeActions()
        {
            Button[] actions = { resume, settings, retry, menu };
            Button previous = null;
            int row = 0;
            foreach (Button button in actions)
            {
                if (!button.gameObject.activeSelf) continue;
                Place((RectTransform)button.transform, 16, 175 + row++ * 59f, 358, 52);
                MenuPaper.Link(button, up: previous);
                if (previous != null)
                {
                    var path = previous.navigation;
                    path.selectOnDown = button;
                    previous.navigation = path;
                }
                previous = button;
            }
            var last = previous.navigation;
            last.selectOnDown = resume;
            previous.navigation = last;
            var first = resume.navigation;
            first.selectOnUp = previous;
            resume.navigation = first;
        }

        private Button Action(string name, string title, Button original, bool primary = false)
        {
            var box = Node(root, name);
            var fill = box.gameObject.AddComponent<Image>();
            fill.sprite = AlbumKit.Art.brush;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var caption = Label(box, "Caption", title, plain, 25, Cream, 21, 0, 298, 52);
            // Clear, broad hit boxes, with a visibly different focused/pressed state.
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = .07f;
            colors.normalColor = primary ? Red : new Color32(123, 105, 85, 24);
            colors.highlightedColor = colors.selectedColor = primary
                ? new Color32(164, 77, 58, 255) : new Color32(181, 144, 99, 86);
            colors.pressedColor = primary ? new Color32(95, 37, 31, 255) : new Color32(181, 144, 99, 135);
            colors.disabledColor = new Color32(110, 96, 77, 40);
            button.colors = colors;
            box.gameObject.AddComponent<PencilFocus>();
            if (primary)
                Label(box, "Continue chevron", "›", plain, 34, Cream, 321, 0, 24, 50);
            button.onClick.AddListener(() =>
            {
                if (original != null) original.onClick.Invoke();
            });
            button.interactable = original != null;
            return button;
        }

        private static RectTransform Node(Transform parent, string name)
        {
            var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            return box;
        }

        private static void Place(RectTransform box, float x, float y, float w, float h)
        {
            box.anchorMin = box.anchorMax = box.pivot = Vector2.up;
            box.anchoredPosition = new Vector2(x, -y);
            box.sizeDelta = new Vector2(w, h);
        }

        private static Text Label(Transform parent, string name, string value, Font font, int size, Color tint,
            float x, float y, float w, float h)
        {
            var label = Node(parent, name).gameObject.AddComponent<Text>();
            label.text = value;
            label.font = font;
            label.fontSize = size;
            label.color = tint;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(size, 13);
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            Place(label.rectTransform, x, y, w, h);
            return label;
        }

        private static void Line(Transform parent, float x, float y, float w, Color tint)
        {
            var image = Node(parent, "Divider").gameObject.AddComponent<Image>();
            image.sprite = AlbumKit.Art.scratch;
            image.color = tint;
            image.raycastTarget = false;
            Place(image.rectTransform, x, y, w, 2);
        }

        private static void Icon(Transform parent, string name, Sprite sprite, float x, float y, float size)
        {
            var image = Node(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Place(image.rectTransform, x, y, size, size);
        }
    }
}
