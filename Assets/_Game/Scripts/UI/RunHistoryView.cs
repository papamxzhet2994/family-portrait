using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Challenges;
using FamilyPortrait.Childhood;
using FamilyPortrait.Characters;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // One album spread: chronological list on the left, currently selected run on the right.
    internal sealed class RunHistoryView
    {
        private const float Width = 1000f, Height = 622f;
        private const int Rows = 6, ItemsPerPage = 9;
        private static readonly string[] Modes = { "Все режимы", "Обычная", "Высокая", "Испытания" };
        private static readonly Color32 Ink = MenuPaper.Ink, Muted = MenuPaper.Muted,
            Accent = MenuPaper.Accent, Success = MenuPaper.Success;

        private readonly Font font;
        private readonly Button[] tabs = new Button[2], rows = new Button[Rows];
        private readonly Text[] tabLabels = new Text[2], rowLabels = new Text[Rows], rowMeta = new Text[Rows];
        private readonly Image[] markers = new Image[Rows];
        private readonly Button back, previous, next, details, replay, filter, recordDetails;
        private readonly Text pages, heading, body, footnote, detailsLabel, empty, normalTotals, hardTotals, challengeTotals,
            completion, filterLabel, recordDetailsLabel;
        private readonly GameObject pageSpread, totalsSpread;
        private readonly RectTransform portraitCard;
        private readonly RawImage portrait;
        private readonly Text portraitLegend;
        private readonly Image[] swatchColors = new Image[4];
        private readonly Text[] swatchNames = new Text[4];
        private readonly AdamDossierPreview dossier = new();
        private string portraitId;
        private readonly Func<RunReport, bool> startReplay;
        private readonly Dictionary<string, ProfileAlbumEntries.Entry> items = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> enemies = new(StringComparer.Ordinal);
        private RunReport[] list = Array.Empty<RunReport>();
        private int section, mode, page, chosen, detailPage;
        private bool expandedRecords;
        private string describedId, error;

        internal GameObject Panel { get; }
        internal Selectable First => tabs[section];

        internal static RunHistoryView Create(Transform canvas, Font titleFont, Sprite paper,
            Action close, Func<RunReport, bool> launch) => new(canvas, titleFont, paper, close, launch);

        private RunHistoryView(Transform canvas, Font titleFont, Sprite paper, Action close, Func<RunReport, bool> startReplay)
        {
            this.startReplay = startReplay;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform panel = Node("Run history panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            MenuPaper.Surface(panel, paper);
            MenuPaper.Title(Label(panel, "История", 36, Ink, 36, 16, 610, 56), titleFont);
            Tint(panel, 36, 76, 928, 1, MenuPaper.Rule);
            tabs[0] = MakeButton(panel, "Забеги", () => ShowSection(0), 36, 85, 140, 37, out tabLabels[0]);
            tabs[1] = MakeButton(panel, "Рекорды", () => ShowSection(1), 187, 85, 140, 37, out tabLabels[1]);
            RectTransform spread = Node("История / лист забега", panel);
            Place(spread, 0, 0, Width, Height);
            pageSpread = spread.gameObject;
            AlbumKit.Scrap(spread, "Journal", 201, -31, 567, 430, -.8f);
            AlbumKit.Paste(panel, "Roll of film", AlbumKit.Mark(30), 383, 254, 104, 85, 7);
            filter = MakeButton(spread, Modes[0], CycleMode, 36, 138, 355, 34, out filterLabel);
            filterLabel.alignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < Rows; i++)
            {
                int slot = i;
                rows[i] = MakeButton(spread, "", () => SelectSlot(slot), 36, 182 + i * 49, 355, 43, out rowLabels[i]);
                rows[i].name = "Запись забега " + (i + 1);
                Place(rowLabels[i].rectTransform, 13, 1, 326, 24);
                rowLabels[i].alignment = TextAnchor.MiddleLeft;
                rowMeta[i] = Label(rows[i].transform, "", 13, Muted, 13, 23, 326, 18);
                markers[i] = Tint(rows[i].transform, 0, 3, 3, 37, Accent);
                markers[i].enabled = false;
            }
            previous = MakeButton(spread, "‹", () => Turn(-1), 36, 488, 43, 36, out _);
            next = MakeButton(spread, "›", () => Turn(1), 348, 488, 43, 36, out _);
            pages = Label(spread, "", 14, Muted, 84, 488, 258, 36, TextAnchor.MiddleCenter);
            heading = Label(spread, "", 28, Ink, 450, 149, 514, 45);
            heading.font = AlbumKit.Art.hand;
            body = Label(spread, "", 18, Ink, 450, 211, 514, 292, TextAnchor.UpperLeft);
            portraitCard = Node("Портрет сборки Адама", spread);
            Place(portraitCard, 736, 211, 228, 200);
            Tint(portraitCard, 0, 0, 228, 200, MenuPaper.Rule);
            var inset = Node("Отпечаток", portraitCard);
            Place(inset, 7, 7, 214, 154);
            portrait = inset.gameObject.AddComponent<RawImage>();
            portrait.raycastTarget = false;
            portraitLegend = Label(portraitCard, "", 14, Muted, 9, 164, 210, 26, TextAnchor.MiddleCenter);
            for (int i = 0; i < swatchColors.Length; i++)
            {
                RectTransform box = Node("Образец мутации", portraitCard);
                Place(box, 11, 12 + i * 36, 27, 24);
                swatchColors[i] = box.gameObject.AddComponent<Image>();
                swatchColors[i].sprite = AlbumKit.Art.brush;
                swatchColors[i].raycastTarget = false;
                swatchNames[i] = Label(portraitCard, "", 13, Ink, 46, 12 + i * 36, 169, 24);
            }
            portraitCard.gameObject.SetActive(false);
            footnote = Label(spread, "", 14, Muted, 450, 516, 514, 35);
            details = MakeButton(spread, "Подробнее", NextDetail, 450, 562, 196, 41, out detailsLabel);
            replay = MakeButton(spread, "Повторить сид", Replay, 700, 562, 264, 41, out _, true);
            empty = Label(spread, "Здесь пока пусто", 34, Muted, 477, 378, 430, 59, TextAnchor.MiddleCenter);
            empty.font = AlbumKit.Art.hand;
            AlbumKit.Paste(empty.transform, "Empty album", AlbumKit.Mark(25), 0, 130, 186, 186, 9);

            RectTransform totals = Node("История / итоги", panel);
            Place(totals, 0, 0, Width, Height);
            totalsSpread = totals.gameObject;
            Tint(totals, 343, 153, 1, 355, MenuPaper.Rule);
            Tint(totals, 661, 153, 1, 355, MenuPaper.Rule);
            var normalTitle = Label(totals, "Обычная", 26, Ink, 30, 138, 290, 40);
            var hardTitle = Label(totals, "Высокая", 26, Accent, 361, 138, 287, 40);
            var challengeTitle = Label(totals, "Испытания", 26, Ink, 679, 138, 292, 40);
            normalTitle.font = hardTitle.font = challengeTitle.font = AlbumKit.Art.hand;
            AlbumKit.Paste(totals, "Everyday", AlbumKit.Mark(12), -225, 154, 48, 48, -5);
            AlbumKit.Paste(totals, "Высокая", AlbumKit.Mark(14), 92, 154, 48, 48, 6);
            AlbumKit.Paste(totals, "Challenge", AlbumKit.Mark(29), 417, 154, 48, 48, -7);
            normalTotals = Label(totals, "", 16, Ink, 31, 189, 291, 314, TextAnchor.UpperLeft);
            hardTotals = Label(totals, "", 16, Ink, 361, 189, 287, 314, TextAnchor.UpperLeft);
            challengeTotals = Label(totals, "", 16, Ink, 679, 189, 285, 314, TextAnchor.UpperLeft);
            foreach (var column in new[] { normalTotals, hardTotals, challengeTotals })
            {
                column.resizeTextForBestFit = true;
                column.resizeTextMinSize = 12;
                column.resizeTextMaxSize = 16;
            }
            completion = Label(totals, "", 15, Muted, 36, 510, 928, 37);
            recordDetails = MakeButton(totals, "Все показатели", ToggleRecords, 716, 562, 248, 41, out recordDetailsLabel);
            back = MakeButton(panel, "Назад", close, 36, 562, 151, 41, out _);
            Panel.SetActive(false);
        }

        internal void Refresh()
        {
            items.Clear();
            foreach (var item in ProfileAlbumEntries.Items())
                if (!string.IsNullOrEmpty(item.Id)) items[item.Id] = item;
            enemies.Clear();
            foreach (var enemy in ProfileAlbumEntries.Enemies)
                enemies[enemy.Id] = enemy.Title;
            ShowSection(section, focus: false);
        }

        internal void Hide()
        {
            portraitId = null;
            portrait.texture = null;
            portraitCard.gameObject.SetActive(false);
            dossier.Dispose();
        }

        internal void Tick()
        {
            if (!pageSpread.activeInHierarchy)
                return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            for (int i = 0; i < Rows; i++)
                if (rows[i].gameObject == selected && page * Rows + i != chosen)
                {
                    SelectSlot(i);
                    return;
                }
        }

        private RunReport Current => chosen >= 0 && chosen < list.Length ? list[chosen] : null;
        private int PageCount => Mathf.Max(1, (list.Length + Rows - 1) / Rows);

        private void ShowSection(int index, bool focus = true)
        {
            if (focus && section != index) PageTurn.Flip(Panel, index - section);
            section = index;
            RunHistoryLedger ledger = ProfileProgress.RunHistory;
            bool totals = index == 1;
            list = totals ? Array.Empty<RunReport>() : ledger.Records.Where(report => MatchesMode(report, mode)).ToArray();
            page = chosen = detailPage = 0;
            describedId = error = null;
            pageSpread.SetActive(!totals);
            totalsSpread.SetActive(totals);
            for (int i = 0; i < tabs.Length; i++)
            {
                tabLabels[i].fontStyle = i == index ? FontStyle.Bold : FontStyle.Normal;
                MenuPaper.Button(tabs[i], tabLabels[i], i == index);
            }
            if (totals)
            {
                Hide();
                DrawRecords();
                Wire(0);
            }
            else
                Draw();
            if (focus)
                EventSystem.current?.SetSelectedGameObject(tabs[section].gameObject);
        }

        private void CycleMode()
        {
            mode = (mode + 1) % Modes.Length;
            ShowSection(0, focus: false);
        }

        private static bool MatchesMode(RunReport report, int mode)
        {
            bool challenge = !string.IsNullOrEmpty(report.challengeId);
            return mode switch
            {
                1 => !challenge && report.difficulty == RunDifficulty.Normal,
                2 => !challenge && report.difficulty == RunDifficulty.Hard,
                3 => challenge,
                _ => true
            };
        }

        private void ToggleRecords()
        {
            expandedRecords = !expandedRecords;
            DrawRecords();
        }

        private void DrawRecords()
        {
            var ledger = ProfileProgress.RunHistory;
            normalTotals.text = FormatTotals(ledger.Normal);
            hardTotals.text = FormatTotals(ledger.Hard);
            challengeTotals.text = FormatTotals(ledger.Challenges);
            var progress = ProfileAlbumEntries.Completion();
            completion.text = $"Коллекция {progress.Items}/{progress.TotalItems}   ·   " +
                $"Достижения {progress.Achievements}/{progress.TotalAchievements}   ·   " +
                $"Испытания {progress.Challenges}/{progress.TotalChallenges}";
            recordDetailsLabel.text = expandedRecords ? "Кратко" : "Все показатели";
        }

        private void SelectSlot(int slot)
        {
            int index = page * Rows + slot;
            if (index >= list.Length)
                return;
            if (chosen != index)
            {
                detailPage = 0;
                error = null;
            }
            chosen = index;
            Draw();
        }

        private void Turn(int direction)
        {
            int target = Mathf.Clamp(page + direction, 0, PageCount - 1);
            if (target == page)
                return;
            PageTurn.Flip(Panel, direction);
            page = target;
            chosen = page * Rows;
            detailPage = 0;
            error = null;
            Draw();
            EventSystem.current?.SetSelectedGameObject(rows[0].gameObject);
        }

        private void NextDetail()
        {
            if (Current == null)
                return;
            detailPage = (detailPage + 1) % DetailPageCount(Current);
            error = null;
            DrawDetails(Current);
        }

        private void Replay()
        {
            RunReport report = Current;
            if (report != null && !startReplay(report))
            {
                error = "Не удалось запустить этот сид.";
                DrawDetails(report);
            }
        }

        private void Draw()
        {
            int visible = Mathf.Min(Rows, list.Length - page * Rows);
            filterLabel.text = Modes[mode] + "   ›";
            for (int i = 0; i < Rows; i++)
            {
                rows[i].gameObject.SetActive(i < visible);
                if (i >= visible)
                    continue;
                RunReport report = list[page * Rows + i];
                rowLabels[i].text = TypeOf(report);
                markers[i].enabled = chosen == page * Rows + i;
                rowLabels[i].color = markers[i].enabled ? Accent : Ink;
                rowLabels[i].fontStyle = chosen == page * Rows + i ? FontStyle.Bold : FontStyle.Normal;
                rowMeta[i].text = $"{When(report)}    ·    {Result(report.outcome)}    ·    {Duration(report.seconds)}";
                rowMeta[i].color = report.outcome == RunOutcome.Victory ? Success :
                    report.outcome == RunOutcome.Defeat ? Accent : Muted;
            }
            empty.gameObject.SetActive(visible == 0);
            previous.interactable = page > 0;
            next.interactable = page + 1 < PageCount;
            previous.gameObject.SetActive(PageCount > 1);
            next.gameObject.SetActive(PageCount > 1);
            pages.text = PageCount > 1 ? $"Лист {page + 1} / {PageCount}" : string.Empty;
            DrawDetails(Current);
            Wire(visible);
        }

        private static int DetailPageCount(RunReport report) =>
            3 + ((report.itemIds?.Length ?? 0) + ItemsPerPage - 1) / ItemsPerPage;

        private void DrawDetails(RunReport report)
        {
            details.gameObject.SetActive(report != null);
            replay.gameObject.SetActive(report != null);
            details.interactable = report != null;
            if (report?.id != describedId)
            {
                describedId = report?.id;
                replay.interactable = report != null && RunHistoryReplay.CanReplay(report);
            }
            else if (report == null) replay.interactable = false;
            heading.text = report == null ? "" : $"{Result(report.outcome)} · {TypeOf(report)}";
            DrawPortrait(report, detailPage == 2);
            if (report == null)
            {
                body.text = footnote.text = string.Empty;
                detailsLabel.text = "Подробнее";
                return;
            }
            if (detailPage == 0)
            {
                string fate = report.outcome == RunOutcome.Defeat
                    ? $"\nПоследний удар: {Enemy(report.lastAttackerId)}" : "";
                string boss = string.IsNullOrEmpty(report.bossId) ? "" :
                    $"\n{Enemy(report.bossId)}{(report.bossDefeated ? " побеждён" : "")}";
                body.text = $"{When(report)}   ·   {Duration(report.seconds)}\n" +
                    $"{report.cleared} комнат зачищено   ·   {report.kills} противников\n" +
                    $"Сид {report.seed}{boss}{fate}";
                detailsLabel.text = "Подробнее";
            }
            else if (detailPage == 1)
            {
                string cause = report.outcome == RunOutcome.Defeat ?
                    $"\nПричина поражения: {DeathCause(report.deathReason)}" : "";
                string chapters = RunReportPresentation.ClearedChapters(report);
                string completed = string.IsNullOrEmpty(chapters) ? "" : $"Этажи пройдены: {chapters}\n";
                body.text = completed + $"Комнаты: {report.visited} посещено / {report.cleared} зачищено\n" +
                    $"Урон: {report.damageDealt:0.#} нанесено / {report.damageTaken:0.#} получено\n" +
                    $"Найдено секретов: {report.secretIds?.Length ?? 0}\n" +
                    $"Модификаторы: {Modifiers(report.modifiers)}{cause}";
                detailsLabel.text = "Чем играл";
            }
            else if (detailPage == 2)
            {
                string active = !string.IsNullOrEmpty(report.activeItemId) ?
                    $"{Item(report.activeItemId)} · заряды: {report.activeCharges}" : "—";
                body.text = $"Активный предмет: {active}\n" +
                    $"Найденные активные: {Names(report.collectedActiveIds, Item)}\n" +
                    $"Мутации: {Names(report.mutationIds, Item)}\n" +
                    $"Спутники: {Names(report.companionIds, Companion)}\n\n{Build(report.build)}";
                detailsLabel.text = DetailPageCount(report) > 3 ? "Предметы" : "К итогу";
            }
            else
            {
                int itemPage = detailPage - 3;
                var all = report.itemIds ?? Array.Empty<string>();
                body.text = $"Пассивные предметы · {all.Length}\n\n" +
                    string.Join("\n", all.Skip(itemPage * ItemsPerPage).Take(ItemsPerPage).Select(id => "• " + Item(id)));
                detailsLabel.text = detailPage + 1 < DetailPageCount(report) ? "Ещё предметы" : "К итогу";
            }
            footnote.text = error ?? (report.partialHistory ? "Запись начата после загрузки старого сохранения." :
                replay.interactable ? (report.floorIndex > 0 ? "Повтор доступен только на CHILDHOOD I. Вне рекордов."
                    : "Повтор не влияет на рекорды.") : "Повтор этого сида недоступен.");
        }

        private void DrawPortrait(RunReport report, bool show)
        {
            bool visible = report != null && show;
            portraitCard.gameObject.SetActive(visible);
            Place(body.rectTransform, 450, 211, visible ? 269 : 514, 292);
            if (!visible || string.Equals(report.id, portraitId, StringComparison.Ordinal))
                return;
            portraitId = report.id;
            Texture render = dossier.GetTexture(report);
            portrait.texture = render;
            portrait.enabled = render != null;
            var swatches = render == null ? dossier.GetSwatches(report) : null;
            for (int i = 0; i < swatchColors.Length; i++)
            {
                bool hasColor = swatches != null && i < swatches.Count;
                swatchColors[i].gameObject.SetActive(hasColor);
                swatchNames[i].gameObject.SetActive(hasColor);
                if (hasColor)
                {
                    swatchColors[i].color = swatches[i].Color;
                    swatchNames[i].text = swatches[i].Name;
                }
            }
            portraitLegend.text = render != null ? "Образ Адама в этом забеге" :
                swatches != null && swatches.Count > 0 ? "Записанные мутации" : "Портрет недоступен";
        }

        private string FormatTotals(RunHistorySummary totals)
        {
            if (totals.Runs == 0)
                return "Пока нет записей";
            if (!expandedRecords)
                return $"Побед: {totals.Wins} из {totals.Wins + totals.Defeats}\n" +
                    $"Лучшая серия: {totals.LongestWinStreak}\n" +
                    $"Быстрее всего: {Duration(totals.FastestVictorySeconds)}\n" +
                    $"Рекорд урона: {totals.MostDamageDealt:0.#}";
            string bosses = string.Join(" · ", new[] { "big_mouth", "no_signal", "mr_cuddles" }
                .Concat(totals.BossVictories.Select(record => record.Id)).Distinct(StringComparer.Ordinal)
                .Select(id => $"{Enemy(id)} {totals.BossVictories.FirstOrDefault(boss => boss.Id == id).Count}"));
            string items = string.Join(" · ", totals.ItemFrequency.OrderByDescending(row => row.Count)
                .ThenBy(row => row.Id, StringComparer.Ordinal).Take(3).Select(row => $"{Item(row.Id)} ×{row.Count}"));
            string campaign = totals.SecondFloorReached > 0
                ? $"\nCHILDHOOD II: дошли {totals.SecondFloorReached} · прошли {totals.SecondFloorCompleted}" : "";
            if (totals.ThirdFloorReached > 0)
                campaign += $"\nSCHOOL I: дошли {totals.ThirdFloorReached} · прошли {totals.ThirdFloorCompleted}";
            return
                $"Записано: {totals.Runs}    Побед: {totals.Wins}    Поражений: {totals.Defeats}\n" +
                $"Прервано: {totals.Abandoned}    Доля побед: {totals.WinRate:P0}\n" +
                $"Текущая серия: {totals.CurrentWinStreak}    Лучшая: {totals.LongestWinStreak}{campaign}\n\n" +
                $"Общее время: {Duration(totals.TotalPlaySeconds)}\n" +
                $"Самая быстрая победа: {Duration(totals.FastestVictorySeconds)}\n" +
                $"Рекорд урона: {totals.MostDamageDealt:0.#} нанесено / {totals.MostDamageTaken:0.#} получено\n\n" +
                $"Частые предметы: {(items.Length == 0 ? "—" : items)}\n" +
                $"Победы над боссами: {bosses}\n" +
                $"Больше всего смертей от: {Enemy(totals.DeadliestEnemyId)} ({totals.DeadliestEnemyDeaths})";
        }

        private static string Build(RunBuildStats b) => b == null ? "Данные сборки не записаны" :
            $"Здоровье: {b.health:0.#}/{b.maxHealth:0.#}    Монеты: {b.coins}\n" +
            $"Крик: {b.damage:0.##} урона × {b.impulses}    Темп: {b.fireRate:0.##}\n" +
            $"Скорость: {b.moveSpeed:0.##}    Скорость импульса: {b.projectileSpeed:0.##}\n" +
            $"Дальность: {b.range:0.##}    Радиус: {b.radius:0.##}    Разброс: {b.spread:0.##}\n" +
            $"Отбрасывание: {b.knockback:0.##}    Неуязвимость: {b.invulnerability:0.##} с";

        private static string When(RunReport report)
        {
            long ticks = report.endedUtcTicks > 0 ? report.endedUtcTicks : report.startedUtcTicks;
            return ticks > 0 && ticks <= DateTime.MaxValue.Ticks
                ? new DateTime(ticks, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "Дата неизвестна";
        }

        private static string TypeOf(RunReport report) => report.HasDailyRecipe ? "Забег дня" :
            string.IsNullOrEmpty(report.challengeId)
                ? DifficultyMenuView.Name(report.difficulty) + " · " + RunReportPresentation.Chapter(report)
                : ChallengeCatalog.Find(report.challengeId)?.Title ?? "Испытание из другой версии";

        private static string Result(RunOutcome outcome) => outcome switch
        {
            RunOutcome.Victory => "Победа",
            RunOutcome.Defeat => "Поражение",
            RunOutcome.Abandoned => "Прерван",
            _ => "В процессе"
        };

        private static string Modifiers(int raw)
        {
            var labels = FloorModifierRules.Definitions.Where(m => (raw & (int)m.Id) != 0).Select(m => m.Title).ToArray();
            return labels.Length == 0 ? "—" : string.Join(", ", labels);
        }

        private static string DeathCause(string id) => id switch
        {
            "enemy" => "Удар противника",
            "boss" => "Удар босса",
            "hazard" => "Опасность комнаты",
            "time-limit" => "Время вышло",
            "damage-rule" => "Нарушено условие на урон",
            "unplayable" => "Забег не удалось восстановить",
            "abandoned" => "Забег оставлен",
            "self" => "Собственная атака",
            _ => "Не записано"
        };

        private static string Companion(string id) => id switch
        {
            "echo" or "echo_companion" => "Эхо",
            "toy-rabbit" => "Игрушечный заяц",
            "plush-fox" => "Плюшевый лис",
            _ => "Неизвестный спутник"
        };

        private static string Duration(double t) => ProfileAlbumEntries.FormatDuration(t, "—");
        private static string Names(string[] ids, Func<string, string> label) =>
            ids == null || ids.Length == 0 ? "—" : string.Join(", ", ids.Take(12).Select(label)) + (ids.Length > 12 ? "…" : "");
        private string Enemy(string id) => string.IsNullOrEmpty(id) ? "—" :
            enemies.TryGetValue(id, out string name) ? name : RunReportPresentation.Opponent(id);
        private string Item(string id) => string.IsNullOrEmpty(id) ? "—" :
            items.TryGetValue(id, out var item) ? item.Title : "Неизвестный предмет";

        private void Wire(int visible)
        {
            if (section == 1)
            {
                Link(tabs[0], right: tabs[1], down: back);
                Link(tabs[1], left: tabs[0], down: recordDetails);
                Link(back, up: tabs[0], right: recordDetails);
                Link(recordDetails, up: tabs[1], left: back);
                return;
            }
            Selectable primary = details.interactable && visible > 0 ? details : back;
            Selectable pager = previous.interactable ? previous : next.interactable ? next : back;
            Selectable listItem = visible > 0 ? rows[chosen % Rows] : tabs[section];
            for (int i = 0; i < tabs.Length; i++)
                Link(tabs[i], down: filter,
                    left: i > 0 ? tabs[i - 1] : null, right: i + 1 < tabs.Length ? tabs[i + 1] : null);
            Link(filter, up: tabs[0], down: visible > 0 ? rows[0] : back, right: visible > 0 ? details : null);
            for (int i = 0; i < visible; i++)
                Link(rows[i], up: i > 0 ? rows[i - 1] : filter, down: i + 1 < visible ? rows[i + 1] : pager,
                    right: primary);
            Link(previous, up: listItem, down: back, right: next.interactable ? next : primary);
            Link(next, up: listItem, down: back, left: previous.interactable ? previous : listItem, right: primary);
            Link(back, up: visible > 0 && pager != back ? pager : visible > 0 ? listItem : filter, right: visible > 0 ? primary : null);
            Link(details, up: listItem, left: back, right: replay.interactable ? replay : null);
            Link(replay, up: listItem, left: details);
        }

        private static void Link(Selectable control, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private Button MakeButton(Transform parent, string caption, Action clicked,
            float x, float y, float width, float height, out Text text, bool primary = false)
        {
            RectTransform rect = Node(caption, parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => clicked());
            text = Label(rect, caption, 17, Ink, 10, 0, width - 20, height, TextAnchor.MiddleCenter);
            MenuPaper.Button(button, text, primary);
            return button;
        }

        private Text Label(Transform parent, string value, int size, Color color,
            float x, float y, float width, float height, TextAnchor align = TextAnchor.MiddleLeft)
        {
            RectTransform rect = Node("Текст", parent);
            Place(rect, x, y, width, height);
            var label = rect.gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = font;
            label.text = value;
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
            RectTransform rect = Node("Бумага / чернила", parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = width < 6 || height < 6 ? AlbumKit.Art.scratch : AlbumKit.Art.strip;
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
