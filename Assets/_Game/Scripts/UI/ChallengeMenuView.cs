using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Challenges;
using FamilyPortrait.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    internal sealed class ChallengeMenuView
    {
        private const float Width = 876f, Height = 584f;
        private const int Rows = 6;
        private static readonly Color32 Ink = new(62, 33, 25, 255);
        private static readonly Color32 Faded = new(104, 77, 65, 255);
        private static readonly Color32 Rust = new(133, 57, 43, 255);
        private static readonly Color32 Completed = new(60, 85, 65, 255);

        private readonly Font font;
        private readonly Button[] rowButtons = new Button[Rows];
        private readonly Text[] rowTitles = new Text[Rows], rowStates = new Text[Rows];
        private readonly Button previous, next, back, start, resume;
        private readonly Text count, pages, title, badge, description, reward, stats, notice;
        private readonly Func<ChallengeDefinition, bool, bool> launch;
        private readonly IReadOnlyList<ChallengeDefinition> definitions;
        private readonly bool[] unlocked, completed, continues;
        private int page, selected;
        private float confirmUntil = -1f;

        internal GameObject Panel { get; }
        internal Selectable First => definitions.Count == 0 ? back : rowButtons[selected % Rows];

        internal static ChallengeMenuView Create(Transform canvas, GameObject home, GameObject credits,
            Button first, Action open, Action close, Func<ChallengeDefinition, bool, bool> launch)
        {
            if (first == null || ChallengeCatalog.All.Count == 0)
                return null;

            var container = first.transform.parent;
            var animation = home.GetComponent<MenuPanel>();
            Vector2 Rest(RectTransform rect) => animation != null ? animation.RestPosition(rect) : rect.anchoredPosition;
            var rows = container.GetComponentsInChildren<Button>(true)
                .Where(button => button.transform.parent == container)
                .OrderByDescending(button => Rest((RectTransform)button.transform).y).ToList();
            int firstIndex = rows.IndexOf(first);
            if (firstIndex < 0)
                return null;
            // The first button may already be sliding in at Start. The clone has no
            // registered animation target yet, so its live X is not an authored position.
            Vector2 origin = Rest((RectTransform)first.transform);
            Button entry = UnityEngine.Object.Instantiate(first, container, false);
            entry.name = "Challenges menu button";
            entry.onClick = new Button.ButtonClickedEvent();
            entry.onClick.AddListener(() => open());
            entry.transform.SetSiblingIndex(first.transform.GetSiblingIndex() + 1);
            Text label = entry.GetComponentInChildren<Text>(true);
            if (label != null)
                label.text = "Испытания";
            rows.Insert(firstIndex + 1, entry);

            const float stride = 46f;
            for (int i = 0; i < rows.Count; i++)
            {
                var rect = (RectTransform)rows[i].transform;
                float rowX = rows[i] == entry ? origin.x : Rest(rect).x;
                var position = new Vector2(rowX, origin.y - i * stride);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 42f);
                if (animation == null)
                    rect.anchoredPosition = position;
                else
                    animation.PlaceRow(rect, position, before: i + 1 < rows.Count ? (RectTransform)rows[i + 1].transform : null);
            }

            Sprite paper = credits.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(image => image.name.EndsWith("paper", StringComparison.OrdinalIgnoreCase))?.sprite;
            return new ChallengeMenuView(canvas, label != null ? label.font : null, paper, close, launch);
        }

        internal static void WireHome(GameObject home, Selectable firstHomeControl)
        {
            if (firstHomeControl == null)
                return;
            var group = firstHomeControl.transform.parent;
            var animation = home.GetComponent<MenuPanel>();
            float RowY(Button button)
            {
                var rect = (RectTransform)button.transform;
                return (animation != null ? animation.RestPosition(rect) : rect.anchoredPosition).y;
            }
            var rows = group.GetComponentsInChildren<Button>(true)
                .Where(button => button.transform.parent == group && button.gameObject.activeSelf)
                .OrderByDescending(RowY).ToArray();
            if (rows.Length > 6)
            {
                // With normal Continue + Challenges there are seven authored cover actions.
                // Keep the bottom row within the 602px paper, even with its rotation.
                float firstTop = RowY(rows[0]);
                for (int i = 0; i < rows.Length; i++)
                {
                    var rect = (RectTransform)rows[i].transform;
                    Vector2 rest = animation != null ? animation.RestPosition(rect) : rect.anchoredPosition;
                    var line = new Vector2(rest.x, firstTop - i * 41f);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 37f);
                    if (animation == null)
                        rect.anchoredPosition = line;
                    else
                        animation.PlaceRow(rect, line);
                }
            }
            var navigable = rows.Where(button => button.interactable).ToArray();
            for (int i = 0; i < navigable.Length; i++)
                Link(navigable[i], up: i > 0 ? navigable[i - 1] : null,
                    down: i + 1 < navigable.Length ? navigable[i + 1] : null);
        }

        private ChallengeMenuView(Transform canvas, Font titleFont, Sprite paper, Action close,
            Func<ChallengeDefinition, bool, bool> launch)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            this.launch = launch;
            definitions = ChallengeCatalog.All;
            unlocked = new bool[definitions.Count];
            completed = new bool[definitions.Count];
            continues = new bool[definitions.Count];
            RectTransform panel = Node("Challenges panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            var background = Image(panel, paper, paper != null ? Color.white : new Color32(217, 193, 157, 255));
            background.raycastTarget = true;
            Tint(panel, 0, 0, Width, Height, new Color32(224, 201, 168, 210));
            Text heading = Label(panel, "Испытания", 42, Ink, 30, 11, 460, 64);
            heading.font = titleFont != null ? titleFont : font;
            count = Label(panel, "Завершено", 17, Faded, 568, 24, 275, 34, TextAnchor.MiddleRight);
            Tint(panel, 30, 76, Width - 60, 2, new Color32(133, 72, 49, 155));
            Tint(panel, 393, 98, 1, 388, new Color32(133, 72, 49, 130));

            for (int i = 0; i < Rows; i++)
            {
                int slot = i;
                Button row = Button(panel, string.Empty, () => SelectSlot(slot), 30, 95 + i * 58, 339, 50, out Text label);
                row.name = "Вариант испытания " + (i + 1);
                rowTitles[i] = label;
                Place(label.rectTransform, 12, 4, 313, 24);
                rowStates[i] = Label(row.transform, "", 13, Faded, 12, 28, 313, 19);
                rowButtons[i] = row;
            }
            previous = Button(panel, "‹", () => Turn(-1), 30, 453, 45, 37, out _);
            next = Button(panel, "›", () => Turn(1), 324, 453, 45, 37, out _);
            pages = Label(panel, "", 15, Faded, 82, 453, 235, 37, TextAnchor.MiddleCenter);
            title = Label(panel, "", 29, Ink, 420, 91, 426, 47);
            title.fontStyle = FontStyle.Bold;
            badge = Label(panel, "", 15, Rust, 421, 139, 421, 24);
            badge.fontStyle = FontStyle.Bold;
            description = Label(panel, "", 17, Ink, 421, 172, 420, 145, TextAnchor.UpperLeft);
            reward = Label(panel, "", 17, Rust, 421, 323, 420, 70, TextAnchor.UpperLeft);
            stats = Label(panel, "", 16, Faded, 421, 396, 420, 82, TextAnchor.UpperLeft);
            notice = Label(panel, "", 15, Rust, 421, 477, 421, 37, TextAnchor.UpperLeft);
            back = Button(panel, "Назад", close, 30, 520, 132, 43, out _);
            start = Button(panel, "Начать", () => Launch(false), 421, 520, 177, 43, out _);
            resume = Button(panel, "Продолжить", () => Launch(true), 616, 520, 225, 43, out _);
            Panel.SetActive(false);
        }

        internal void Refresh()
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                ChallengeDefinition definition = definitions[i];
                unlocked[i] = ChallengeProgress.Unlocked(definition);
                completed[i] = ChallengeProgress.Completed(definition.Id);
                continues[i] = unlocked[i] && ChallengeLaunch.CanResume(definition.Id);
            }
            confirmUntil = -1f;
            if (definitions.Count > 0)
            {
                selected = Mathf.Clamp(selected, 0, definitions.Count - 1);
                page = selected / Rows;
            }
            Draw();
        }

        internal void Tick()
        {
            if (!Panel.activeInHierarchy)
                return;
            GameObject current = EventSystem.current?.currentSelectedGameObject;
            for (int i = 0; i < Rows; i++)
                if (rowButtons[i].gameObject == current && page * Rows + i != selected)
                {
                    SelectSlot(i);
                    break;
                }
            if (confirmUntil >= 0f && (Time.unscaledTime > confirmUntil || current != start.gameObject))
            {
                confirmUntil = -1f;
                notice.text = string.Empty;
            }
        }

        internal bool CancelConfirmation()
        {
            if (confirmUntil < 0f || Time.unscaledTime > confirmUntil)
                return false;
            confirmUntil = -1f;
            notice.text = string.Empty;
            return true;
        }

        private void SelectSlot(int slot)
        {
            int id = page * Rows + slot;
            if (id < 0 || id >= definitions.Count)
                return;
            selected = id;
            confirmUntil = -1f;
            Draw();
        }

        private void Turn(int direction)
        {
            int target = Mathf.Clamp(page + direction, 0, PageCount - 1);
            if (target == page)
                return;
            page = target;
            selected = page * Rows;
            confirmUntil = -1f;
            Draw();
            EventSystem.current?.SetSelectedGameObject(First.gameObject);
        }

        private int PageCount => Mathf.Max(1, (definitions.Count + Rows - 1) / Rows);

        private void Launch(bool continuing)
        {
            if (definitions.Count == 0 || !unlocked[selected] || continuing && !continues[selected])
                return;
            if (!continuing && continues[selected] && (confirmUntil < 0f || Time.unscaledTime > confirmUntil))
            {
                confirmUntil = Time.unscaledTime + 4f;
                notice.text = "Нажми «Начать» ещё раз, чтобы заменить сохранение этого испытания.";
                return;
            }
            if (!launch(definitions[selected], continuing))
            {
                confirmUntil = -1f;
                notice.text = continuing ? "Не удалось восстановить это испытание." : "Не удалось начать испытание.";
            }
        }

        private void Draw()
        {
            int shown = Mathf.Min(Rows, definitions.Count - page * Rows);
            for (int i = 0; i < Rows; i++)
            {
                int index = page * Rows + i;
                bool visible = i < shown;
                rowButtons[i].gameObject.SetActive(visible);
                if (!visible)
                    continue;
                rowTitles[i].text = definitions[index].Title;
                rowTitles[i].fontStyle = index == selected ? FontStyle.Bold : FontStyle.Normal;
                rowStates[i].text = State(index);
                rowStates[i].color = completed[index] ? Completed : Faded;
            }
            count.text = $"Завершено: {completed.Count(done => done)}/{definitions.Count}";
            pages.text = $"Лист {page + 1} / {PageCount}";
            previous.interactable = page > 0;
            next.interactable = page + 1 < PageCount;
            if (definitions.Count > 0)
            {
                ChallengeDefinition definition = definitions[selected];
                title.text = definition.Title;
                badge.text = State(selected);
                badge.color = completed[selected] ? Completed : Rust;
                description.text = unlocked[selected] ? definition.Description :
                    "Условие открытия\n" + definition.UnlockHint;
                reward.text = string.IsNullOrWhiteSpace(definition.RewardTitle) ? string.Empty : "Награда\n" + definition.RewardTitle;
                stats.text = FormatStats(definition.Id);
            }
            notice.text = string.Empty;
            start.interactable = definitions.Count > 0 && unlocked[selected];
            resume.interactable = definitions.Count > 0 && unlocked[selected] && continues[selected];
            Wire(shown);
        }

        private static string FormatStats(string id)
        {
            var record = ChallengeProgress.GetStats(id);
            if (record.Attempts == 0)
                return "Попыток пока не было";
            return $"Попыток: {record.Attempts}    Побед: {record.Wins}    Поражений: {record.Deaths}\n" +
                $"Лучшее время: {ProfileAlbumEntries.FormatDuration(record.BestSeconds, "—")}";
        }

        private string State(int id)
        {
            if (!unlocked[id]) return "Закрыто";
            if (continues[id]) return completed[id] ? "Пройдено · есть сохранение" : "Есть сохранение";
            return completed[id] ? "Пройдено" : "Открыто";
        }

        private void Wire(int shown)
        {
            Selectable primary = start.interactable ? start : back;
            Selectable pager = previous.interactable ? previous : next.interactable ? next : back;
            Selectable row = shown > 0 ? rowButtons[selected % Rows] : back;
            for (int i = 0; i < shown; i++)
                Link(rowButtons[i], up: i > 0 ? rowButtons[i - 1] : null,
                    down: i + 1 < shown ? rowButtons[i + 1] : pager, right: primary);
            Link(previous, up: row, down: back, right: next.interactable ? next : primary);
            Link(next, up: row, down: back, left: previous.interactable ? previous : row, right: primary);
            Link(back, up: pager != back ? pager : row, right: start.interactable ? start : null);
            Link(start, up: row, left: back, right: resume.interactable ? resume : null);
            Link(resume, up: row, left: start);
        }

        private static void Link(Selectable item, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private Button Button(Transform parent, string caption, Action clicked,
            float x, float y, float width, float height, out Text text)
        {
            RectTransform rect = Node(caption, parent);
            Place(rect, x, y, width, height);
            Image(rect, null, new Color32(164, 125, 97, 255));
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color32(235, 216, 192, 230);
            colors.highlightedColor = new Color32(255, 229, 193, 255);
            colors.selectedColor = new Color32(255, 227, 181, 255);
            colors.pressedColor = new Color32(189, 131, 98, 255);
            colors.disabledColor = new Color32(164, 157, 145, 180);
            button.colors = colors;
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => clicked());
            text = Label(rect, caption, 17, Ink, 7, 0, width - 14, height, TextAnchor.MiddleCenter);
            return button;
        }

        private Text Label(Transform parent, string content, int size, Color color,
            float x, float y, float width, float height, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rect = Node("Текст", parent);
            Place(rect, x, y, width, height);
            var label = rect.gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = font;
            label.text = content;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }

        private static void Tint(Transform parent, float x, float y, float width, float height, Color color)
        {
            var rect = Node("Бумага / чернила", parent);
            Place(rect, x, y, width, height);
            Image(rect, null, color).raycastTarget = false;
        }

        private static Image Image(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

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
