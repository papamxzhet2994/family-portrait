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
    internal sealed class DailyRunMenuView
    {
        private const float Width = 1000f, Height = 622f;
        private const int Rows = 6;

        private readonly Font font;
        private readonly Image calendar, pen, slip;
        private readonly Button todayTab, archiveTab, back, primary, practice, details, earlier, later;
        private readonly Button[] rows = new Button[Rows];
        private readonly Text[] rowTitle = new Text[Rows], rowStatus = new Text[Rows];
        private readonly Text todayLabel, archiveLabel, countdown, dateHeading, statusLabel, conditions, summary,
            detailsLabel, detailsBody, primaryLabel, notice, pageLabel, archiveHint;
        private readonly RectTransform archiveControls;
        private readonly Dictionary<string, string> itemNames = new(StringComparer.Ordinal);
        private readonly Func<DailyRunRecipe, DailyMenuAction, bool> launch;
        private DailyRunEntry[] entries = Array.Empty<DailyRunEntry>();
        private DailyRunRecipe today, shownRecipe;
        private DailyMenuAction primaryAction;
        private bool showingArchive, detailsOpen, clockBehind;
        private float refreshAt;
        private int page, selected;
        private string error;

        internal GameObject Panel { get; }
        internal Selectable First => showingArchive ? archiveTab : todayTab;

        internal static DailyRunMenuView Create(Transform canvas, Font titleFont, Sprite paper,
            Action close, Func<DailyRunRecipe, DailyMenuAction, bool> launch) =>
            new(canvas, titleFont, paper, close, launch);

        private DailyRunMenuView(Transform canvas, Font titleFont, Sprite paper,
            Action close, Func<DailyRunRecipe, DailyMenuAction, bool> launch)
        {
            this.launch = launch;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform panel = Node("Daily run panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            MenuPaper.Surface(panel, paper);
            MenuPaper.Title(Label(panel, "Ежедневный забег", 40, MenuPaper.Ink, 36, 15, 610, 56), titleFont);
            countdown = Label(panel, "", 17, MenuPaper.Muted, 647, 22, 317, 37, TextAnchor.MiddleRight);
            Tint(panel, 36, 77, 928, 1, MenuPaper.Rule);
            todayTab = MakeButton(panel, "Сегодня", () => ShowTab(false), 36, 92, 130, 38, out todayLabel);
            archiveTab = MakeButton(panel, "Архив", () => ShowTab(true), 174, 92, 130, 38, out archiveLabel);

            archiveControls = Node("Календарь ежедневных забегов", panel);
            Place(archiveControls, 36, 150, 308, 393);
            Tint(archiveControls, 322, 6, 1, 354, MenuPaper.Rule);
            for (int i = 0; i < Rows; i++)
            {
                int slot = i;
                rows[i] = MakeButton(archiveControls, "", () => SelectDate(slot), 0, i * 49, 308, 43, out rowTitle[i]);
                rows[i].name = "Daily archive date " + (i + 1);
                Place(rowTitle[i].rectTransform, 12, 3, 284, 23);
                rowTitle[i].alignment = TextAnchor.MiddleLeft;
                rowStatus[i] = Label(rows[i].transform, "", 14, MenuPaper.Muted, 12, 25, 284, 16);
            }
            earlier = MakeButton(archiveControls, "‹", () => Turn(1), 0, 300, 43, 36, out _);
            later = MakeButton(archiveControls, "›", () => Turn(-1), 265, 300, 43, 36, out _);
            pageLabel = Label(archiveControls, "", 15, MenuPaper.Muted, 52, 300, 204, 36, TextAnchor.MiddleCenter);
            archiveHint = Label(archiveControls, "", 16, MenuPaper.Muted, 0, 350, 308, 38, TextAnchor.UpperLeft);

            slip = AlbumKit.Scrap(panel, "Today’s note", 0, -22, 748, 397, 1.1f);
            calendar = AlbumKit.Paste(panel, "Calendar", AlbumKit.Mark(28), -364, 111, 121, 121, 10);
            pen = AlbumKit.Paste(panel, "Fountain pen", AlbumKit.Mark(36), 384, -74, 158, 158, -5);
            dateHeading = Label(panel, "", 36, MenuPaper.Ink, 0, 0, 0, 0);
            dateHeading.font = AlbumKit.Art.hand;
            statusLabel = Label(panel, "", 18, MenuPaper.Accent, 0, 0, 0, 0);
            conditions = Label(panel, "", 21, MenuPaper.Ink, 0, 0, 0, 0, TextAnchor.UpperLeft);
            summary = Label(panel, "", 17, MenuPaper.Muted, 0, 0, 0, 0, TextAnchor.UpperLeft);
            detailsBody = Label(panel, "", 16, MenuPaper.Muted, 0, 0, 0, 0, TextAnchor.UpperLeft);
            notice = Label(panel, "", 15, MenuPaper.Accent, 0, 0, 0, 0, TextAnchor.UpperLeft);

            Tint(panel, 36, 550, 928, 1, MenuPaper.Rule);
            back = MakeButton(panel, "Назад", close, 36, 562, 132, 43, out _);
            details = MakeButton(panel, "Подробнее", ToggleDetails, 177, 562, 148, 43, out detailsLabel);
            primary = MakeButton(panel, "Начать", StartPrimary, 522, 562, 198, 43, out primaryLabel, true);
            practice = MakeButton(panel, "Вне зачёта", StartPractice, 731, 562, 233, 43, out _);
            Panel.SetActive(false);
        }

        internal void Refresh()
        {
            showingArchive = detailsOpen = false;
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
            PageTurn.Flip(Panel, archive ? 1 : -1);
            showingArchive = archive;
            detailsOpen = false;
            error = null;
            Draw();
        }

        private void ToggleDetails()
        {
            if (shownRecipe == null)
                return;
            detailsOpen = !detailsOpen;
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
            PageTurn.Flip(Panel, direction);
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
            archiveControls.gameObject.SetActive(showingArchive);
            slip.enabled = calendar.enabled = pen.enabled = !showingArchive;
            MenuPaper.Button(todayTab, todayLabel, !showingArchive);
            MenuPaper.Button(archiveTab, archiveLabel, showingArchive);
            todayLabel.fontStyle = showingArchive ? FontStyle.Normal : FontStyle.Bold;
            archiveLabel.fontStyle = showingArchive ? FontStyle.Bold : FontStyle.Normal;
            DailyRunStats stats = ProfileProgress.DailyRuns.Stats;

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
                    rowStatus[i].color = entry.report?.outcome == RunOutcome.Victory ? MenuPaper.Success : MenuPaper.Muted;
                }
                pageLabel.text = $"Лист {page + 1} / {PageCount}";
                earlier.interactable = page + 1 < PageCount;
                later.interactable = page > 0;
                archiveHint.text = visible == 0 ? "Зачётных записей пока нет." : string.Empty;
            }

            DailyRunEntry chosen = showingArchive
                ? (visible > 0 ? entries[page * Rows + selected] : null)
                : (today != null ? ProfileProgress.DailyRuns.Find(today.day) : null);
            shownRecipe = chosen?.recipe ?? (showingArchive ? null : today);
            bool compatible = shownRecipe != null && shownRecipe.IsCompatible(Application.version);
            bool continuation = compatible && DailyRunLaunch.CanContinue(shownRecipe);
            bool fresh = compatible && !showingArchive && DailyRunLaunch.HasUnstartedAttempt(shownRecipe);
            primaryAction = continuation ? DailyMenuAction.Resume : DailyMenuAction.Start;
            primaryLabel.text = continuation ? "Продолжить" : "Начать забег";
            bool hasPrimary = continuation || fresh;
            bool hasPractice = compatible && DailyRunLaunch.CanPractice(shownRecipe);
            primary.interactable = hasPrimary;
            primary.gameObject.SetActive(hasPrimary);
            practice.interactable = hasPractice;
            practice.gameObject.SetActive(hasPractice);
            details.interactable = shownRecipe != null;
            details.gameObject.SetActive(details.interactable);
            detailsLabel.text = detailsOpen ? "Свернуть" : "Подробнее";
            dateHeading.text = shownRecipe == null ? "Архив пуст" : DateText(shownRecipe);
            statusLabel.text = shownRecipe == null || continuation ? "" : fresh ? "Одна зачётная попытка" :
                chosen != null ? FormatStatus(chosen, false) : "";
            statusLabel.color = chosen?.report?.outcome == RunOutcome.Victory ? MenuPaper.Success : MenuPaper.Accent;
            conditions.text = shownRecipe == null ? "" : FormatConditions(shownRecipe);
            summary.text = chosen?.report != null && chosen.report.outcome is (RunOutcome.Victory or RunOutcome.Defeat)
                ? $"{chosen.report.dailyScore} очков" : string.Empty;
            if (!showingArchive)
            {
                string statsLine = $"Личный рекорд: {(stats.Completed > 0 ? $"{stats.BestScore} очков" : "нет")}  ·  Серия: {stats.CurrentStreak}";
                summary.text = string.IsNullOrEmpty(summary.text) ? statsLine : $"{summary.text}   /   {statsLine}";
            }
            detailsBody.text = detailsOpen && shownRecipe != null ? FormatDetails(shownRecipe, stats, chosen, compatible) : "";
            notice.text = error ?? (shownRecipe != null && !compatible ? "Запись из другой версии. Доступен только результат." :
                shownRecipe != null && !DailyRunLaunch.RankedAvailable ? "В этой сессии доступен только забег вне зачёта." :
                chosen != null && chosen.report == null && !continuation && !fresh
                    ? "Сохранение попытки недоступно." : string.Empty);
            LayoutBrief();
            Wire(showingArchive ? visible : 0);
        }

        private void LayoutBrief()
        {
            // Today reads as one short column; the archive uses the same content beside the list.
            float x = showingArchive ? 388f : 208f, width = showingArchive ? 576f : 583f;
            Place(dateHeading.rectTransform, x, 153, width, 54);
            Place(statusLabel.rectTransform, x, 213, width, 29);
            Place(conditions.rectTransform, x, 258, width, 100);
            Place(summary.rectTransform, x, 363, width, 36);
            Place(detailsBody.rectTransform, x, 399, width, 115);
            Place(notice.rectTransform, x, 519, width, 28);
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
            return $"{itemLabels}\nАктивный предмет: {ItemName(recipe.ActiveItemId)}\nМодификатор: {modifiers}";
        }

        private string FormatDetails(DailyRunRecipe recipe, DailyRunStats stats, DailyRunEntry entry, bool compatible)
        {
            string identity = $"CHILDHOOD I  ·  Сид {recipe.seed}  ·  v{recipe.gameVersion}";
            if (recipe.IsValid())
                identity += $"\n{recipe.MaximumHealth:0.##} ОЗ · урон ×{recipe.DamageMultiplier:0.##} · атака ×{recipe.FireRateMultiplier:0.##}" +
                    $" · монеты: {recipe.StartingCoins} (до бонусов предметов)";
            if (entry?.report != null)
                identity += "\n" + FormatResult(entry, compatible);
            if (!showingArchive)
                identity += $"\nПопытки: {stats.Attempts} · Победы: {stats.Wins} · Поражения: {stats.Losses} · Лучшая серия: {stats.BestStreak}" +
                    $"\nЛучшая победа: {ProfileAlbumEntries.FormatDuration(stats.BestSeconds, "нет")} · Время в зачёте: {ProfileAlbumEntries.FormatDuration(stats.TotalSeconds)}";
            if (entry?.report == null && !showingArchive)
                identity += "\nОчки за босса, комнаты, врагов, секреты и испытания. Урон и время снижают результат.";
            return identity;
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
            Selectable play = primary.interactable ? primary : practice.interactable ? practice : null;
            Selectable info = details.interactable ? details : null;
            Selectable right = play ?? info ?? back;
            Selectable selectedRow = visible > 0 ? rows[selected] : null;
            Selectable low = showingArchive && earlier.interactable ? earlier :
                showingArchive && later.interactable ? later : back;
            Link(todayTab, down: selectedRow ?? right, right: archiveTab);
            Link(archiveTab, down: selectedRow ?? right, left: todayTab, right: right);
            for (int i = 0; i < visible; i++)
                Link(rows[i], up: i == 0 ? archiveTab : rows[i - 1],
                    down: i + 1 < visible ? rows[i + 1] : low, right: right);
            Link(earlier, up: selectedRow, down: back, right: later.interactable ? later : right);
            Link(later, up: selectedRow, down: back, left: earlier.interactable ? earlier : back, right: right);
            Link(back, up: low != back ? low : selectedRow ?? First, right: info ?? play);
            Link(details, up: selectedRow ?? First, left: back, right: play);
            Link(primary, up: selectedRow ?? First, left: info ?? back, right: practice.interactable ? practice : null);
            Link(practice, up: selectedRow ?? First, left: primary.interactable ? primary : info ?? back);
        }

        private static void Link(Selectable item, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private Button MakeButton(Transform parent, string caption, Action clicked,
            float x, float y, float width, float height, out Text text, bool emphasized = false)
        {
            RectTransform rect = Node(caption, parent);
            Place(rect, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => clicked());
            text = Label(rect, caption, 17, MenuPaper.Ink, 7, 0, width - 14, height, TextAnchor.MiddleCenter);
            MenuPaper.Button(button, text, emphasized);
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
            tint.sprite = AlbumKit.Art.scratch;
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
