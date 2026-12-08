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
        private const int NormalSection = 1, HardSection = 2, ChallengeSection = 3, TotalsSection = 4;
        private static readonly Color32 Ink = new(62, 33, 25, 255);
        private static readonly Color32 Muted = new(104, 77, 65, 255);
        private static readonly Color32 Rust = new(134, 57, 41, 255);
        private static readonly Color32 Moss = new(58, 84, 62, 255);
        private static readonly string[] Sections = { "Все забеги", "Normal", "Hard", "Испытания", "Итоги" };

        private readonly Font font;
        private readonly Button[] tabs = new Button[Sections.Length], rows = new Button[Rows];
        private readonly Text[] tabLabels = new Text[Sections.Length], rowLabels = new Text[Rows], rowMeta = new Text[Rows];
        private readonly Button back, previous, next, details, replay;
        private readonly Text count, pages, heading, body, footnote, detailsLabel, empty, normalTotals, hardTotals, challengeTotals, completion;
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
        private int section, page, chosen, detailPage;
        private string describedId, error;

        internal GameObject Panel { get; }
        internal Selectable First => tabs[section];

        internal static RunHistoryView Create(Transform canvas, GameObject home, GameObject credits, Button first,
            Action open, Action close, Func<RunReport, bool> startReplay)
        {
            if (first == null)
                return null;
            Transform parent = first.transform.parent;
            MenuPanel animation = home.GetComponent<MenuPanel>();
            Vector2 Rest(RectTransform rect) => animation != null ? animation.RestPosition(rect) : rect.anchoredPosition;
            var controls = parent.GetComponentsInChildren<Button>(true).Where(b => b.transform.parent == parent)
                .OrderByDescending(b => Rest((RectTransform)b.transform).y).ToList();
            int insertAfter = controls.FindIndex(b => b.name == "Challenges menu button");
            if (insertAfter < 0)
                insertAfter = controls.IndexOf(first);
            if (insertAfter < 0)
                return null;

            Vector2 origin = Rest((RectTransform)first.transform);
            Button entry = UnityEngine.Object.Instantiate(first, parent, false);
            entry.name = "Run history menu button";
            Text label = entry.GetComponentInChildren<Text>(true);
            if (label != null) label.text = "История";
            entry.onClick = new Button.ButtonClickedEvent();
            entry.onClick.AddListener(() => open());
            entry.transform.SetSiblingIndex(controls[insertAfter].transform.GetSiblingIndex() + 1);
            controls.Insert(insertAfter + 1, entry);
            for (int i = 0; i < controls.Count; i++)
            {
                RectTransform box = (RectTransform)controls[i].transform;
                Vector2 target = new Vector2(controls[i] == entry ? origin.x : Rest(box).x, origin.y - i * 41f);
                box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 37f);
                if (animation == null)
                    box.anchoredPosition = target;
                else
                    animation.PlaceRow(box, target,
                        before: i + 1 < controls.Count ? (RectTransform)controls[i + 1].transform : null);
            }

            Sprite paper = credits.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(candidate => candidate.name.EndsWith("paper", StringComparison.OrdinalIgnoreCase))?.sprite;
            return new RunHistoryView(canvas, label != null ? label.font : null, paper, close, startReplay);
        }

        // Continue is created after authored + dynamic rows. Tighten only the eight-row case.
        internal static void FitCover(GameObject home, Selectable firstHomeControl)
        {
            if (firstHomeControl == null)
                return;
            Transform group = firstHomeControl.transform.parent;
            MenuPanel animation = home.GetComponent<MenuPanel>();
            Vector2 Rest(RectTransform rect) => animation != null ? animation.RestPosition(rect) : rect.anchoredPosition;
            var rows = group.GetComponentsInChildren<Button>(true)
                .Where(b => b.transform.parent == group && b.gameObject.activeSelf)
                .Select(b => (RectTransform)b.transform).OrderByDescending(r => Rest(r).y).ToArray();
            if (rows.Length < 8)
                return;
            float top = Rest(rows[0]).y;
            float stride = Mathf.Min(39f, (top + 264f) / (rows.Length - 1));
            for (int i = 0; i < rows.Length; i++)
            {
                Vector2 target = new Vector2(Rest(rows[i]).x, top - i * stride);
                rows[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, stride - 4f);
                if (animation == null)
                    rows[i].anchoredPosition = target;
                else
                    animation.PlaceRow(rows[i], target);
            }
        }

        private RunHistoryView(Transform canvas, Font titleFont, Sprite paper, Action close, Func<RunReport, bool> startReplay)
        {
            this.startReplay = startReplay;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform panel = Node("Run history panel", canvas);
            Panel = panel.gameObject;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            var sheet = panel.gameObject.AddComponent<Image>();
            sheet.sprite = paper;
            sheet.color = paper != null ? Color.white : new Color32(214, 188, 152, 255);
            Tint(panel, 0, 0, Width, Height, new Color32(223, 201, 168, 218));
            var title = Label(panel, "История забегов", 40, Ink, 29, 11, 610, 56);
            title.font = titleFont != null ? titleFont : font;
            count = Label(panel, "", 16, Muted, 646, 22, 319, 37, TextAnchor.MiddleRight);
            Tint(panel, 29, 73, 942, 2, new Color32(130, 70, 47, 150));
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = MakeButton(panel, Sections[i], () => ShowSection(index), 29 + i * 165, 84, 151, 38, out tabLabels[i]);
            }
            RectTransform spread = Node("История / лист забега", panel);
            Place(spread, 0, 0, Width, Height);
            pageSpread = spread.gameObject;
            Tint(spread, 423, 135, 1, 396, new Color32(130, 70, 47, 130));
            for (int i = 0; i < Rows; i++)
            {
                int slot = i;
                rows[i] = MakeButton(spread, "", () => SelectSlot(slot), 29, 137 + i * 58, 372, 50, out rowLabels[i]);
                rows[i].name = "Запись забега " + (i + 1);
                Place(rowLabels[i].rectTransform, 12, 4, 346, 24);
                rowLabels[i].alignment = TextAnchor.MiddleLeft;
                rowMeta[i] = Label(rows[i].transform, "", 13, Muted, 12, 27, 346, 19);
            }
            previous = MakeButton(spread, "‹", () => Turn(-1), 29, 493, 45, 37, out _);
            next = MakeButton(spread, "›", () => Turn(1), 356, 493, 45, 37, out _);
            pages = Label(spread, "", 14, Muted, 78, 493, 274, 37, TextAnchor.MiddleCenter);
            heading = Label(spread, "", 28, Ink, 448, 135, 519, 45);
            heading.fontStyle = FontStyle.Bold;
            body = Label(spread, "", 18, Ink, 450, 192, 518, 326, TextAnchor.UpperLeft);
            portraitCard = Node("Портрет сборки Адама", spread);
            Place(portraitCard, 740, 190, 228, 200);
            Tint(portraitCard, 0, 0, 228, 200, new Color32(101, 57, 40, 36));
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
                swatchColors[i].raycastTarget = false;
                swatchNames[i] = Label(portraitCard, "", 13, Ink, 46, 12 + i * 36, 169, 24);
            }
            portraitCard.gameObject.SetActive(false);
            footnote = Label(spread, "", 13, Muted, 450, 524, 519, 33);
            details = MakeButton(spread, "Сборка", NextDetail, 450, 562, 201, 41, out detailsLabel);
            replay = MakeButton(spread, "Повторить сид", Replay, 667, 562, 302, 41, out _);
            empty = Label(spread, "Записей пока нет", 19, Muted, 41, 172, 350, 50);

            RectTransform totals = Node("История / итоги", panel);
            Place(totals, 0, 0, Width, Height);
            totalsSpread = totals.gameObject;
            Tint(totals, 343, 136, 1, 407, new Color32(130, 70, 47, 130));
            Tint(totals, 661, 136, 1, 407, new Color32(130, 70, 47, 130));
            var normalTitle = Label(totals, "Normal", 26, Ink, 30, 138, 290, 40);
            var hardTitle = Label(totals, "Hard", 26, Rust, 361, 138, 287, 40);
            var challengeTitle = Label(totals, "Испытания", 26, Ink, 679, 138, 292, 40);
            normalTitle.fontStyle = hardTitle.fontStyle = challengeTitle.fontStyle = FontStyle.Bold;
            normalTotals = Label(totals, "", 16, Ink, 31, 189, 291, 364, TextAnchor.UpperLeft);
            hardTotals = Label(totals, "", 16, Ink, 361, 189, 287, 364, TextAnchor.UpperLeft);
            challengeTotals = Label(totals, "", 16, Ink, 679, 189, 292, 364, TextAnchor.UpperLeft);
            completion = Label(totals, "", 16, Rust, 207, 562, 762, 41, TextAnchor.MiddleRight);
            back = MakeButton(panel, "Назад", close, 29, 562, 151, 41, out _);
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
            section = index;
            RunHistoryLedger ledger = ProfileProgress.RunHistory;
            bool totals = index == TotalsSection;
            list = totals ? Array.Empty<RunReport>() :
                ledger.Records.Where(report => MatchesSection(report, index)).ToArray();
            page = chosen = detailPage = 0;
            describedId = error = null;
            pageSpread.SetActive(!totals);
            totalsSpread.SetActive(totals);
            count.text = totals ? "Личный архив · CHILDHOOD I" : $"Записей на листах: {list.Length}";
            for (int i = 0; i < tabs.Length; i++)
            {
                tabLabels[i].fontStyle = i == index ? FontStyle.Bold : FontStyle.Normal;
                tabLabels[i].color = i == index ? Rust : Ink;
            }
            if (totals)
            {
                Hide();
                normalTotals.text = FormatTotals(ledger.Normal);
                hardTotals.text = FormatTotals(ledger.Hard);
                challengeTotals.text = FormatTotals(ledger.Challenges);
                var progress = ProfileAlbumEntries.Completion();
                completion.text = $"Коллекция {progress.Items}/{progress.TotalItems}    ·    " +
                    $"Достижения {progress.Achievements}/{progress.TotalAchievements}    ·    " +
                    $"Испытания {progress.Challenges}/{progress.TotalChallenges}";
                Wire(0);
            }
            else
                Draw();
            if (focus)
                EventSystem.current?.SetSelectedGameObject(tabs[section].gameObject);
        }

        private static bool MatchesSection(RunReport report, int section)
        {
            bool challenge = !string.IsNullOrEmpty(report.challengeId);
            return section switch
            {
                NormalSection => !challenge && report.difficulty == RunDifficulty.Normal,
                HardSection => !challenge && report.difficulty == RunDifficulty.Hard,
                ChallengeSection => challenge,
                _ => true
            };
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
            for (int i = 0; i < Rows; i++)
            {
                rows[i].gameObject.SetActive(i < visible);
                if (i >= visible)
                    continue;
                RunReport report = list[page * Rows + i];
                rowLabels[i].text = TypeOf(report);
                rowLabels[i].fontStyle = chosen == page * Rows + i ? FontStyle.Bold : FontStyle.Normal;
                rowMeta[i].text = $"{When(report)}    ·    {Result(report.outcome)}    ·    {Duration(report.seconds)}";
                rowMeta[i].color = report.outcome == RunOutcome.Victory ? Moss :
                    report.outcome == RunOutcome.Defeat ? Rust : Muted;
            }
            empty.gameObject.SetActive(visible == 0);
            previous.interactable = page > 0;
            next.interactable = page + 1 < PageCount;
            pages.text = visible > 0 ? $"Лист {page + 1} / {PageCount}" : string.Empty;
            DrawDetails(Current);
            Wire(visible);
        }

        private static int DetailPageCount(RunReport report) =>
            2 + ((report.itemIds?.Length ?? 0) + ItemsPerPage - 1) / ItemsPerPage;

        private void DrawDetails(RunReport report)
        {
            details.interactable = report != null;
            if (report?.id != describedId)
            {
                describedId = report?.id;
                replay.interactable = report != null && RunHistoryReplay.CanReplay(report);
            }
            else if (report == null) replay.interactable = false;
            heading.text = report == null ? "" : $"{Result(report.outcome)} · {TypeOf(report)}";
            DrawPortrait(report, detailPage <= 1);
            if (report == null)
            {
                body.text = footnote.text = string.Empty;
                detailsLabel.text = "Сборка";
                return;
            }
            if (detailPage == 0)
            {
                string fate = report.outcome == RunOutcome.Defeat ?
                    $"\nПоследний удар: {Enemy(report.lastAttackerId)}\nПричина: {DeathCause(report.deathReason)}" : "";
                string boss = Enemy(report.bossId);
                if (report.bossDefeated) boss += " (побеждён)";
                body.text = $"{When(report)}    ·    {Duration(report.seconds)}\nСид: {report.seed}\n\n" +
                    $"Комнаты: {report.visited} посещено / {report.cleared} зачищено\n" +
                    $"Противники: {report.kills}     Босс: {boss}\n" +
                    $"Урон: {report.damageDealt:0.#} нанесено / {report.damageTaken:0.#} получено\n" +
                    $"Найдено секретов: {report.secretIds?.Length ?? 0}\n" +
                    $"Модификаторы: {Modifiers(report.modifiers)}{fate}";
                detailsLabel.text = "Сборка";
            }
            else if (detailPage == 1)
            {
                string active = !string.IsNullOrEmpty(report.activeItemId) ?
                    $"{Item(report.activeItemId)} · заряды: {report.activeCharges}" : "—";
                body.text = $"Активный предмет: {active}\n" +
                    $"Найденные активные: {Names(report.collectedActiveIds, Item)}\n" +
                    $"Мутации: {Names(report.mutationIds, Item)}\n" +
                    $"Спутники: {Names(report.companionIds, Companion)}\n\n{Build(report.build)}";
                detailsLabel.text = DetailPageCount(report) > 2 ? "Предметы" : "Итог";
            }
            else
            {
                int itemPage = detailPage - 2;
                var all = report.itemIds ?? Array.Empty<string>();
                body.text = $"Пассивные предметы · {all.Length}\n\n" +
                    string.Join("\n", all.Skip(itemPage * ItemsPerPage).Take(ItemsPerPage).Select(id => "• " + Item(id)));
                detailsLabel.text = detailPage + 1 < DetailPageCount(report) ? "Ещё предметы" : "Итог";
            }
            footnote.text = error ?? (report.partialHistory ? "Запись начата после загрузки старого сохранения." :
                replay.interactable ? "Повтор создаёт тот же старт. Это не запись действий." : "Повтор этого сида недоступен.");
        }

        private void DrawPortrait(RunReport report, bool show)
        {
            bool visible = report != null && show;
            portraitCard.gameObject.SetActive(visible);
            Place(body.rectTransform, 450, 192, visible ? 278 : 518, 326);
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
            string bosses = string.Join(" · ", new[] { "big_mouth", "no_signal", "mr_cuddles" }
                .Concat(totals.BossVictories.Select(record => record.Id)).Distinct(StringComparer.Ordinal)
                .Select(id => $"{Enemy(id)} {totals.BossVictories.FirstOrDefault(boss => boss.Id == id).Count}"));
            string items = string.Join(" · ", totals.ItemFrequency.OrderByDescending(row => row.Count)
                .ThenBy(row => row.Id, StringComparer.Ordinal).Take(3).Select(row => $"{Item(row.Id)} ×{row.Count}"));
            return
                $"Записано: {totals.Runs}    Побед: {totals.Wins}    Поражений: {totals.Defeats}\n" +
                $"Прервано: {totals.Abandoned}    Доля побед: {totals.WinRate:P0}\n" +
                $"Текущая серия: {totals.CurrentWinStreak}    Лучшая: {totals.LongestWinStreak}\n\n" +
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

        private static string TypeOf(RunReport report) => string.IsNullOrEmpty(report.challengeId)
            ? DifficultyMenuView.Name(report.difficulty) + " · CHILDHOOD I"
            : ChallengeCatalog.Find(report.challengeId)?.Title ?? Readable(report.challengeId);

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
            "unknown" => "Не записано",
            _ => Readable(id)
        };

        private static string Companion(string id) => id switch
        {
            "echo" or "echo_companion" => "Эхо",
            "toy-rabbit" => "Игрушечный заяц",
            "plush-fox" => "Плюшевый лис",
            _ => Readable(id)
        };

        private static string Duration(double t) => ProfileAlbumEntries.FormatDuration(t, "—");
        private static string Names(string[] ids, Func<string, string> label) =>
            ids == null || ids.Length == 0 ? "—" : string.Join(", ", ids.Take(12).Select(label)) + (ids.Length > 12 ? "…" : "");
        private static string Readable(string id) => string.IsNullOrWhiteSpace(id) ? "—" : id.Replace('_', ' ');
        private string Enemy(string id) => !string.IsNullOrEmpty(id) && enemies.TryGetValue(id, out string name) ? name : Readable(id);
        private string Item(string id) => !string.IsNullOrEmpty(id) && items.TryGetValue(id, out var item) ? item.Title : Readable(id);

        private void Wire(int visible)
        {
            Selectable primary = details.interactable && visible > 0 ? details : back;
            Selectable pager = previous.interactable ? previous : next.interactable ? next : back;
            Selectable listItem = visible > 0 ? rows[chosen % Rows] : tabs[section];
            for (int i = 0; i < tabs.Length; i++)
                Link(tabs[i], down: visible > 0 ? rows[0] : back,
                    left: i > 0 ? tabs[i - 1] : null, right: i + 1 < tabs.Length ? tabs[i + 1] : null);
            for (int i = 0; i < visible; i++)
                Link(rows[i], up: i > 0 ? rows[i - 1] : tabs[section], down: i + 1 < visible ? rows[i + 1] : pager,
                    right: primary);
            Link(previous, up: listItem, down: back, right: next.interactable ? next : primary);
            Link(next, up: listItem, down: back, left: previous.interactable ? previous : listItem, right: primary);
            Link(back, up: visible > 0 && pager != back ? pager : listItem, right: visible > 0 ? primary : null);
            Link(details, up: listItem, left: back, right: replay.interactable ? replay : null);
            Link(replay, up: listItem, left: details);
        }

        private static void Link(Selectable control, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private Button MakeButton(Transform parent, string caption, Action clicked,
            float x, float y, float width, float height, out Text text)
        {
            RectTransform rect = Node(caption, parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color32(165, 128, 99, 255);
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color32(241, 220, 196, 228);
            colors.highlightedColor = new Color32(255, 230, 193, 255);
            colors.selectedColor = new Color32(255, 228, 181, 255);
            colors.pressedColor = new Color32(195, 141, 103, 255);
            colors.disabledColor = new Color32(162, 151, 136, 185);
            button.colors = colors;
            button.targetGraphic = image;
            button.onClick.AddListener(() => clicked());
            text = Label(rect, caption, 17, Ink, 7, 0, width - 14, height, TextAnchor.MiddleCenter);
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

        private static void Tint(Transform parent, float x, float y, float width, float height, Color color)
        {
            RectTransform rect = Node("Бумага / чернила", parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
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
