using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // Reuses the existing menu's input, paper, type, and button styling; never touches scenes or run state.
    internal sealed class ProfileAlbumView
    {
        private const int RowsPerPage = 5, StatsSection = 5;
        private const float Width = 820;
        private static readonly Color Ink = new Color32(62, 33, 25, 255);
        private static readonly Color Faded = new Color32(104, 77, 65, 255);
        private static readonly Color Red = new Color32(130, 58, 46, 255);
        private static readonly Color Paper = new Color32(217, 193, 157, 255);
        private static readonly string[] TabTitles = { "Предметы", "Бестиарий", "Комнаты", "Воспоминания", "Достижения", "Статистика" };
        private static readonly string[] Categories = { "item", "enemy", "room", "memory", null, null };
        private readonly Func<IReadOnlyList<ProfileAlbumEntries.Entry>>[] sections =
        {
            ProfileAlbumEntries.Items,
            () => ProfileAlbumEntries.Enemies,
            () => ProfileAlbumEntries.Rooms,
            () => ProfileAlbumEntries.Memories,
            () => ProfileAlbumEntries.Achievements,
            ProfileAlbumEntries.Statistics
        };

        private readonly Button[] tabs = new Button[TabTitles.Length];
        private readonly Row[] rows = new Row[RowsPerPage];
        private readonly Button previous, next, back;
        private readonly Text pageNumber, status;
        private IReadOnlyList<ProfileAlbumEntries.Entry> entries;
        private int section, page;

        internal GameObject Panel { get; }
        internal Selectable First => tabs[0];

        private sealed class Row
        {
            internal RectTransform Root;
            internal Image Icon;
            internal Text Title, Body, Index, Facts;
        }

        internal static ProfileAlbumView Create(Transform canvas, GameObject home, GameObject creditsPanel,
            Action open, Action close)
        {
            Button[] homeButtons = home.GetComponentsInChildren<Button>(true);
            Button credits = FindHomeAction(homeButtons, "ShowCredits");
            Button quit = FindHomeAction(homeButtons, "Quit");
            if (credits == null || quit == null)
                return null;

            // Insert a fifth button without changing the existing panel or its prefab wiring.
            var creditRect = (RectTransform)credits.transform;
            var quitRect = (RectTransform)quit.transform;
            Vector2 previousQuit = quitRect.anchoredPosition;
            Button entry = UnityEngine.Object.Instantiate(credits, credits.transform.parent, false);
            entry.name = "Profile archive button";
            ((RectTransform)entry.transform).anchoredPosition = previousQuit;
            quitRect.anchoredPosition = previousQuit + (previousQuit - creditRect.anchoredPosition);
            Text label = entry.GetComponentInChildren<Text>(true);
            if (label != null)
                label.text = "Архив";
            entry.onClick = new Button.ButtonClickedEvent();
            entry.onClick.AddListener(() => open());

            Navigation navigation = credits.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnDown = entry;
            credits.navigation = navigation;
            navigation = entry.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = credits;
            navigation.selectOnDown = quit;
            entry.navigation = navigation;
            navigation = quit.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = entry;
            quit.navigation = navigation;

            Sprite paper = creditsPanel.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(image => image.name.EndsWith("paper", StringComparison.OrdinalIgnoreCase))?.sprite;
            return new ProfileAlbumView(canvas, label != null ? label.font : null, paper, close);
        }

        private ProfileAlbumView(Transform canvas, Font titleFont, Sprite sprite, Action close)
        {
            Font regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleFont = titleFont != null ? titleFont : regular;
            var panel = Rect("Archive panel", canvas);
            Panel = panel.gameObject;
            panel.SetAsLastSibling();
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, 566);
            Image background = Picture("Archive paper", panel, sprite, sprite != null ? Color.white : Paper);
            Fit(background.rectTransform);
            // Keeps textured paper subordinate to the type.
            Image wash = Picture("Archive paper wash", panel, null, new Color32(220, 199, 168, 205));
            Fit(wash.rectTransform);

            var heading = Label("Archive title", panel, titleFont, 46, Ink, TextAnchor.MiddleLeft);
            heading.text = "Архив";
            Place(heading.rectTransform, 24, 11, 360, 62);
            status = Label("Discoveries", panel, regular, 17, Faded, TextAnchor.MiddleRight);
            Place(status.rectTransform, 370, 23, 426, 40);

            float tabWidth = (Width - 48 - (tabs.Length - 1) * 6) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = Control(panel, regular, TabTitles[i], () => Open(index));
                Text label = tabs[i].GetComponentInChildren<Text>();
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 13;
                label.resizeTextMaxSize = label.fontSize;
                Place((RectTransform)tabs[i].transform, 24 + i * (tabWidth + 6), 82, tabWidth, 40);
            }

            for (int i = 0; i < rows.Length; i++)
            {
                var row = Rect("Archive card", panel);
                Place(row, 24, 139 + i * 64, Width - 48, 60);
                var fill = Picture("Background", row, null, new Color32(110, 67, 45, i % 2 == 0 ? (byte)31 : (byte)18));
                Fit(fill.rectTransform);
                var strip = Picture("Index paper", row, null, new Color32(101, 62, 46, 28));
                Place(strip.rectTransform, 6, 8, 43, 42);
                var icon = Picture("Item illustration", row, null, Color.white);
                icon.preserveAspect = true;
                Place(icon.rectTransform, 7, 9, 41, 40);
                var index = Label("Archive index", row, regular, 17, Faded, TextAnchor.MiddleCenter);
                Place(index.rectTransform, 6, 8, 43, 42);
                var title = Label("Title", row, regular, 19, Ink, TextAnchor.MiddleLeft);
                title.fontStyle = FontStyle.Bold;
                Place(title.rectTransform, 61, 4, Width - 120, 23);
                var body = Label("Description", row, regular, 15, Faded, TextAnchor.UpperLeft);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                Place(body.rectTransform, 61, 28, Width - 120, 31);
                var facts = Label("Encounter counts", row, regular, 14, Red, TextAnchor.MiddleRight);
                Place(facts.rectTransform, Width - 390, 4, 328, 23);
                rows[i] = new Row { Root = row, Index = index, Title = title, Body = body, Icon = icon, Facts = facts };
            }

            back = Control(panel, regular, "Назад", close);
            previous = Control(panel, regular, "Предыдущая", () => Turn(-1));
            next = Control(panel, regular, "Следующая", () => Turn(1));
            Place((RectTransform)back.transform, 24, 505, 142, 41);
            Place((RectTransform)previous.transform, 390, 505, 137, 41);
            Place((RectTransform)next.transform, 659, 505, 137, 41);
            pageNumber = Label("Page number", panel, regular, 16, Faded, TextAnchor.MiddleCenter);
            Place(pageNumber.rectTransform, 531, 505, 124, 41);
            panel.gameObject.SetActive(false);
        }

        internal void Refresh() => Open(section);

        private void Open(int index)
        {
            section = index;
            page = 0;
            entries = sections[index]();
            Draw();
        }

        private void Turn(int direction)
        {
            page = Mathf.Clamp(page + direction, 0, PageCount - 1);
            Draw();
            Selectable current = EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null
                ? EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>() : null;
            if (current != null && !current.IsInteractable())
                EventSystem.current.SetSelectedGameObject((direction > 0 && previous.interactable ? previous
                    : direction < 0 && next.interactable ? next : tabs[section]).gameObject);
        }

        private int PageCount => Mathf.Max(1, (entries.Count + RowsPerPage - 1) / RowsPerPage);

        private bool Revealed(ProfileAlbumEntries.Entry entry) => section == StatsSection ||
            (Categories[section] == null ? ProfileProgress.Awarded(entry.Id) :
                ProfileProgress.Has(entry.Discovery ?? Categories[section], entry.Id));

        private void Draw()
        {
            int known = entries.Count(Revealed);
            status.text = section == StatsSection ? "CHILDHOOD I" : $"{known} / {entries.Count} открыто";
            for (int i = 0; i < tabs.Length; i++)
            {
                var text = tabs[i].GetComponentInChildren<Text>();
                text.fontStyle = i == section ? FontStyle.Bold : FontStyle.Normal;
                text.color = i == section ? Red : Ink;
            }
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                int index = page * RowsPerPage + i;
                row.Root.gameObject.SetActive(index < entries.Count);
                if (index >= entries.Count)
                    continue;
                var entry = entries[index];
                bool revealed = Revealed(entry);
                var portrait = revealed ? entry.Icon : null;
                row.Icon.sprite = portrait;
                row.Icon.enabled = portrait != null;
                row.Index.text = section == StatsSection ? "•" : revealed ? (index + 1).ToString("00") : "?";
                row.Index.enabled = portrait == null;
                row.Title.text = revealed || Categories[section] == null ? entry.Title : "Не открыто";
                row.Title.color = revealed ? Ink : Faded;
                var count = section == 1 && revealed ? ProfileProgress.Statistics.Find(entry.Id) : null;
                string outcome = section == 1 && revealed && count == null
                    ? ProfileProgress.Has(entry.Discovery == "variant" ? "variant_defeated" : "defeated", entry.Id)
                        ? " · Побеждён" : " · Встречен" : string.Empty;
                row.Facts.gameObject.SetActive(count != null);
                if (count != null)
                {
                    row.Facts.text = count.boss
                        ? $"Бои {count.sightings} · Поб. {count.wins} · Пор. {count.losses} · Лучшее {ProfileAlbumEntries.FormatDuration(count.bestSeconds, "—")}"
                        : $"Встречи {count.sightings} · Победы {count.wins}";
                }
                Place(row.Title.rectTransform, 61, 4, count != null ? Width - 462 : Width - 120, 23);
                row.Body.text = revealed || Categories[section] == null ? entry.Body + outcome : "Эта страница пока пуста.";
                row.Body.color = revealed ? Ink : Faded;
            }
            previous.interactable = page > 0;
            next.interactable = page + 1 < PageCount;
            pageNumber.text = $"Лист {page + 1} / {PageCount}";
            for (int i = 0; i < tabs.Length; i++)
                Link(tabs[i], left: i > 0 ? tabs[i - 1] : null, right: i + 1 < tabs.Length ? tabs[i + 1] : null,
                    down: i < 2 ? back : previous.interactable ? previous : next.interactable ? next : back);
            Link(back, up: tabs[0], right: previous.interactable ? previous : next.interactable ? next : null);
            Link(previous, up: tabs[2], left: back, right: next.interactable ? next : null);
            Link(next, up: tabs[tabs.Length - 1], left: previous.interactable ? previous : back);
        }

        private static Button FindHomeAction(Button[] buttons, string method) => buttons.FirstOrDefault(b =>
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentMethodName(i) == method)
                    return true;
            return false;
        });

        private static void Link(Selectable item, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private static Button Control(RectTransform panel, Font font, string title, Action action)
        {
            var root = Rect(title, panel);
            var image = root.gameObject.AddComponent<Image>();
            image.color = new Color32(179, 146, 117, 255);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(246, 202, 169, 255);
            colors.selectedColor = new Color32(246, 202, 169, 255);
            colors.pressedColor = new Color32(158, 109, 84, 255);
            colors.disabledColor = new Color32(163, 147, 132, 190);
            button.colors = colors;
            var text = Label("Caption", root, font, 17, Ink, TextAnchor.MiddleCenter);
            text.text = title;
            Fit(text.rectTransform);
            button.onClick.AddListener(() => action());
            return button;
        }

        private static RectTransform Rect(string label, Transform parent)
        {
            var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image Picture(string label, RectTransform parent, Sprite sprite, Color color)
        {
            var image = Rect(label, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string label, RectTransform parent, Font font, int size, Color color,
            TextAnchor alignment)
        {
            var text = Rect(label, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        private static void Fit(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
