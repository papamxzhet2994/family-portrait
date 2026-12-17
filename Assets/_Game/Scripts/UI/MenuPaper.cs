using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // One ink/paper palette, with a warmer graphite selection shared by mouse and pad.
    internal static class MenuPaper
    {
        internal static readonly Color32 Ink = new(54, 35, 29, 255);
        internal static readonly Color32 Muted = new(99, 73, 62, 255);
        internal static readonly Color32 Accent = new(116, 48, 41, 255);
        internal static readonly Color32 Success = new(62, 83, 62, 255);
        internal static readonly Color32 Rule = new(124, 77, 60, 110);
        private static readonly Color32 Cream = new(250, 229, 198, 255);

        internal static Image FindSheet(GameObject page)
        {
            foreach (var graphic in page.GetComponentsInChildren<Image>(true))
                if (graphic.name.EndsWith("paper", System.StringComparison.OrdinalIgnoreCase))
                    return graphic;
            return null;
        }

        internal static void Surface(RectTransform panel, Sprite paper)
        {
            var sheet = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
            AlbumKit.Sheet(sheet, paper);
            sheet.raycastTarget = true;
            if (panel.parent.GetComponent<MainMenuController>() != null)
            {
                panel.localScale = Vector3.one * (panel.sizeDelta.x < 800f ? 1.48f : 1.28f);
                panel.localRotation = Quaternion.Euler(0, 0, -.75f);
            }
            panel.gameObject.AddComponent<PageTurn>();
        }

        internal static void Title(Text title, Font preferred = null)
        {
            if (title == null)
                return;
            title.font = preferred ? preferred : AlbumKit.Art.hand;
            title.color = Ink;
            title.raycastTarget = false;
        }

        internal static void Button(Button button, Text caption, bool primary = false)
        {
            if (button == null)
                return;
            if (button.TryGetComponent<MenuButtonFX>(out var oldEffect))
                oldEffect.enabled = false;
            if (button.targetGraphic is Image paper)
            {
                paper.sprite = AlbumKit.Art.brush;
                paper.type = Image.Type.Simple;
                paper.color = Color.white;
            }
            if (!button.TryGetComponent(out PencilFocus _))
                button.gameObject.AddComponent<PencilFocus>();
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = .055f;
            colors.normalColor = primary ? Accent : new Color32(142, 93, 52, 18);
            colors.selectedColor = colors.highlightedColor = primary
                ? new Color32(153, 43, 29, 255) : new Color32(194, 109, 63, 107);
            colors.pressedColor = primary ? new Color32(85, 32, 29, 255) : new Color32(184, 132, 95, 235);
            colors.disabledColor = primary ? new Color32(100, 82, 72, 225) : new Color32(171, 151, 129, 115);
            button.colors = colors;
            if (caption != null)
            {
                if (caption.fontSize >= 20) caption.font = AlbumKit.Art.hand;
                caption.color = primary ? Cream : Ink;
                caption.raycastTarget = false;
            }
        }

        internal static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        internal static Text Text(Transform parent, string name, string content, Font font, int size,
            float x, float y, float width, float height)
        {
            var label = Box(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
            label.text = content;
            label.font = font;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(15, size);
            label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = Ink;
            label.raycastTarget = false;
            return label;
        }

        internal static Image Line(Transform parent, float x, float y, float width)
        {
            var image = Box(parent, "Red margin", x, y, width, 2).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.sprite = AlbumKit.Art.scratch;
            image.color = Rule;
            return image;
        }

        internal static Button Action(Transform parent, string name, string label, Font font, System.Action clicked,
            bool primary = false)
        {
            var rect = Box(parent, name, 0, 0, 200, 42);
            var image = rect.gameObject.AddComponent<Image>();
            var action = rect.gameObject.AddComponent<Button>();
            action.targetGraphic = image;
            var caption = Text(rect, "Caption", label, font, 25, 0, 0, 160, 42);
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = new Vector2(15, 2);
            caption.rectTransform.offsetMax = new Vector2(-12, -2);
            action.onClick.AddListener(() => clicked());
            Button(action, caption, primary);
            return action;
        }

        internal static void Link(Selectable item, Selectable up = null, Selectable down = null,
            Selectable left = null, Selectable right = null)
        {
            if (item != null)
                item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                    selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }
    }
}
