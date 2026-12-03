using UnityEngine;
using UnityEngine.UI;
using static FamilyPortrait.Editor.PrototypeUI;

namespace FamilyPortrait.Editor
{
    internal static class IntroOverlay
    {
        public static GameObject PhotoMatte(RectTransform canvas)
        {
            RectTransform matte = Stretch(canvas, "Photo print · border");
            Color paper = PrototypeArt.Hex("#C0AC8D");
            Band(matte, "Top edge", new Vector2(.075f, .89f), new Vector2(.925f, .913f), paper);
            Band(matte, "Bottom edge", new Vector2(.075f, .087f), new Vector2(.925f, .147f), paper);
            Band(matte, "Left edge", new Vector2(.075f, .14f), new Vector2(.086f, .89f), paper);
            Band(matte, "Right edge", new Vector2(.914f, .14f), new Vector2(.925f, .89f), paper);
            Color ink = PrototypeArt.Hex("#231D18");
            Band(matte, "Top shadow", new Vector2(0, .913f), Vector2.one, ink);
            Band(matte, "Bottom shadow", Vector2.zero, new Vector2(1, .087f), ink);
            Band(matte, "Left shadow", new Vector2(0, .087f), new Vector2(.075f, .913f), ink);
            Band(matte, "Right shadow", new Vector2(.925f, .087f), new Vector2(1, .913f), ink);
            matte.gameObject.SetActive(false);
            return matte.gameObject;
        }

        public static Image Flash(RectTransform canvas)
        {
            var image = Stretch(canvas, "Shutter light").gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = new Color(1f, .93f, .78f, 0f);
            return image;
        }

        public static void HoldHint(RectTransform canvas, out CanvasGroup group, out Image fill)
        {
            var holder = Region(canvas, "Hold to skip", Vector2.one, new Vector2(-32, -40), new Vector2(310, 28));
            group = holder.gameObject.AddComponent<CanvasGroup>();
            group.alpha = .52f;
            group.blocksRaycasts = false;
            var label = holder.gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 17;
            label.alignment = TextAnchor.MiddleRight;
            label.text = "Удерживайте Esc / Меню для пропуска";
            label.color = PrototypeArt.Hex("#EEE0CD");
            label.raycastTarget = false;
            var shadow = holder.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1, -1);
            var track = Region(holder, "Hold track", Vector2.one, new Vector2(0, -31), new Vector2(150, 3));
            track.gameObject.AddComponent<Image>().color = new Color(.05f, .045f, .04f, .65f);
            fill = Stretch(track, "Hold progress").gameObject.AddComponent<Image>();
            fill.color = PrototypeArt.Hex("#D7AB7B");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
        }

        private static RectTransform Stretch(Transform parent, string name) =>
            Anchored(parent, name, Vector2.zero, Vector2.one);

        private static void Band(Transform parent, string name, Vector2 minimum, Vector2 maximum, Color color)
        {
            var image = Anchored(parent, name, minimum, maximum).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static RectTransform Anchored(Transform parent, string name, Vector2 minimum, Vector2 maximum)
        {
            RectTransform rect = Region(parent, name, minimum, Vector2.zero, Vector2.zero);
            rect.anchorMax = maximum;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
