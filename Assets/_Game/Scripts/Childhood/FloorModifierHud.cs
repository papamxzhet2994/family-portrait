using FamilyPortrait.Floors;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class FloorModifierHud
    {
        private readonly RectTransform panel;
        private readonly Font font;
        private FloorModifier shown;
        private static readonly Color32 PaperInk = new(239, 211, 170, 255);

        internal FloorModifierHud(Transform parent)
        {
            panel = new GameObject("Модификаторы этажа", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(17f, -354f);
            panel.sizeDelta = new Vector2(196f, 0f);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            panel.gameObject.SetActive(false);
        }

        internal void Draw(FloorModifier flags)
        {
            if (shown == flags)
                return;
            shown = flags;
            // Keep each modifier visible (at most the catalog's configured capacity).
            foreach (Transform child in panel)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
            int index = 0;
            foreach (var item in FloorModifierRules.Definitions)
            {
                if ((flags & item.Id) == 0)
                    continue;
                float y = index++ * 24f;
                var row = Add<Image>(item.Id.ToString(), panel, 0f, y, 184f, 22f);
                row.sprite = UI.AlbumKit.Art.brush;
                row.color = new Color32(38, 29, 24, 220);
                var icon = Add<Image>("Знак", row.transform, 4f, 2f, 19f, 18f);
                icon.sprite = FloorModifierIcons.Icon(item.Id);
                icon.preserveAspect = true;
                icon.color = item.Tone switch
                {
                    FloorModifierTone.Curse => new Color32(220, 147, 131, 255),
                    FloorModifierTone.Boon => new Color32(180, 203, 151, 255),
                    _ => PaperInk
                };
                var name = Add<Text>("Название", row.transform, 26f, 0f, 154f, 22f);
                name.font = font;
                name.fontSize = 13;
                name.alignment = TextAnchor.MiddleLeft;
                name.color = PaperInk;
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 10;
                name.resizeTextMaxSize = 13;
                name.text = item.Title;
            }
            panel.sizeDelta = new Vector2(196f, index * 24f);
            panel.gameObject.SetActive(index != 0);
        }

        private static T Add<T>(string name, Transform parent, float x, float y, float width, float height)
            where T : Graphic
        {
            T graphic = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<T>();
            var box = graphic.rectTransform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 1f);
            box.anchoredPosition = new Vector2(x, -y);
            box.sizeDelta = new Vector2(width, height);
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}
