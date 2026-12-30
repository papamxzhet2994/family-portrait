using System.Collections.Generic;
using FamilyPortrait.Progression;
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

        private Image binding, shade;
        [SerializeField] private Material albumLamp;
        private Material coverLight;
        private RectTransform headphones;
        private float nextDrift;

        private void ArrangeBook()
        {
            GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            transform.Find("Family print")?.gameObject.SetActive(false);
            transform.Find("Side gradient")?.gameObject.SetActive(false);
            binding = MenuPaper.FindSheet(home);
            binding.transform.SetParent(transform, false);
            binding.transform.SetAsFirstSibling();
            var desk = AlbumKit.Paste(transform, "Desktop", AlbumKit.Art.leaf, 0, 0, 120, 120);
            desk.rectTransform.anchorMin = Vector2.zero;
            desk.rectTransform.anchorMax = Vector2.one;
            desk.color = new Color32(40, 31, 29, 255);
            desk.transform.SetAsFirstSibling();
            binding.sprite = AlbumKit.Art.spread;
            if (albumLamp)
            {
                coverLight = new Material(albumLamp);
                coverLight.SetFloat("_Strength",AccessibilitySettings.EffectsIntensity);
                binding.material = coverLight;
            }
            binding.color = Color.white;
            binding.raycastTarget = false;
            var frame = binding.rectTransform;
            frame.pivot = frame.anchorMin = frame.anchorMax = Vector2.one * .5f;
            frame.sizeDelta = new Vector2(1600, 900);
            frame.anchoredPosition = Vector2.zero;
            frame.localRotation = Quaternion.identity;
            frame.localScale = Vector3.one;
            shade = AlbumKit.Paste(transform,"Lamp shade",null,0,0,0,0);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.transform.SetSiblingIndex(2);
            shade.color = new Color32(18, 11, 10, 168);
            foreach (var page in new[] { home, settingsPanel, creditsPanel })
            {
                var rect = (RectTransform)page.transform;
                rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
                rect.anchoredPosition = new Vector2(page == home ? 147 : 170, 0);
                if (page != home)
                {
                    MenuPaper.FindSheet(page).gameObject.SetActive(false);
                    rect.localScale = Vector3.one * 1.18f;
                }
                page.AddComponent<PageTurn>();
            }
            foreach (var slider in settingsPanel.GetComponentsInChildren<Slider>(true))
                AlbumKit.StyleSlider(slider);
            var menu = home.GetComponent<MenuPanel>();
            AlbumKit.Paste(settingsPanel.transform, "Sound", AlbumKit.Mark(33), 366, 207, 100, 100, 9);
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            AlbumKit.Paste(creditsPanel.transform, "Family sketch", AlbumKit.Mark(35), 185, -100, 133, 133, 7);
#else
            AlbumKit.Paste(creditsPanel.transform, "Family sketch", AlbumKit.Mark(35), 337, -189, 133, 133, 7);
#endif
            foreach (Transform child in home.transform)
            {
                if (child.name == "Rust rule") child.gameObject.SetActive(false);
                if (child.name == "Album / Red headphones") headphones = (RectTransform)child;
            }
            if (headphones)
            {
                headphones.sizeDelta = new Vector2(128, 136);
                menu.PlaceRow(headphones, new Vector2(483, -228));
            }
            for (int i = 0; i < 2; i++)
            {
                var title = home.transform.Find("Title line " + (i + 1)).GetComponent<Text>();
                title.fontSize = title.resizeTextMaxSize = i == 0 ? 103 : 108;
                title.color = i == 0 ? MenuPaper.Ink : MenuPaper.Accent;
                title.alignment = TextAnchor.MiddleLeft;
                title.rectTransform.sizeDelta = new Vector2(545, 150);
                title.transform.localRotation = Quaternion.Euler(0,0, i == 0 ? 3f : -2f);
                menu.PlaceRow(title.rectTransform, new Vector2(i == 0 ? 5 : 28, 303 - i * 90));
            }
            var line = MenuPaper.Text(home.transform, "Family saying", "У нас была нормальная семья",
                AlbumKit.Art.hand, 33, 0, 0, 520, 48);
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = Vector2.one * .5f;
            line.rectTransform.anchoredPosition = new Vector2(19, 150);
            var strike = AlbumKit.Paste(home.transform, "Crossed out", AlbumKit.Art.scratch, 229, 126, 154, 19, -3);
            strike.color = MenuPaper.Accent;
            if (ProfileProgress.KnownMemories > 0)
                AlbumKit.Paste(home.transform, "Remembered", AlbumKit.Mark(3), -251, -166, 87, 87, -13);
            if (ProfileProgress.KnownSecrets > 0)
                AlbumKit.Paste(home.transform, "At the door", AlbumKit.Mark(21), -710, 272, 145, 145, 9);
        }

        private void Drift()
        {
            if (Time.unscaledTime < nextDrift || !binding) return;
            nextDrift = Time.unscaledTime + .095f;
            float amount = AccessibilitySettings.EffectsIntensity;
            if (coverLight) coverLight.SetFloat("_Strength",amount);
            float phase = Time.unscaledTime;
            if (headphones && currentPanel == home)
                headphones.localRotation = Quaternion.Euler(0, 0, -10 + amount * 1.8f * Mathf.Sin(phase * 2));
            float light = 1 - .025f * amount * AccessibilitySettings.FlashIntensity * (.5f + .5f * Mathf.Sin(phase * 1.4f));
            binding.color = new Color(light, light, light, 1);
        }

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
            ArrangeBook();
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
            var version = homeRoot.Find("Demo version").GetComponent<Text>();
            home.GetComponent<MenuPanel>().PlaceRow(version.rectTransform, new Vector2(12, -335));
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
                PlaceCover(button, panel, 6 + (i % 2) * 11, 41 - i * 70f, 390, 62, primary);
                CoverInk(button, 46);
            }

            PlaceCover(settingsEntry, panel, 0, -258, 183, 50);
            CoverInk(settingsEntry, 35);
            PlaceCover(exitEntry, panel, 196, -258, 140, 50);
            CoverInk(exitEntry, 35);
            var navigable = rows.FindAll(b => b.interactable);
            if (navigable.Count == 0)
                return;
            for (int i = 0; i < navigable.Count; i++)
                MenuPaper.Link(navigable[i], i > 0 ? navigable[i - 1] : null,
                    i + 1 < navigable.Count ? navigable[i + 1] : settingsEntry);
            MenuPaper.Link(settingsEntry, navigable[navigable.Count - 1], right: exitEntry);
            MenuPaper.Link(exitEntry, navigable[navigable.Count - 1], left: settingsEntry);
        }

        private static void CoverInk(Button button, int size)
        {
            var text = button.GetComponentInChildren<Text>(true);
            text.font = AlbumKit.Art.hand;
            text.fontSize = text.resizeTextMaxSize = size;
            text.fontStyle = FontStyle.Normal;
            var colors = button.colors;
            if (colors.normalColor.a < .5f) colors.normalColor = Color.clear;
            button.colors = colors;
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
            AlbumKit.Paste(rect, "Challenge seal", AlbumKit.Mark(29), 213, 59, 49, 49, -10);
            AlbumKit.Paste(rect, "Clock", AlbumKit.Mark(28), 213, -8, 49, 49, 9);
            AlbumKit.Paste(rect, "Crossed door", AlbumKit.Mark(21), 195, -119, 112, 115, -12);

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

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        private void AddCampaignMusicCredits()
        {
            // Leave all existing environment and font attributions intact.
            var existing = creditsPanel.transform.Find("Album / Attribution") as RectTransform;
            if (existing != null)
            {
                existing.anchoredPosition = new Vector2(0, 44);
                existing.sizeDelta = new Vector2(398, 80);
            }
            var music = MenuPaper.Text(creditsPanel.transform, "Campaign music credits",
                "CHILDHOOD II — Scott Buckley: Vengeance\n" +
                "scottbuckley.com.au\n" +
                "SCHOOL I — Kevin MacLeod (incompetech.com)\n" +
                "Night of Chaos · Simplex · Noise Attack\n" +
                "CC BY 4.0 · creativecommons.org/licenses/by/4.0/\n" +
                "Для игры: фрагменты, громкость и зацикливание.",
                Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 15, 0, 0, 410, 126);
            var rect = music.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, .5f);
            rect.pivot = new Vector2(0f, .5f);
            rect.anchoredPosition = new Vector2(0, -69);
            music.color = MenuPaper.Muted;
        }
#endif

        private void AddSonyaModelCredits()
        {
            // The authored GameObject has a literal slash in its name. Transform.Find treats it as a hierarchy path.
            var label = System.Array.Find(creditsPanel.GetComponentsInChildren<Text>(true), t => t.name == "Album / Attribution");
            if (label == null) return;
            var attribution = label.rectTransform;
            attribution.anchoredPosition = new Vector2(0, 47);
            attribution.sizeDelta = new Vector2(410, 98);
            label.fontSize = 12;
            label.text += "\nSonya: MakeHuman Community (CC0)" +
                "\nHooded Sweat Jacket 1 - Elvaerwyn (modified)" +
                "\nCC BY 2.5 SE: creativecommons.org/licenses/by/2.5/se/" +
                "\nmakehumancommunity.org/node/1450";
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
            {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
                creditsProject.text = "FAMILY PORTRAIT — CHILDHOOD Demo";
#else
                creditsProject.text = "FAMILY PORTRAIT — SCHOOL I";
#endif
            }
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            AddCampaignMusicCredits();
#endif
            AddSonyaModelCredits();
            if (firstCreditsControl is Button creditsBack)
                MenuPaper.Button(creditsBack, creditsBack.GetComponentInChildren<Text>(true));
        }
    }
}
