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

            // One existing album sheet and the same ink palette as the rest of the UI.
            var background = Node(root, "Album paper").gameObject.AddComponent<Image>();
            Place(background.rectTransform, 0, 0, Width, Height);
            AlbumKit.Sheet(background);
            background.raycastTarget = false;

            Label(root, "Pause title", "Пауза", hand, 64, MenuPaper.Accent, 80, 18, 328, 88);
            floorName = Label(root, "Current chapter", "", hand, 28, MenuPaper.Ink, 80, 106, 328, 36);
            Line(root, 80, 148, 328, MenuPaper.Rule);
            var divider = Node(root, "Column rule").gameObject.AddComponent<Image>();
            divider.raycastTarget = false;
            divider.color = MenuPaper.Rule;
            Place(divider.rectTransform, 432, 40, 1, 438);

            resume = Action("Continue", "Продолжить", view.resume, true);
            settings = Action("Settings", "Настройки", view.openSettings);
            retry = Action("Restart", "Начать заново", view.retry);
            menu = Action("Main menu", "В главное меню", view.menu);

            rankedNote = Label(root, "Ranked run note", "Зачётный забег нельзя начать заново.", plain,
                13, MenuPaper.Muted, 84, 365, 324, 28);
            stats = Node(root, "Player stats");
            Place(stats, 80, 417, 328, 62);
            string[] names = { "Damage", "Movement", "Frequency", "Range", "Radius", "Impulses" };
            for (int i = 0; i < statValues.Length; i++)
            {
                float x = i % 3 * 109f, y = i / 3 * 29f;
                Icon(stats, names[i] + " icon", AlbumKit.Mark(i + 4), x, y, 24);
                statValues[i] = Label(stats, names[i] + " value", "", hand, 22, MenuPaper.Ink, x + 31, y - 1, 68, 27);
            }
            hint = Label(root, "Pause controls", "", plain, 13, MenuPaper.Muted, 112, 482, 296, 28);

            var sheet = Node(root, "Run notebook");
            Place(sheet, 427, 18, 595, 488);
            Label(sheet, "Notebook heading", "Текущий забег", hand, 39, MenuPaper.Ink, 48, 23, 470, 48);
            mode = Label(sheet, "Run mode", "", plain, 16, MenuPaper.Muted, 50, 75, 490, 44);
            mode.horizontalOverflow = HorizontalWrapMode.Wrap;
            seed = Label(sheet, "Run seed", "", plain, 15, MenuPaper.Muted, 50, 121, 272, 25);
            Icon(sheet, "Health icon", AlbumKit.Mark(0), 321, 118, 26);
            health = Label(sheet, "Health amount", "", hand, 23, MenuPaper.Ink, 355, 116, 94, 31);
            Icon(sheet, "Coin icon", AlbumKit.Mark(2), 458, 118, 26);
            coins = Label(sheet, "Coin amount", "", hand, 23, MenuPaper.Ink, 491, 116, 58, 31);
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
                Place((RectTransform)button.transform, 80, 175 + row++ * 59f, 328, 52);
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
            var caption = Label(box, "Caption", title, hand, 30, MenuPaper.Ink, 19, 0, 290, 52);
            // Share the authored menu's brush, colour states and pencil-focus animation.
            MenuPaper.Button(button, caption, primary);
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
