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
        private readonly Text floorName, roomName, mode, seed, health, coins, hint, rankedNote;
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

            Label(root, "Pause title", "Пауза", hand, 60, MenuPaper.Accent, 80, 22, 328, 72);
            floorName = Label(root, "Current chapter", "", hand, 28, MenuPaper.Ink, 80, 94, 328, 34);
            Line(root, 80, 132, 328, MenuPaper.Rule);
            var divider = Node(root, "Column rule").gameObject.AddComponent<Image>();
            divider.raycastTarget = false;
            divider.color = MenuPaper.Rule;
            Place(divider.rectTransform, 432, 40, 1, 438);

            resume = Action("Continue", "Продолжить", view.resume, true);
            settings = Action("Settings", "Настройки", view.openSettings);
            retry = Action("Restart", "Начать заново", view.retry);
            menu = Action("Main menu", "В главное меню", view.menu);

            rankedNote = Label(root, "Ranked run note", "Зачётный забег нельзя начать заново.", plain,
                13, MenuPaper.Muted, 84, 296, 324, 35);
            stats = Node(root, "Player stats");
            Place(stats, 80, 348, 328, 128);
            Label(stats, "Stat heading", "Характеристики", hand, 27, MenuPaper.Ink, 0, 0, 328, 29);
            Line(stats, 0, 31, 328, MenuPaper.Rule);
            string[] names = { "Damage", "Movement", "Frequency", "Range", "Radius", "Impulses" };
            string[] captions = { "Урон", "Скорость", "Частота", "Дальность", "Радиус", "Импульсы" };
            for (int i = 0; i < statValues.Length; i++)
            {
                float x = i % 2 * 166f, y = 35 + i / 2 * 29f;
                Icon(stats, names[i] + " icon", AlbumKit.Mark(i + 4), x, y + 3, 23);
                Label(stats, names[i] + " label", captions[i], plain, 13, MenuPaper.Muted, x + 28, y, 72, 27);
                statValues[i] = Label(stats, names[i] + " value", "", hand, 22, MenuPaper.Ink, x + 103, y, 57, 27);
                statValues[i].alignment = TextAnchor.MiddleRight;
            }
            hint = Label(root, "Pause controls", "", plain, 13, MenuPaper.Muted, 112, 482, 296, 28);

            var sheet = Node(root, "Run notebook");
            Place(sheet, 427, 18, 595, 488);
            Label(sheet, "Notebook heading", "Текущий забег", hand, 40, MenuPaper.Ink, 48, 17, 470, 48);
            roomName = Label(sheet, "Current room", "", hand, 29, MenuPaper.Ink, 50, 66, 500, 33);
            mode = Label(sheet, "Run mode", "", plain, 15, MenuPaper.Muted, 50, 103, 500, 39);
            mode.horizontalOverflow = HorizontalWrapMode.Wrap;
            seed = Label(sheet, "Run seed", "", plain, 15, MenuPaper.Muted, 50, 143, 266, 28);
            Icon(sheet, "Health icon", AlbumKit.Mark(0), 321, 143, 26);
            health = Label(sheet, "Health amount", "", hand, 23, MenuPaper.Ink, 355, 141, 94, 31);
            Icon(sheet, "Coin icon", AlbumKit.Mark(2), 458, 143, 26);
            coins = Label(sheet, "Coin amount", "", hand, 23, MenuPaper.Ink, 491, 141, 58, 31);
            Line(sheet, 49, 177, 505, MenuPaper.Rule);

            var host = Node(sheet, "Inventory area");
            Place(host, 49, 185, PauseItemPanel.JournalWidth, PauseItemPanel.JournalHeight);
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
                roomName.text = run.CurrentRoom != null ? run.CurrentRoom.Title : run.FloorTitle;
                string difficulty = DifficultyMenuView.Name(run.Difficulty);
                string rules = string.IsNullOrEmpty(run.RunModeStatus) ? difficulty : run.RunModeStatus;
                if (run.Floor != null)
                {
                    mode.text = $"{rules} · {TimeCaption(run.ElapsedRunSeconds)} · Зачищено: {run.ClearedCombatRooms}";
                    seed.text = $"Сид: {run.CampaignSeed}";
                }
                else
                {
                    mode.text = rules;
                    seed.text = string.Empty;
                }
                health.text = run.Health == null ? "—" : $"{run.Health.Current:0.#}/{run.Health.Max:0.#}";
                coins.text = run.Player == null ? "—" : run.Player.Coins.ToString();
                stats.gameObject.SetActive(AccessibilitySettings.ShowStats && run.Player != null);
                if (stats.gameObject.activeSelf)
                {
                    var value = run.Player.Stats;
                    var basis = run.Player.HudBase;
                    Stat(0, value.Damage, basis.Damage);
                    Stat(1, value.MoveSpeed, basis.MoveSpeed);
                    Stat(2, value.FireRate, basis.FireRate);
                    Stat(3, value.Range, basis.Range);
                    Stat(4, value.Radius, basis.Radius);
                    Stat(5, value.Impulses, basis.Impulses);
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

        internal static string TimeCaption(int seconds)
        {
            seconds = Mathf.Max(0, seconds);
            return seconds >= 3600 ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}" :
                $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private void Stat(int index, float value, float basis)
        {
            bool equal = Mathf.Approximately(value, basis);
            bool more = value > basis;
            var label = statValues[index];
            label.text = value.ToString("0.##") + (equal ? "" : more ? " +" : " −");
            bool standard = AccessibilitySettings.ColorMode == AccessibilityColorMode.Standard;
            label.color = equal ? MenuPaper.Ink : more ?
                standard ? MenuPaper.Success : new Color32(38, 72, 106, 255) :
                standard ? MenuPaper.Accent : new Color32(120, 71, 23, 255);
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
                Place((RectTransform)button.transform, 80, 144 + row++ * 49f, 328, 44);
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
            var caption = Label(box, "Caption", title, hand, 30, MenuPaper.Ink, 19, 0, 290, 44);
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
