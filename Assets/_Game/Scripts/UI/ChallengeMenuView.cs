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
        private const float Width = 900f, Height = 570f;
        private const int Rows = 10;
        private readonly Font font;
        private readonly Image conditionSeal;
        private readonly Button[] rowButtons = new Button[Rows];
        private readonly Text[] rowTitles = new Text[Rows], rowStates = new Text[Rows];
        private readonly Image[] markers = new Image[Rows];
        private readonly Button previous, next, back, start, resume;
        private readonly Text count, pages, title, badge, description, reward, stats, notice, startLabel;
        private readonly Func<ChallengeDefinition, bool, bool> launch;
        private readonly IReadOnlyList<ChallengeDefinition> definitions;
        private readonly bool[] unlocked, completed, continues;
        private int page, selected;
        private float confirmUntil = -1f;

        internal GameObject Panel { get; }
        internal Selectable First => definitions.Count == 0 ? back : rowButtons[selected % Rows];

        internal static ChallengeMenuView Create(Transform canvas, Font titleFont, Sprite paper,
            Action close, Func<ChallengeDefinition, bool, bool> launch) =>
            ChallengeCatalog.All.Count == 0 ? null : new ChallengeMenuView(canvas, titleFont, paper, close, launch);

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
            MenuPaper.Surface(panel, paper);
            MenuPaper.Title(Label(panel, "Испытания", 42, MenuPaper.Ink, 36, 16, 510, 56), titleFont);
            AlbumKit.Paste(panel, "Pin", AlbumKit.Mark(29), -187, 241, 53, 53, 8);
            count = Label(panel, "", 17, MenuPaper.Muted, 568, 28, 296, 36, TextAnchor.MiddleRight);
            Tint(panel, 36, 81, Width - 72, 1, MenuPaper.Rule);

            for (int i = 0; i < Rows; i++)
            {
                int slot = i;
                Button row = Button(panel, string.Empty, () => SelectSlot(slot), 36, 97 + i * 36, 342, 34, out Text label);
                row.name = "Вариант испытания " + (i + 1);
                rowTitles[i] = label;
                Place(label.rectTransform, 12, 0, 245, 34);
                label.alignment = TextAnchor.MiddleLeft;
                markers[i] = Tint(row.transform, 0, 0, 3, 34, MenuPaper.Accent);
                rowStates[i] = Label(row.transform, "", 14, MenuPaper.Muted, 252, 1, 80, 31, TextAnchor.MiddleRight);
                rowButtons[i] = row;
            }
            previous = Button(panel, "‹", () => Turn(-1), 36, 464, 46, 34, out _);
            next = Button(panel, "›", () => Turn(1), 332, 464, 46, 34, out _);
            pages = Label(panel, "", 15, MenuPaper.Muted, 94, 464, 226, 34, TextAnchor.MiddleCenter);
            bool paged = PageCount > 1;
            previous.gameObject.SetActive(paged);
            next.gameObject.SetActive(paged);
            pages.gameObject.SetActive(paged);

            const int detailX = 428, detailWidth = 436;
            AlbumKit.Scrap(panel, "Challenge letter", 193, -6, 481, 409, -1.3f);
            conditionSeal = AlbumKit.Paste(panel, "Condition", AlbumKit.Mark(29), 371, 144, 71, 71, -9);
            title = Label(panel, "", 34, MenuPaper.Ink, detailX, 102, detailWidth - 86, 46);
            title.font = AlbumKit.Art.hand;
            title.fontStyle = FontStyle.Normal;
            badge = Label(panel, "", 16, MenuPaper.Muted, detailX, 151, detailWidth, 30);
            description = Label(panel, "", 21, MenuPaper.Ink, detailX, 198, detailWidth, 100, TextAnchor.UpperLeft);
            reward = Label(panel, "", 17, MenuPaper.Muted, detailX, 310, detailWidth, 42, TextAnchor.UpperLeft);
            stats = Label(panel, "", 17, MenuPaper.Muted, detailX, 358, detailWidth, 35, TextAnchor.UpperLeft);
            notice = Label(panel, "", 17, MenuPaper.Accent, detailX, 426, detailWidth, 65, TextAnchor.MiddleLeft);
            Tint(panel, 36, 506, Width - 72, 1, MenuPaper.Rule);
            back = Button(panel, "Назад", close, 36, 517, 132, 38, out _);
            start = Button(panel, "Начать", () => Launch(false), 452, 517, 192, 38, out startLabel);
            resume = Button(panel, "Продолжить", () => Launch(true), 668, 517, 196, 38, out _, true);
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
            PageTurn.Flip(Panel, direction);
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
                notice.text = "Нажми ещё раз: сохранение испытания будет заменено.";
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
                rowTitles[i].color = !unlocked[index] ? MenuPaper.Muted : MenuPaper.Ink;
                markers[i].enabled = index == selected;
                rowStates[i].text = completed[index] ? "Пройдено" : !unlocked[index] ? "Закрыто" : "";
                rowStates[i].color = completed[index] ? MenuPaper.Success : MenuPaper.Muted;
            }
            count.text = $"Пройдено {completed.Count(done => done)}/{definitions.Count}";
            pages.text = $"{page + 1} / {PageCount}";
            previous.interactable = page > 0;
            next.interactable = page + 1 < PageCount;
            if (definitions.Count > 0)
            {
                ChallengeDefinition definition = definitions[selected];
                int stamp = !unlocked[selected] ? 24 : completed[selected] ? 26 :
                    definition.NoHit ? 1 : definition.TimeLimitSeconds > 0 ? 6 :
                    definition.SuppressScream ? 32 : definition.NoCoinEarnings ? 2 :
                    definition.CompanionCount > 0 ? 13 : definition.ForcedModifiers != 0 ? 34 : 29;
                conditionSeal.sprite = AlbumKit.Mark(stamp);
                title.text = definition.Title;
                badge.text = completed[selected] ? "Пройдено" : continues[selected] ? "Попытка сохранена" : "";
                badge.color = completed[selected] ? MenuPaper.Success : MenuPaper.Muted;
                description.text = definition.Description;
                reward.text = !unlocked[selected] ? definition.UnlockHint
                    : !completed[selected] && !string.IsNullOrWhiteSpace(definition.RewardTitle)
                        ? "Награда: " + definition.RewardTitle : "";
                var record = ChallengeProgress.GetStats(definition.Id);
                stats.text = record.BestSeconds > 0d
                    ? $"Лучшее время: {ProfileAlbumEntries.FormatDuration(record.BestSeconds, "—")}" : "";
            }
            notice.text = string.Empty;
            bool available = definitions.Count > 0 && unlocked[selected];
            bool resumable = available && continues[selected];
            start.gameObject.SetActive(available);
            start.interactable = available;
            startLabel.text = resumable ? "Начать заново" : "Начать";
            Place((RectTransform)start.transform, resumable ? 452 : 668, 517, resumable ? 192 : 196, 38);
            MenuPaper.Button(start, startLabel, primary: !resumable);
            resume.gameObject.SetActive(resumable);
            resume.interactable = resumable;
            Wire(shown);
        }

        private void Wire(int shown)
        {
            Selectable primary = resume.interactable ? resume : start.interactable ? start : back;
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
            float x, float y, float width, float height, out Text text, bool primary = false)
        {
            RectTransform rect = Node(caption, parent);
            Place(rect, x, y, width, height);
            rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => clicked());
            text = Label(rect, caption, 17, MenuPaper.Ink, 7, 0, width - 14, height, TextAnchor.MiddleCenter);
            MenuPaper.Button(button, text, primary);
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

        private static Image Tint(Transform parent, float x, float y, float width, float height, Color color)
        {
            var rect = Node("Чернила", parent);
            Place(rect, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = AlbumKit.Art.scratch;
            image.color = color;
            image.raycastTarget = false;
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
