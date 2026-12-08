using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Challenges;
using FamilyPortrait.Saving;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // Match the existing album spreads and preserve the authored cover-button animation.
    internal sealed class DailyRunMenuView
    {
        private const float Width = 1000f, Height = 622f;
        private const int Rows = 6;
        private static readonly Color32 Ink = new(62, 33, 25, 255);
        private static readonly Color32 Faded = new(104, 77, 65, 255);
        private static readonly Color32 Rust = new(133, 57, 43, 255);
        private static readonly Color32 Moss = new(60, 85, 65, 255);
        private static readonly Color32 RuleInk = new(133, 72, 49, 145);

        private readonly Font font;
        private readonly Button todayTab, archiveTab, back, primary, practice, earlier, later;
        private readonly Button[] rows = new Button[Rows];
        private readonly Text[] rowTitle = new Text[Rows], rowStatus = new Text[Rows];
        private readonly Text countdown, dateHeading, stageLabel, statusLabel, conditions, result, totals,
            primaryLabel, notice, pageLabel, archiveHint;
        private readonly RectTransform archiveControls, todayNotes;
        private readonly Dictionary<string, string> itemNames = new(StringComparer.Ordinal);
        private readonly Func<DailyRunRecipe, DailyMenuAction, bool> launch;
        private DailyRunEntry[] entries = Array.Empty<DailyRunEntry>();
        private DailyRunRecipe today, shownRecipe;
        private DailyMenuAction primaryAction;
        private bool showingArchive, clockBehind;
        private float refreshAt;
        private int page, selected;
        private string error;

        internal GameObject Panel { get; }
        internal Selectable First => showingArchive ? archiveTab : todayTab;

        internal static DailyRunMenuView Create(Transform canvas, GameObject home, GameObject credits,
            Button first, Action open, Action close, Func<DailyRunRecipe, DailyMenuAction, bool> launch)
        {
            if (first == null)
                return null;
            var group = first.transform.parent;
            var animation = home.GetComponent<MenuPanel>();
            Vector2 Rest(RectTransform rect) => animation != null ? animation.RestPosition(rect) : rect.anchoredPosition;
            var buttons = group.GetComponentsInChildren<Button>(true)
                .Where(button => button.transform.parent == group)
                .OrderByDescending(button => Rest((RectTransform)button.transform).y).ToList();
            int insertAfter = buttons.FindIndex(button => button.name == "Challenges menu button");
            if (insertAfter < 0)
                insertAfter = buttons.IndexOf(first);
            if (insertAfter < 0)
                return null;

            Vector2 origin = Rest((RectTransform)first.transform);
            Button entry = UnityEngine.Object.Instantiate(first, group, false);
            entry.name = "Daily run menu button";
            Text label = entry.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = "Ежедневный забег";
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = Mathf.Min(18, label.fontSize);
                label.resizeTextMaxSize = label.fontSize;
            }
            entry.onClick = new Button.ButtonClickedEvent();
            entry.onClick.AddListener(() => open());
            entry.transform.SetSiblingIndex(buttons[insertAfter].transform.GetSiblingIndex() + 1);
            buttons.Insert(insertAfter + 1, entry);
            for (int i = 0; i < buttons.Count; i++)
            {
                var rect = (RectTransform)buttons[i].transform;
                var rest = new Vector2(buttons[i] == entry ? origin.x : Rest(rect).x, origin.y - i * 41f);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 37f);
                if (animation == null)
                    rect.anchoredPosition = rest;
                else
                    animation.PlaceRow(rect, rest,
                        before: i + 1 < buttons.Count ? (RectTransform)buttons[i + 1].transform : null);
            }

            Sprite paper = credits.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(candidate => candidate.name.EndsWith("paper", StringComparison.OrdinalIgnoreCase))?.sprite;
            return new DailyRunMenuView(canvas, label != null ? label.font : null, paper, close, launch);
        }

        private DailyRunMenuView(Transform canvas, Font titleFont, Sprite paper,
            Action close, Func<DailyRunRecipe, DailyMenuAction, bool> launch)
        {
            this.launch = launch;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform panel = Node("Daily run panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            var sheet = panel.gameObject.AddComponent<Image>();
            sheet.sprite = paper;
            sheet.color = paper != null ? Color.white : new Color32(214, 188, 152, 255);
            Tint(panel, 0, 0, Width, Height, new Color32(223, 201, 168, 218));
            var title = Label(panel, "Ежедневный забег", 40, Ink, 29, 11, 610, 56);
            title.font = titleFont != null ? titleFont : font;
            countdown = Label(panel, "", 17, Faded, 647, 20, 324, 37, TextAnchor.MiddleRight);
            Tint(panel, 29, 73, 942, 2, RuleInk);
            todayTab = MakeButton(panel, "Сегодня", () => ShowTab(false), 29, 84, 150, 38, out _);
            archiveTab = MakeButton(panel, "Архив", () => ShowTab(true), 189, 84, 150, 38, out _);
            Tint(panel, 375, 141, 1, 396, RuleInk);

            todayNotes = Node("Сводка ежедневных забегов", panel);
            Place(todayNotes, 29, 140, 320, 392);
            Label(todayNotes, "Личные рекорды", 25, Ink, 0, 0, 320, 42).fontStyle = FontStyle.Bold;
            totals = Label(todayNotes, "", 19, Faded, 0, 53, 320, 149, TextAnchor.UpperLeft);
            Tint(todayNotes, 0, 218, 312, 1, RuleInk);
            Label(todayNotes, "Зачётная попытка одна. Повтор не меняет счёт и серию побед.",
                18, Rust, 0, 236, 312, 64, TextAnchor.UpperLeft);
            Label(todayNotes, "Новый забег открывается в 00:00 UTC. Начатый можно закончить позже.",
                16, Faded, 0, 308, 312, 62, TextAnchor.UpperLeft);

            archiveControls = Node("Календарь ежедневных забегов", panel);
            Place(archiveControls, 29, 140, 320, 393);
            for (int i = 0; i < Rows; i++)
            {
                int slot = i;
                rows[i] = MakeButton(archiveControls, "", () => SelectDate(slot), 0, i * 50, 320, 45, out rowTitle[i]);
                rows[i].name = "Daily archive date " + (i + 1);
                Place(rowTitle[i].rectTransform, 12, 3, 296, 23);
                rowTitle[i].alignment = TextAnchor.MiddleLeft;
                rowStatus[i] = Label(rows[i].transform, "", 13, Faded, 12, 25, 296, 16);
            }
            earlier = MakeButton(archiveControls, "‹", () => Turn(1), 0, 307, 43, 36, out _);
            later = MakeButton(archiveControls, "›", () => Turn(-1), 277, 307, 43, 36, out _);
            pageLabel = Label(archiveControls, "", 15, Faded, 52, 307, 216, 36, TextAnchor.MiddleCenter);
            archiveHint = Label(archiveControls, "", 14, Faded, 0, 350, 319, 38, TextAnchor.UpperLeft);

            dateHeading = Label(panel, "", 34, Ink, 402, 140, 557, 52);
            dateHeading.fontStyle = FontStyle.Bold;
            stageLabel = Label(panel, "", 17, Rust, 402, 196, 558, 27);
            statusLabel = Label(panel, "", 17, Faded, 402, 230, 558, 29);
            statusLabel.fontStyle = FontStyle.Bold;
            Tint(panel, 402, 266, 555, 1, RuleInk);
            conditions = Label(panel, "", 19, Ink, 402, 281, 558, 133, TextAnchor.UpperLeft);
            result = Label(panel, "", 18, Faded, 402, 424, 558, 86, TextAnchor.UpperLeft);
            notice = Label(panel, "", 16, Rust, 402, 518, 558, 36);
            back = MakeButton(panel, "Назад", close, 29, 560, 144, 43, out _);
            primary = MakeButton(panel, "Начать", StartPrimary, 402, 560, 239, 43, out primaryLabel);
            practice = MakeButton(panel, "Играть вне зачёта", StartPractice, 655, 560, 302, 43, out _);
            Panel.SetActive(false);
        }

        internal void Refresh()
        {
            showingArchive = false;
            page = selected = 0;
            error = null;
            itemNames.Clear();
            foreach (var item in ProfileAlbumEntries.Items())
                if (item.Discovery == null && !string.IsNullOrEmpty(item.Title))
                    itemNames[item.Id] = item.Title;
            SetToday(DailyRunLaunch.Today);
            Draw();
            UpdateClock(DateTime.UtcNow);
        }

        internal void Tick()
        {
            if (!Panel.activeInHierarchy)
                return;
            if (Time.unscaledTime >= refreshAt)
            {
                DateTime utc = DateTime.UtcNow;
                DailyRunRecipe current = DailyRunLaunch.Today;
                bool behind = DailyRunLaunch.ClockBehind;
                if (current?.day != today?.day || behind != clockBehind)
                {
                    error = null;
                    SetToday(current);
                    Draw();
                }
                UpdateClock(utc);
            }
            if (!showingArchive)
                return;
            GameObject focus = EventSystem.current?.currentSelectedGameObject;
            for (int i = 0; i < Rows; i++)
                if (i != selected && rows[i].gameObject == focus)
                    SelectDate(i);
        }

        private void SetToday(DailyRunRecipe recipe)
        {
            today = recipe;
            clockBehind = DailyRunLaunch.ClockBehind;
            entries = ProfileProgress.DailyRuns.Entries;
        }

        private void UpdateClock(DateTime utc)
        {
            refreshAt = Time.unscaledTime + .25f;
            int seconds = DailyRunRules.SecondsToReset(utc);
            string caption = clockBehind ? "Часы отстают · зачёт недоступен" :
                $"Смена через {seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}  UTC";
            if (countdown.text != caption)
                countdown.text = caption;
        }

        private int PageCount => Math.Max(1, (entries.Length + Rows - 1) / Rows);
        private int ShownRows => Math.Max(0, Math.Min(Rows, entries.Length - page * Rows));

        private void ShowTab(bool archive)
        {
            if (showingArchive == archive)
                return;
            showingArchive = archive;
            error = null;
            Draw();
        }

        private void SelectDate(int slot)
        {
            if (slot < 0 || slot >= ShownRows)
                return;
            selected = slot;
            error = null;
            Draw();
        }

        private void Turn(int direction)
        {
            int target = Mathf.Clamp(page + direction, 0, PageCount - 1);
            if (page == target)
                return;
            page = target;
            selected = 0;
            error = null;
            Draw();
            if (ShownRows > 0)
                EventSystem.current?.SetSelectedGameObject(rows[0].gameObject);
        }

        private void StartPrimary() => TryStart(primaryAction);
        private void StartPractice() => TryStart(DailyMenuAction.Practice);

        private void TryStart(DailyMenuAction action)
        {
            if (shownRecipe == null || !(action == DailyMenuAction.Practice ? practice : primary).interactable)
                return;
            if (launch(shownRecipe, action))
                return;
            error = "Не удалось открыть забег. Возможно, сменился день или сохранение недоступно.";
            SetToday(DailyRunLaunch.Today);
            Draw();
        }

        private void Draw()
        {
            todayNotes.gameObject.SetActive(!showingArchive);
            archiveControls.gameObject.SetActive(showingArchive);
            todayTab.GetComponentInChildren<Text>(true).fontStyle = showingArchive ? FontStyle.Normal : FontStyle.Bold;
            archiveTab.GetComponentInChildren<Text>(true).fontStyle = showingArchive ? FontStyle.Bold : FontStyle.Normal;
            DailyRunStats stats = ProfileProgress.DailyRuns.Stats;
            totals.text = $"Попытки: {stats.Attempts}    Победы: {stats.Wins}    Поражения: {stats.Losses}\n"
                + $"Серия: {stats.CurrentStreak}    Лучшая: {stats.BestStreak}\n"
                + $"Рекорд очков: {(stats.Completed > 0 ? stats.BestScore.ToString() : "нет")}\n"
                + $"Лучшая победа: {ProfileAlbumEntries.FormatDuration(stats.BestSeconds, "нет")}\n"
                + $"Время в зачёте: {ProfileAlbumEntries.FormatDuration(stats.TotalSeconds)}";

            page = Mathf.Clamp(page, 0, PageCount - 1);
            int visible = ShownRows;
            selected = Mathf.Clamp(selected, 0, Math.Max(0, visible - 1));
            if (showingArchive)
            {
                for (int i = 0; i < Rows; i++)
                {
                    rows[i].gameObject.SetActive(i < visible);
                    if (i >= visible)
                        continue;
                    DailyRunEntry entry = entries[page * Rows + i];
                    rowTitle[i].text = DateText(entry.recipe);
                    rowTitle[i].fontStyle = i == selected ? FontStyle.Bold : FontStyle.Normal;
                    rowStatus[i].text = FormatStatus(entry);
                    rowStatus[i].color = entry.report?.outcome == RunOutcome.Victory ? Moss : Faded;
                }
                pageLabel.text = $"Лист {page + 1} / {PageCount}";
                earlier.interactable = page + 1 < PageCount;
                later.interactable = page > 0;
                archiveHint.text = visible == 0 ? "Зачётных записей пока нет." :
                    "Здесь только зачётные попытки, даже незавершённые.";
            }

            DailyRunEntry chosen = showingArchive
                ? (visible > 0 ? entries[page * Rows + selected] : null)
                : (today != null ? ProfileProgress.DailyRuns.Find(today.day) : null);
            shownRecipe = chosen?.recipe ?? (showingArchive ? null : today);
            bool compatible = shownRecipe != null && shownRecipe.IsCompatible(Application.version);
            bool continuation = compatible && DailyRunLaunch.CanContinue(shownRecipe);
            bool fresh = compatible && !showingArchive && DailyRunLaunch.HasUnstartedAttempt(shownRecipe);
            primaryAction = continuation ? DailyMenuAction.Resume : DailyMenuAction.Start;
            primaryLabel.text = continuation ? "Продолжить" : "Начать зачётный";
            primary.interactable = continuation || fresh;
            practice.interactable = compatible && DailyRunLaunch.CanPractice(shownRecipe);
            dateHeading.text = shownRecipe == null ? "Архив пуст" : DateText(shownRecipe);
            stageLabel.text = shownRecipe == null ? string.Empty :
                $"CHILDHOOD I   ·   Сид {shownRecipe.seed}   ·   v{shownRecipe.gameVersion}";
            statusLabel.text = shownRecipe == null ? "" : continuation ? "Есть сохранение" : fresh ? "Одна зачётная попытка" :
                chosen != null ? FormatStatus(chosen, false) : "Зачётная попытка недоступна";
            statusLabel.color = chosen?.report?.outcome == RunOutcome.Victory ? Moss : Rust;
            conditions.text = shownRecipe == null ? "" : FormatConditions(shownRecipe);
            result.text = chosen?.report != null ? FormatResult(chosen, compatible) : shownRecipe == null
                ? "После первой зачётной попытки здесь появятся условия и результат дня."
                : "Очки за босса, комнаты, врагов, секреты и испытания.\nУрон и время снижают результат.";
            notice.text = error ?? (shownRecipe != null && !compatible ? "Запись из другой версии. Доступен только результат." :
                shownRecipe != null && !DailyRunLaunch.RankedAvailable ? "В этой сессии доступен только забег вне зачёта." :
                chosen != null && chosen.report == null && !continuation && !fresh
                    ? "Сохранение попытки недоступно." : string.Empty);
            Wire(showingArchive ? visible : 0);
        }

        private static string DateText(DailyRunRecipe recipe) =>
            FormattableString.Invariant($"{DailyRunRules.Date(recipe.day):dd.MM.yyyy}  UTC");

        private static string FormatStatus(DailyRunEntry entry, bool score = true)
        {
            if (entry.report == null)
                return entry.checkpointSeen ? "Начат" : "Попытка выделена";
            string caption = entry.report.outcome switch
            {
                RunOutcome.Victory => "Победа",
                RunOutcome.Defeat => "Поражение",
                RunOutcome.Abandoned => "Прерван",
                _ => "Начат"
            };
            return score && entry.report.outcome is (RunOutcome.Victory or RunOutcome.Defeat)
                ? $"{caption}  ·  {entry.report.dailyScore} очков" : caption;
        }

        private string FormatConditions(DailyRunRecipe recipe)
        {
            if (!recipe.IsValid())
                return "Стартовые условия этой версии больше недоступны.";
            string itemLabels = string.Join(", ", recipe.ItemIds.Select(ItemName));
            FloorModifier flags = ChallengeDefinition.DailyModifiers(recipe);
            string modifiers = string.Join(", ", FloorModifierRules.Definitions.Where(m => (flags & m.Id) != 0).Select(m => m.Title));
            return $"Предметы: {itemLabels}\nАктивный: {ItemName(recipe.ActiveItemId)}\n" +
                $"До бонусов предметов: {recipe.MaximumHealth:0.##} ОЗ · урон ×{recipe.DamageMultiplier:0.##} " +
                $"· атака ×{recipe.FireRateMultiplier:0.##}\nМонеты: {recipe.StartingCoins}   ·   {modifiers}";
        }

        private string ItemName(string id) =>
            !string.IsNullOrEmpty(id) && itemNames.TryGetValue(id, out string name) ? name : id ?? "нет";

        private static string FormatResult(DailyRunEntry entry, bool compatible)
        {
            RunReport report = entry.report;
            if (report.outcome is not (RunOutcome.Victory or RunOutcome.Defeat))
                return "Попытка не завершена. Результат не засчитан.";
            string totals = $"{entry.report.dailyScore} очков   ·   {ProfileAlbumEntries.FormatDuration(report.seconds)}";
            if (!compatible)
                return totals;
            var parts = DailyRunRules.ScoreBreakdown(report);
            return $"{totals}\nБосс +{parts.Boss} · Комнаты +{parts.Rooms} · Враги +{parts.Enemies}" +
                $"\nСекреты +{parts.Secrets} · Испытания +{parts.Trials} · Урон −{parts.DamagePenalty} · Время −{parts.TimePenalty}";
        }

        private void Wire(int visible)
        {
            Selectable right = primary.interactable ? primary : practice.interactable ? practice : back;
            Selectable selectedRow = visible > 0 ? rows[selected] : null;
            Selectable low = earlier.isActiveAndEnabled && earlier.interactable ? earlier :
                later.isActiveAndEnabled && later.interactable ? later : back;
            Link(todayTab, down: selectedRow ?? right, right: archiveTab);
            Link(archiveTab, down: selectedRow ?? right, left: todayTab, right: right);
            for (int i = 0; i < visible; i++)
                Link(rows[i], up: i == 0 ? archiveTab : rows[i - 1],
                    down: i + 1 < visible ? rows[i + 1] : low, right: right);
            Link(earlier, up: selectedRow, down: back, right: later.interactable ? later : right);
            Link(later, up: selectedRow, down: back, left: earlier.interactable ? earlier : back, right: right);
            Link(back, up: low != back ? low : selectedRow ?? First, right: right == back ? null : right);
            Link(primary, up: selectedRow ?? First, left: back, right: practice.interactable ? practice : null);
            Link(practice, up: selectedRow ?? First, left: primary.interactable ? primary : back);
        }

        private static void Link(Selectable item, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private Button MakeButton(Transform parent, string caption, Action clicked,
            float x, float y, float width, float height, out Text text)
        {
            RectTransform rect = Node(caption, parent);
            Place(rect, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color32(164, 125, 97, 255);
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color32(235, 216, 192, 230);
            colors.highlightedColor = new Color32(255, 229, 193, 255);
            colors.selectedColor = new Color32(255, 227, 181, 255);
            colors.pressedColor = new Color32(189, 131, 98, 255);
            colors.disabledColor = new Color32(164, 157, 145, 180);
            button.colors = colors;
            button.targetGraphic = image;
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
            var tint = rect.gameObject.AddComponent<Image>();
            tint.color = color;
            tint.raycastTarget = false;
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

    internal enum DailyMenuAction { Start, Resume, Practice }
}
