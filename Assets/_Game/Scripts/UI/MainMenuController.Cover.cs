using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    public sealed partial class MainMenuController
    {
        private GameObject modesPanel;
        private Button modesEntry, archiveEntry, challengeEntry, dailyEntry, settingsEntry, exitEntry, creditsEntry;
        private Button firstMode, lastModeFocus;

        private void BuildCover()
        {
            Font body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var authoredButtons = home.GetComponentsInChildren<Button>(true);
            foreach (var button in authoredButtons)
            {
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    switch (button.onClick.GetPersistentMethodName(i))
                    {
                        case nameof(ShowSettings): settingsEntry = button; break;
                        case nameof(Quit): exitEntry = button; break;
                        case nameof(ShowCredits): button.gameObject.SetActive(false); break;
                    }
            }

            var homeRoot = home.transform;
            // Keep the artwork; use the existing subtitle space for a single edition/version mark.
            MenuPaper.Title(homeRoot.Find("Title line 1")?.GetComponent<Text>());
            MenuPaper.Title(homeRoot.Find("Title line 2")?.GetComponent<Text>());
            if (homeRoot.Find("Tagline")?.GetComponent<Text>() is Text edition)
            {
                edition.gameObject.name = "Demo version";
                edition.gameObject.SetActive(true);
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
                edition.text = $"CHILDHOOD DEMO   ·   v{Application.version}";
#else
                edition.text = $"SCHOOL I PREVIEW   ·   v{Application.version}";
#endif
                edition.font = body;
                edition.fontStyle = FontStyle.Normal;
                edition.fontSize = 17;
                edition.resizeTextMinSize = 12;
                edition.resizeTextMaxSize = 17;
                edition.alignment = TextAnchor.MiddleLeft;
                edition.color = MenuPaper.Muted;
                edition.raycastTarget = false;
            }
            if (MenuPaper.FindSheet(home) is Image cover)
                cover.color = new Color32(233, 217, 193, 255);
            if (homeRoot.Find("Album / Red headphones") is RectTransform headphones)
            {
                headphones.anchoredPosition = new Vector2(400, -236);
                headphones.sizeDelta = new Vector2(92, 98);
            }

            modesEntry = MenuPaper.Action(homeRoot, "Modes menu button", "Режимы", body, ShowModes);
            archiveEntry = MenuPaper.Action(homeRoot, "Profile archive button", "Архив", body, ShowArchive);
            modesEntry.gameObject.SetActive(firstMode != null);
            archiveEntry.gameObject.SetActive(archive != null);
            LayoutCover();
        }

        private void LayoutCover()
        {
            if (firstHomeControl is not Button newGame)
                return;
            var rows = new List<Button>();
            if (continueRun != null && continueRun.gameObject.activeSelf)
                rows.Add(continueRun);
            rows.Add(newGame);
            if (modesEntry != null && modesEntry.gameObject.activeSelf)
                rows.Add(modesEntry);
            if (archiveEntry != null && archiveEntry.gameObject.activeSelf)
                rows.Add(archiveEntry);

            var panel = home.GetComponent<MenuPanel>();
            for (int i = 0; i < rows.Count; i++)
            {
                Button button = rows[i];
                bool primary = button == continueRun && button.interactable ||
                    button == newGame && (continueRun == null || !continueRun.interactable);
                PlaceCover(button, panel, 0, -6 - i * 53f, 351, 45, primary);
            }

            PlaceCover(settingsEntry, panel, 0, -230, 160, 39);
            PlaceCover(exitEntry, panel, 169, -230, 117, 39);
            var navigable = rows.FindAll(b => b.interactable);
            if (navigable.Count == 0)
                return;
            for (int i = 0; i < navigable.Count; i++)
                MenuPaper.Link(navigable[i], i > 0 ? navigable[i - 1] : null,
                    i + 1 < navigable.Count ? navigable[i + 1] : settingsEntry);
            MenuPaper.Link(settingsEntry, navigable[navigable.Count - 1], right: exitEntry);
            MenuPaper.Link(exitEntry, navigable[navigable.Count - 1], left: settingsEntry);
        }

        private static void PlaceCover(Button button, MenuPanel animation, float x, float y, float width,
            float height, bool primary = false)
        {
            if (button == null)
                return;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(width, height);
            var position = new Vector2(x, y);
            if (animation == null)
                rect.anchoredPosition = position;
            else
                animation.PlaceRow(rect, position);

            var caption = button.GetComponentInChildren<Text>(true);
            if (caption != null)
            {
                var label = caption.rectTransform;
                label.anchorMin = Vector2.zero;
                label.anchorMax = Vector2.one;
                label.offsetMin = new Vector2(15, 1);
                label.offsetMax = new Vector2(-12, -1);
                caption.alignment = TextAnchor.MiddleLeft;
                caption.fontSize = 25;
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 16;
                caption.resizeTextMaxSize = 25;
            }
            // The authored inset was driven by MenuButtonFX and is replaced by the common color state.
            foreach (Transform child in rect)
                if (child.name.StartsWith("Inset", System.StringComparison.Ordinal))
                    child.gameObject.SetActive(false);
            MenuPaper.Button(button, caption, primary);
        }

        private void BuildModes(Font headingFont, Sprite paper)
        {
            var rect = (RectTransform)new GameObject("Modes panel", typeof(RectTransform)).transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = new Vector2(620, 408);
            modesPanel = rect.gameObject;
            MenuPaper.Surface(rect, paper);
            Font body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MenuPaper.Title(MenuPaper.Text(rect, "Heading", "Режимы", body, 49, 32, 14, 540, 63), headingFont);
            MenuPaper.Line(rect, 33, 87, 554);

            challengeEntry = MenuPaper.Action(rect, "Challenges menu button", "Испытания     ›", body, ShowChallenges);
            dailyEntry = MenuPaper.Action(rect, "Daily run menu button", "Ежедневный забег     ›", body, ShowDailyRun);
            var back = MenuPaper.Action(rect, "Modes back", "Назад", body, Back);
            PlaceMode(challengeEntry, 117, 554, 53);
            PlaceMode(dailyEntry, 184, 554, 53);
            PlaceMode(back, 329, 145, 42);

            challengeEntry.gameObject.SetActive(challenges != null);
            dailyEntry.gameObject.SetActive(dailyMenu != null);
            firstMode = challenges != null ? challengeEntry : dailyMenu != null ? dailyEntry : null;
            var last = dailyMenu != null ? dailyEntry : challengeEntry;
            MenuPaper.Link(challengeEntry, down: dailyMenu != null ? dailyEntry : back);
            MenuPaper.Link(dailyEntry, challenges != null ? challengeEntry : null, back);
            MenuPaper.Link(back, last);
            modesPanel.SetActive(false);
        }

        private static void PlaceMode(Button button, float y, float width, float height)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(33, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void ShowModes()
        {
            if (firstMode != null)
                Show(modesPanel, firstMode, true);
        }

        private void OpenModePage(GameObject page, Selectable selected, Button entry)
        {
            lastModeFocus = entry;
            if (currentPanel == home && EventSystem.current != null && modesEntry != null)
                EventSystem.current.SetSelectedGameObject(modesEntry.gameObject);
            Show(page, selected, true);
        }

        private void StyleSettingsPages(Font font, Button back, Button controls, Button accessibility)
        {
            foreach (GameObject page in new[] { settingsPanel, creditsPanel })
            {
                if (MenuPaper.FindSheet(page) is Image sheet)
                    sheet.color = new Color32(233, 217, 193, 255);
                MenuPaper.Title(page.transform.Find("Heading")?.GetComponent<Text>(), font);
            }
            if (back != null)
            {
                Font body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var panel = settingsPanel.GetComponent<MenuPanel>();
                creditsEntry = MenuPaper.Action(settingsPanel.transform, "Settings credits", "Авторы", body, ShowCredits);
                PlaceCover(controls, panel, 0, -238, 139, 43);
                PlaceCover(creditsEntry, panel, 148, -238, 102, 43);
                PlaceCover(back, panel, 259, -238, 111, 43);

                Selectable lastSetting = (Selectable)accessibility ?? fullScreen;
                MenuPaper.Link(controls, lastSetting, right: creditsEntry);
                MenuPaper.Link(creditsEntry, lastSetting, left: controls, right: back);
                MenuPaper.Link(back, lastSetting, left: creditsEntry);
                var nav = lastSetting.navigation;
                nav.selectOnDown = (Selectable)controls ?? creditsEntry;
                lastSetting.navigation = nav;
            }
            if (creditsPanel.transform.Find("Project")?.GetComponent<Text>() is Text creditsProject)
                creditsProject.text = "FAMILY PORTRAIT — CHILDHOOD Demo";
            if (firstCreditsControl is Button creditsBack)
                MenuPaper.Button(creditsBack, creditsBack.GetComponentInChildren<Text>(true));
        }
    }
}
