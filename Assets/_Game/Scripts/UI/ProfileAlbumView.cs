using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Core;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FamilyPortrait.UI
{
    // Reuses the existing menu's input, paper, type, and button styling; never touches scenes or run state.
    internal sealed class ProfileAlbumView
    {
        private const int RowsPerPage = 5, MemoriesSection = 3, StatsSection = 5;
        private const float Width = 900, Height = 570, Margin = 28;
        private static Color Ink => MenuPaper.Ink;
        private static Color Faded => MenuPaper.Muted;
        private static Color Red => MenuPaper.Accent;
        private static readonly string[] TabTitles = { "Предметы", "Бестиарий", "Комнаты", "Воспоминания", "Достижения", "Статистика" };
        private static readonly string[] Categories = { "item", "enemy", "room", "memory", null, null };
        private readonly Func<IReadOnlyList<ProfileAlbumEntries.Entry>>[] sections =
        {
            ProfileAlbumEntries.Items,
            () => ProfileAlbumEntries.Enemies,
            () => ProfileAlbumEntries.Rooms,
            ProfileAlbumEntries.Memories,
            () => ProfileAlbumEntries.Achievements,
            ProfileAlbumEntries.Statistics
        };

        private readonly Button[] tabs = new Button[TabTitles.Length];
        private readonly Row[] rows = new Row[RowsPerPage];
        private readonly Button previous, next, back, history;
        private readonly Text pageNumber, status;
        private IReadOnlyList<ProfileAlbumEntries.Entry> entries;
        private int section, page;
        private readonly CanvasGroup listGroup;
        private readonly RectTransform detail;
        private readonly Text detailTitle, detailBody;
        private readonly Image detailImage;
        private readonly Button detailBack, detailPlay;
        private readonly AudioSource memoryVoice;
        private readonly Transform playbackParent;
        private readonly CanvasGroup detailGroup;
        private readonly AudioMixerGroup transitionMusicOutput;
        private readonly Action<bool> setTransitionReplayActive;
        private string detailStory, detailTransitionId;
        private VideoClip detailTransitionClip;
        private int detailTransitionWidth, detailTransitionHeight;
        private bool replaying;
        private int replayEndedFrame = -1;
        private Button detailOrigin;

        internal GameObject Panel { get; }
        internal Selectable First => tabs[section];
        internal Selectable HistoryTarget => history;
        internal bool DetailOpen => detail.gameObject.activeSelf;

        private sealed class Row
        {
            internal RectTransform Root;
            internal Image Icon;
            internal Text Title, Body, Index, Facts;
            internal Button OpenDetail;
        }

        internal static ProfileAlbumView Create(Transform canvas, Font titleFont, Sprite paper,
            Action showHistory, Action hide, AudioMixerGroup sfx,
            AudioMixerGroup transitionMusicOutput = null, Action<bool> setTransitionReplayActive = null) =>
            new ProfileAlbumView(canvas, titleFont, paper, showHistory, hide, sfx, transitionMusicOutput,
                setTransitionReplayActive);

        private ProfileAlbumView(Transform canvas, Font titleFont, Sprite sprite,
            Action showHistory, Action close, AudioMixerGroup memoryOutput,
            AudioMixerGroup transitionMusicOutput, Action<bool> setTransitionReplayActive)
        {
            playbackParent = canvas;
            this.transitionMusicOutput = transitionMusicOutput;
            this.setTransitionReplayActive = setTransitionReplayActive;
            Font regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleFont = titleFont != null ? titleFont : regular;
            var panel = Rect("Archive panel", canvas);
            Panel = panel.gameObject;
            panel.SetAsLastSibling();
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(Width, Height);
            MenuPaper.Surface(panel, sprite);

            var listing = Rect("Archive list", panel);
            Fit(listing);
            listGroup = listing.gameObject.AddComponent<CanvasGroup>();

            AlbumKit.Scrap(listing, "Contact sheet", 107, -13, 648, 432, .75f);
            var heading = Label("Archive title", listing, titleFont, 46, Ink, TextAnchor.MiddleLeft);
            heading.text = "Архив";
            MenuPaper.Title(heading, titleFont);
            Place(heading.rectTransform, Margin, 12, 360, 58);
            history = Control(listing, regular, "История забегов", showHistory);
            Place((RectTransform)history.transform, Width - Margin - 172, 24, 172, 38);
            Place(Picture("Heading rule", listing, null, MenuPaper.Rule).rectTransform, Margin, 76, Width - 2 * Margin, 1);
            status = Label("Discoveries", listing, regular, 15, Faded, TextAnchor.MiddleLeft);
            Place(status.rectTransform, 177, 506, 200, 39);

            const float tabWidth = 196;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = Control(listing, regular, TabTitles[i], () => Open(index));
                Text label = tabs[i].GetComponentInChildren<Text>(true);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 13;
                label.resizeTextMaxSize = label.fontSize;
                Place((RectTransform)tabs[i].transform, 24 + i % 2 * 4, 101 + i * 65, tabWidth, 51);
                var emblem = AlbumKit.Paste(tabs[i].transform, "Section illustration", AlbumKit.Mark(22 + i),
                    -73, 1, 45, 45, i % 2 == 0 ? 8 : -6);
                emblem.preserveAspect = true;
                label.rectTransform.offsetMin = new Vector2(51, 0);
                label.rectTransform.offsetMax = new Vector2(-4, 0);
                label.font = AlbumKit.Art.hand;
                label.fontSize = label.resizeTextMaxSize = 25;
            }

            for (int i = 0; i < rows.Length; i++)
            {
                var row = Rect("Archive card", listing);
                Place(row, 272, 96 + i * 79, 579, 76);
                Place(Picture("Page rule", row, null, MenuPaper.Rule).rectTransform,
                    0, 74, 575, 3);
                var icon = Picture("Item illustration", row, null, Color.white);
                icon.preserveAspect = true;
                Place(icon.rectTransform, 0, 10, 52, 52);
                var index = Label("Archive index", row, regular, 17, Faded, TextAnchor.MiddleCenter);
                Place(index.rectTransform, 4, 10, 45, 51);
                var title = Label("Title", row, regular, 19, Ink, TextAnchor.MiddleLeft);
                title.fontStyle = FontStyle.Bold;
                Place(title.rectTransform, 61, 4, Width - 120, 23);
                var body = Label("Description", row, regular, 15, Faded, TextAnchor.UpperLeft);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                Place(body.rectTransform, 61, 28, Width - 120, 31);
                body.resizeTextForBestFit = true;
                body.resizeTextMinSize = 12;
                body.resizeTextMaxSize = 15;
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 12;
                title.resizeTextMaxSize = 20;
                var facts = Label("Encounter counts", row, regular, 14, Red, TextAnchor.MiddleRight);
                Place(facts.rectTransform, Width - 390, 4, 328, 23);
                int slot = i;
                var openMemory = Control(row, regular, "Открыть", () => OpenEntry(slot));
                Place((RectTransform)openMemory.transform, 474, 19, 102, 35);
                openMemory.gameObject.SetActive(false);
                rows[i] = new Row { Root = row, Index = index, Title = title, Body = body,
                    Icon = icon, Facts = facts, OpenDetail = openMemory };
            }

            back = Control(listing, regular, "Назад", close);
            previous = Control(listing, regular, "‹", () => Turn(-1));
            next = Control(listing, regular, "›", () => Turn(1));
            previous.name = "Предыдущая";
            next.name = "Следующая";
            Place((RectTransform)back.transform, Margin, 506, 122, 39);
            Place((RectTransform)previous.transform, Width - Margin - 178, 506, 44, 39);
            Place((RectTransform)next.transform, Width - Margin - 44, 506, 44, 39);
            pageNumber = Label("Page number", listing, regular, 15, Faded, TextAnchor.MiddleCenter);
            Place(pageNumber.rectTransform, Width - Margin - 130, 506, 82, 39);
            detail = Rect("Memory detail", panel);
            detailGroup = detail.gameObject.AddComponent<CanvasGroup>();
            Fit(detail);
            MenuPaper.Surface(detail, sprite);
            detailTitle = Label("Memory title", detail, regular, 34, Ink, TextAnchor.MiddleLeft);
            MenuPaper.Title(detailTitle, titleFont);
            Place(detailTitle.rectTransform, 32, 18, Width - 64, 58);
            detailImage = Picture("Memory print", detail, null, Color.white);
            detailImage.preserveAspect = true;
            Place(detailImage.rectTransform, 32, 89, Width - 64, 310);
            detailBody = Label("Memory text", detail, regular, 21, Ink, TextAnchor.MiddleCenter);
            detailBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailBack = Control(detail, regular, "Назад", () => CloseDetail());
            detailPlay = Control(detail, regular, "Воспроизвести", PlayMemory, primary: true);
            Place((RectTransform)detailBack.transform, 32, 500, 140, 43);
            Place((RectTransform)detailPlay.transform, Width - 224, 500, 192, 43);
            memoryVoice = detail.gameObject.AddComponent<AudioSource>();
            memoryVoice.playOnAwake = false;
            memoryVoice.spatialBlend = 0f;
            memoryVoice.outputAudioMixerGroup = memoryOutput;
            memoryVoice.volume = .72f;
            detail.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        internal void Refresh() => Open(section);

        internal bool CloseDetail()
        {
            if (!detail.gameObject.activeSelf)
                return false;

            // MainMenuController also sees Back; only the overlay advances/skips during replay.
            if (replaying || replayEndedFrame == Time.frameCount)
                return true;

            detailStory = detailTransitionId = null;
            detailTransitionClip = null;
            memoryVoice.Stop();
            memoryVoice.clip = null;
            detailImage.sprite = null;
            detail.gameObject.SetActive(false);
            listGroup.interactable = listGroup.blocksRaycasts = true;
            var target = detailOrigin != null && detailOrigin.gameObject.activeInHierarchy
                ? detailOrigin : tabs[section];
            detailOrigin = null;
            EventSystem.current?.SetSelectedGameObject(target.gameObject);
            return true;
        }

        private void OpenEntry(int slot)
        {
            int index = page * RowsPerPage + slot;
            if (index < 0 || index >= entries.Count)
                return;
            var entry = entries[index];
            if (!Revealed(entry))
                return;

            Sprite print = string.IsNullOrEmpty(entry.ImageResource)
                ? null : Resources.Load<Sprite>(entry.ImageResource);
            AudioClip clip = string.IsNullOrEmpty(entry.AudioResource)
                ? null : Resources.Load<AudioClip>(entry.AudioResource);
            bool story = section == MemoriesSection && entry.StoryId != null;
            bool transition = section == MemoriesSection && entry.TransitionClip != null;
            if (section != 1 && (section != MemoriesSection || print == null && clip == null && !story && !transition))
                return;

            detailOrigin = rows[slot].OpenDetail;
            detailStory = story ? entry.StoryId : null;
            detailTransitionId = transition ? entry.Id : null;
            detailTransitionClip = transition ? entry.TransitionClip : null;
            detailTransitionWidth = entry.TransitionWidth;
            detailTransitionHeight = entry.TransitionHeight;
            detailTitle.text = entry.Title;
            detailBody.text = section == 1 ? BestiaryDetails(entry) : entry.Body;
            detailBody.alignment = section == 1 ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter;
            detailImage.sprite = print;
            detailImage.enabled = print != null;
            if (section == 1)
                Place(detailBody.rectTransform, 48, 128, Width - 96, 290);
            else
                Place(detailBody.rectTransform, 48, print != null ? 405 : 190, Width - 96, 74);
            memoryVoice.clip = clip;
            bool canPlay = clip != null || story || transition;
            detailPlay.gameObject.SetActive(canPlay);
            Link(detailBack, right: canPlay ? detailPlay : null);
            Link(detailPlay, left: detailBack);
            listGroup.interactable = listGroup.blocksRaycasts = false;
            detail.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject((canPlay ? detailPlay : detailBack).gameObject);
        }

        private string BestiaryDetails(ProfileAlbumEntries.Entry entry)
        {
            var count = ProfileProgress.Statistics.Find(entry.Id);
            var lines = new List<string> { entry.Body };
            if (count != null)
            {
                lines.Add($"Встречи: {count.sightings}   Победы: {count.wins}");
                if (count.boss)
                    lines.Add($"Поражения: {count.losses}   Лучшее время: {ProfileAlbumEntries.FormatDuration(count.bestSeconds, "—")}");
            }
            string marks = DifficultyMarks(entry, true);
            if (!string.IsNullOrEmpty(marks))
                lines.Add($"Победы по сложности: {marks}");
            return string.Join("\n\n", lines);
        }

        private void PlayMemory()
        {
            if (!detail.gameObject.activeInHierarchy || replaying || replayEndedFrame == Time.frameCount)
                return;
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (detailStory != null)
            {
                if (!ChildhoodIIStory.Discovered(detailStory))
                    return;

                BeginReplay();
                if (!ChildhoodIIStoryPlayer.TryPlay(playbackParent, detailStory, EndReplay, EndReplay))
                    EndReplay();
                return;
            }
            if (detailTransitionClip != null && FloorTransitionCatalog.Discovered(detailTransitionId))
            {
                BeginReplay();
                setTransitionReplayActive?.Invoke(true);
                if (!FloorTransitionPlayer.TryPlay(playbackParent, detailTransitionClip, FloorTransitionCatalog.Music,
                    null, null, transitionMusicOutput, null, EndTransitionReplay, EndTransitionReplay,
                    detailTransitionWidth, detailTransitionHeight))
                {
                    EndTransitionReplay();
                    detailBody.text = "Не удалось воспроизвести заставку.";
                }
                return;
            }
#endif
            if (memoryVoice.clip == null)
                return;

            memoryVoice.Stop();
            memoryVoice.Play();
        }

        private void BeginReplay()
        {
            replaying = true;
            detailGroup.interactable = detailGroup.blocksRaycasts = false;
        }

        private void EndTransitionReplay()
        {
            if (!replaying)
                return;
            setTransitionReplayActive?.Invoke(false);
            EndReplay();
        }

        private void EndReplay()
        {
            replaying = false;
            replayEndedFrame = Time.frameCount;
            if (detail == null)
                return;
            detailGroup.interactable = detailGroup.blocksRaycasts = true;
            if (detail.gameObject.activeInHierarchy)
                EventSystem.current?.SetSelectedGameObject(detailPlay.gameObject);
        }

        private void Open(int index)
        {
            if (section != index) PageTurn.Flip(Panel, index - section);
            section = index;
            page = 0;
            entries = sections[index]();
            Draw();
        }

        private void Turn(int direction)
        {
            PageTurn.Flip(Panel, direction);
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

        private bool Revealed(ProfileAlbumEntries.Entry entry)
        {
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (section == MemoriesSection && entry.StoryId != null)
                return ChildhoodIIStory.Discovered(entry.StoryId);
            if (section == MemoriesSection && entry.TransitionClip != null)
                return FloorTransitionCatalog.Discovered(entry.Id);
#endif
            return section == StatsSection || (Categories[section] == null ? ProfileProgress.Awarded(entry.Id) :
                ProfileProgress.Has(entry.Discovery ?? Categories[section], entry.Id));
        }

        private string DifficultyMarks(ProfileAlbumEntries.Entry entry, bool revealed)
        {
            if (!revealed)
                return null;
            bool normal, hard;
            if (section == 0)
            {
                if (entry.Discovery == ProgressBook.HardTrophyCategory)
                    return "Трофей · высокая";
                if (entry.Discovery != null)
                    return null;
                normal = ProfileProgress.HasDifficultyItemMark(RunDifficulty.Normal, entry.Id);
                hard = ProfileProgress.HasDifficultyItemMark(RunDifficulty.Hard, entry.Id);
            }
            else if (section == 1 && entry.Discovery != "variant")
            {
                normal = ProfileProgress.HasDifficultyBossMark(RunDifficulty.Normal, entry.Id);
                hard = ProfileProgress.HasDifficultyBossMark(RunDifficulty.Hard, entry.Id);
            }
            else
                return null;
            return normal ? hard ? "Обычная · Высокая" : "Обычная"
                : hard ? "Высокая" : null;
        }

        private void Draw()
        {
            int known = entries.Count(Revealed);
            status.text = section == StatsSection ? "" : $"{known} из {entries.Count}";
            for (int i = 0; i < tabs.Length; i++)
            {
                var text = tabs[i].GetComponentInChildren<Text>(true);
                MenuPaper.Button(tabs[i], text, primary: i == section);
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
                row.Icon.sprite = portrait ? portrait : !revealed ? AlbumKit.Mark(34) : null;
                row.Icon.color = !revealed ? new Color(1, 1, 1, .6f) : Color.white;
                row.Icon.rectTransform.localRotation = Quaternion.Euler(0, 0, (index % 3 - 1) * 6);
                row.Icon.enabled = row.Icon.sprite != null;
                row.Index.text = section == StatsSection ? "·" : revealed ? (index + 1).ToString("00") : "—";
                row.Index.enabled = !row.Icon.enabled;
                row.Title.text = revealed || Categories[section] == null ? entry.Title : "Не открыто";
                row.Title.color = revealed ? Ink : Faded;
                var count = section == 1 && revealed ? ProfileProgress.Statistics.Find(entry.Id) : null;
                string outcome = section == 1 && revealed && count == null
                    ? ProfileProgress.Has(entry.Discovery == "variant" ? "variant_defeated" : "defeated", entry.Id)
                        ? " · Побеждён" : " · Встречен" : string.Empty;
                string difficulty = DifficultyMarks(entry, revealed);
                string facts = difficulty ?? (count != null ?
                    count.wins > 0 ? $"Побед: {count.wins}" : $"Встреч: {count.sightings}" : null);
                bool hasFacts = !string.IsNullOrEmpty(facts);
                row.Facts.gameObject.SetActive(hasFacts);
                row.Facts.text = facts;
                bool hasMedia = section == MemoriesSection && revealed &&
                    (entry.StoryId != null || entry.TransitionClip != null ||
                        !string.IsNullOrEmpty(entry.ImageResource) || !string.IsNullOrEmpty(entry.AudioResource));
                bool hasDetail = hasMedia || section == 1 && revealed;
                row.OpenDetail.gameObject.SetActive(hasDetail);
                float bodyWidth = hasDetail ? 400 : 510;
                Place(row.Title.rectTransform, 61, 4, hasFacts ? bodyWidth - 151 : bodyWidth, 26);
                Place(row.Facts.rectTransform, 61 + bodyWidth - 149, 4, 149, 24);
                Place(row.Body.rectTransform, 61, 31, bodyWidth, 40);
                row.Body.text = revealed || Categories[section] == null ? entry.Body + outcome : "";
                row.Body.color = revealed ? Ink : Faded;
            }
            previous.interactable = page > 0;
            next.interactable = page + 1 < PageCount;
            bool multiplePages = PageCount > 1;
            previous.gameObject.SetActive(multiplePages);
            next.gameObject.SetActive(multiplePages);
            pageNumber.gameObject.SetActive(multiplePages);
            pageNumber.text = $"Лист {page + 1} / {PageCount}";
            var entryActions = rows.Where(row => row.Root.gameObject.activeSelf &&
                row.OpenDetail.gameObject.activeSelf).Select(row => row.OpenDetail).ToArray();
            var pager = previous.interactable ? previous : next.interactable ? next : back;
            for (int i = 0; i < entryActions.Length; i++)
                Link(entryActions[i], up: i == 0 ? tabs[section] : entryActions[i - 1],
                    down: i + 1 < entryActions.Length ? entryActions[i + 1] : pager, left: tabs[section]);

            for (int i = 0; i < tabs.Length; i++)
                Link(tabs[i], up: i == 0 ? history : tabs[i - 1],
                    right: entryActions.Length > 0 ? entryActions[0] : pager,
                    down: i + 1 < tabs.Length ? tabs[i + 1] : back);
            Link(history, down: entryActions.Length > 0 ? entryActions[0] : tabs[section], left: tabs[section]);
            var lastEntry = entryActions.LastOrDefault();
            Link(back, up: tabs[tabs.Length - 1],
                right: previous.interactable ? previous : next.interactable ? next : null);
            Link(previous, up: lastEntry != null ? lastEntry : tabs[2],
                left: back, right: next.interactable ? next : null);
            Link(next, up: lastEntry != null ? lastEntry : tabs[tabs.Length - 1],
                left: previous.interactable ? previous : back);
        }

        private static void Link(Selectable item, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        private static Button Control(RectTransform panel, Font font, string title, Action action, bool primary = false)
        {
            var root = Rect(title, panel);
            var image = root.gameObject.AddComponent<Image>();
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = Label("Caption", root, font, 17, Ink, TextAnchor.MiddleCenter);
            text.text = title;
            Fit(text.rectTransform);
            MenuPaper.Button(button, text, primary);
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
            image.sprite = label.EndsWith("rule", StringComparison.Ordinal) ? AlbumKit.Art.scratch : sprite;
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
