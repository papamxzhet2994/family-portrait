using System.Linq;
using FamilyPortrait.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    internal sealed class PrototypeUI
    {
        private static readonly Color Ink = PrototypeArt.Hex("#171916");
        private static readonly Color WarmPaper = PrototypeArt.Hex("#E4D6BA");
        private static readonly Color MutedPaper = PrototypeArt.Hex("#C0B19A");
        private static readonly Color Rust = PrototypeArt.Hex("#CA7058");
        private readonly Font font;
        private readonly GameObject buttonPrefab;

        public PrototypeUI()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string path = $"{InitialPrototypeBuilder.Root}/Prefabs/UI/Walnut Button.prefab";
            buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (buttonPrefab != null)
                return;

            RectTransform root = Region(null, "Walnut button", Vector2.zero, Vector2.zero, new Vector2(280, 50));
            var image = Image(root, Ink);
            var button = root.gameObject.AddComponent<Button>();
            Style(button, image);
            RectTransform accent = Region(root, "Inset · red", new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(3, 25));
            Image(accent, Rust, false);
            RectTransform caption = Region(root, "Caption", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(244, 46));
            Label(caption, "Кнопка", 24, WarmPaper, TextAnchor.MiddleLeft);
            buttonPrefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            Object.DestroyImmediate(root.gameObject);
        }

        public RectTransform CanvasFor(string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            const string inputPath = "Assets/InputSystem_Actions.inputactions";
            InputActionReference[] references = AssetDatabase.LoadAllAssetsAtPath(inputPath)
                .OfType<InputActionReference>()
                .Where(reference => (reference.hideFlags & HideFlags.HideInHierarchy) == 0).ToArray();
            InputActionReference Action(string action) =>
                references.Single(reference => reference.action.actionMap.name == "UI" && reference.action.name == action);

            var events = new GameObject("Input System UI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = events.GetComponent<InputSystemUIInputModule>();
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
            module.move = Action("Navigate");
            module.submit = Action("Submit");
            module.cancel = Action("Cancel");
            module.point = Action("Point");
            module.leftClick = Action("Click");
            module.rightClick = Action("RightClick");
            module.middleClick = Action("MiddleClick");
            module.scrollWheel = Action("ScrollWheel");
            module.trackedDevicePosition = Action("TrackedDevicePosition");
            module.trackedDeviceOrientation = Action("TrackedDeviceOrientation");
            return (RectTransform)root.transform;
        }

        public SceneTransition Curtain(RectTransform canvas)
        {
            RectTransform screen = Stretch(canvas, "Fade to black");
            Image(screen, Color.black);
            var group = screen.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            var flow = screen.gameObject.AddComponent<SceneTransition>();
            InitialPrototypeBuilder.Configure(flow, ("curtain", group));
            return flow;
        }

        public void MenuBackdrop(RectTransform canvas, Texture2D gradient)
        {
            var shade = Stretch(canvas, "Side gradient").gameObject.AddComponent<RawImage>();
            shade.texture = gradient;
            shade.raycastTarget = false;
        }

        public void MainTitle(RectTransform panel)
        {
            var top = Label(Region(panel, "Title line 1", new Vector2(0, 0.5f), new Vector2(0, 251), new Vector2(600, 110)),
                "FAMILY", 96, WarmPaper, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bottom = Label(Region(panel, "Title line 2", new Vector2(0, 0.5f), new Vector2(-4, 156), new Vector2(620, 118)),
                "PORTRAIT", 100, WarmPaper, TextAnchor.MiddleLeft, FontStyle.Bold);
            foreach (Text label in new[] { top, bottom })
            {
                var outline = label.gameObject.AddComponent<Shadow>();
                outline.effectColor = new Color(0.24f, 0.11f, 0.075f, 0.82f);
                outline.effectDistance = new Vector2(2, -3);
            }

            Image(Region(panel, "Rust rule", new Vector2(0, 0.5f), new Vector2(1, 81), new Vector2(53, 3)), Rust, false);
            Label(Region(panel, "Tagline", new Vector2(0, 0.5f), new Vector2(0, 49), new Vector2(520, 40)),
                "У нас была нормальная семья", 22, MutedPaper, TextAnchor.MiddleLeft);
        }

        public Button Button(RectTransform parent, string title, Vector2 anchor, Vector2 position, float width = 266f)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, parent);
            instance.name = title;
            var rect = (RectTransform)instance.transform;
            Place(rect, anchor, position, new Vector2(width, 50));
            Text caption = instance.GetComponentInChildren<Text>();
            caption.text = title;
            ((RectTransform)caption.transform).sizeDelta = new Vector2(width - 34, 46);
            return instance.GetComponent<Button>();
        }

        public void PanelHeading(RectTransform panel, string title)
        {
            Label(Region(panel, "Heading", new Vector2(0, 0.5f), new Vector2(0, 232), new Vector2(660, 72)),
                title, 54, WarmPaper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Image(Region(panel, "Rust rule", new Vector2(0, 0.5f), new Vector2(1, 183), new Vector2(53, 3)), Rust, false);
        }

        public Slider Volume(RectTransform parent, string title, float y)
        {
            var label = Region(parent, title, new Vector2(0, 0.5f), new Vector2(0, y + 25), new Vector2(380, 30));
            Label(label, title, 21, WarmPaper, TextAnchor.MiddleLeft);
            RectTransform row = Region(parent, title + " slider", new Vector2(0, 0.5f), new Vector2(0, y), new Vector2(330, 29));
            Image(row, Color.clear);
            RectTransform track = Region(row, "Track", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(326, 7));
            Image(track, PrototypeArt.Hex("#51463B"), false);
            RectTransform fill = Stretch(track, "Fill");
            Image(fill, Rust, false);
            RectTransform handleTrack = Stretch(row, "Handle travel");
            handleTrack.offsetMin = new Vector2(8, 0);
            handleTrack.offsetMax = new Vector2(-8, 0);
            RectTransform handle = Region(handleTrack, "Handle", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(15, 21));
            Image(handle, WarmPaper, false);

            var slider = row.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            Style(slider, handle.GetComponent<Image>(), true);
            return slider;
        }

        public Toggle FullScreen(RectTransform parent, float y, out Text state) =>
            SettingsToggle(parent, "Полноэкранный режим", y, out state);

        public Toggle SettingsToggle(RectTransform parent, string text, float y, out Text state)
        {
            RectTransform row = Region(parent, text, new Vector2(0, 0.5f),
                new Vector2(0, y), new Vector2(330, 48));
            Image background = Image(row, Ink);
            var title = Region(row, "Label", new Vector2(0, 0.5f), new Vector2(17, 0), new Vector2(254, 44));
            Label(title, text, 20, WarmPaper, TextAnchor.MiddleLeft);
            var indicator = Region(row, "State", new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(64, 42));
            state = Label(indicator, "ВЫКЛ", 16, Rust, TextAnchor.MiddleRight, FontStyle.Bold);
            Toggle toggle = row.gameObject.AddComponent<Toggle>();
            Style(toggle, background);
            return toggle;
        }

        public void SubtitleBar(RectTransform parent, out CanvasGroup group, out Text label)
        {
            RectTransform backing = Region(parent, "Subtitles", new Vector2(0.5f, 0.0f), new Vector2(0, 75), new Vector2(850, 77));
            Image(backing, new Color(0.04f, 0.042f, 0.038f, 0.84f), false);
            group = backing.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.interactable = false;
            group.blocksRaycasts = false;
            RectTransform margin = Stretch(backing, "Subtitle label");
            margin.offsetMin = new Vector2(22, 6);
            margin.offsetMax = new Vector2(-22, -6);
            label = Label(margin, "", 27, WarmPaper, TextAnchor.MiddleCenter);
        }

        public void Credits(RectTransform panel)
        {
            PanelHeading(panel, "Авторы");
            Label(Region(panel, "Project", new Vector2(0, 0.5f), new Vector2(0, 119), new Vector2(575, 44)),
                "FAMILY PORTRAIT", 29, WarmPaper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(Region(panel, "Prototype credits", new Vector2(0, 0.5f), new Vector2(0, 49), new Vector2(575, 86)),
                "Авторский игровой проект\nПостановка, окружение и звук созданы для прототипа.", 21, MutedPaper, TextAnchor.MiddleLeft);
        }

        public void PrototypeCaption(RectTransform canvas)
        {
            Label(Region(canvas, "Room caption", new Vector2(0, 1), new Vector2(46, -47), new Vector2(650, 54)),
                "Тестовая комната", 29, WarmPaper, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        public static RectTransform Region(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var element = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)element.transform;
            rect.SetParent(parent, false);
            Place(rect, anchor, position, size);
            return rect;
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            RectTransform rect = Region(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x == 0 ? 0 : anchor.x == 1 ? 1 : 0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private Text Label(RectTransform rect, string text, int size, Color color, TextAnchor alignment,
            FontStyle fontStyle = FontStyle.Normal)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = fontStyle;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private static Image Image(RectTransform rect, Color color, bool raycast = true)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static void Style(Selectable item, Graphic surface, bool light = false)
        {
            item.targetGraphic = surface;
            item.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = light ? Rust : new Color(1.47f, 1.24f, 1.15f),
                selectedColor = light ? Rust : new Color(1.29f, 1.08f, 0.99f),
                pressedColor = light ? MutedPaper : new Color(1.80f, 1.24f, 1.12f),
                disabledColor = new Color(0.55f, 0.55f, 0.55f),
                colorMultiplier = 1.25f,
                fadeDuration = 0.16f
            };
        }
    }
}
