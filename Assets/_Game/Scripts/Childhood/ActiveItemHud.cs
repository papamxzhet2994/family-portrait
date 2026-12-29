using FamilyPortrait.Combat;
using FamilyPortrait.Controls;
using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class ActiveItemHud
    {
        // A small original paper/ink item slot at the leading edge of the
        // heart row. Vertical pips indicate uses; no wide secondary banner.
        internal const float HeartInset = 82f;
        private readonly Image panel, icon;
        private readonly Text key, count, notice;
        private string noticeItem, lastItem;
        private int lastCharges = -1, keyRevision = -1;
        private bool pad;
        private float noticeUntil;
        private readonly Image[] marks = new Image[16];
        private static readonly Color Ink = new Color32(246, 225, 184, 255);
        private static readonly Color Dim = new Color32(183, 162, 144, 255);

        internal ActiveItemHud(Transform parent)
        {
            panel = Block<Image>("\u0421\u043b\u043e\u0442 \u0430\u043a\u0442\u0438\u0432\u043d\u043e\u0433\u043e \u043f\u0440\u0435\u0434\u043c\u0435\u0442\u0430", parent, new Vector2(17f, -12f), new Vector2(68f, 66f));
            panel.enabled = false; // layout anchor only
            var frame = Block<Image>("Paper item frame", panel.transform, new Vector2(0f, -1f), new Vector2(48f, 48f));
            frame.sprite = AlbumKit.Art.brush;
            frame.color = new Color32(166, 126, 91, 205);
            var backing = Block<Image>("Ink inset", frame.transform, new Vector2(2f, -2f), new Vector2(44f, 44f));
            backing.sprite = AlbumKit.Art.brush;
            backing.color = new Color32(29, 22, 22, 240);
            icon = Block<Image>("Active item icon", panel.transform, new Vector2(4f, -5f), new Vector2(40f, 40f));
            icon.preserveAspect = true;

            var rail = Block<Image>("Charge rail", panel.transform, new Vector2(51f, -1f), new Vector2(11f, 48f));
            rail.sprite = AlbumKit.Art.brush;
            rail.color = new Color32(29, 22, 22, 235);
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = Block<Image>("Charge mark " + i, rail.transform, Vector2.zero, Vector2.one);
                marks[i].sprite = AlbumKit.Art.scratch;
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            key = Label("Activation key", font, 13, new Vector2(0f, -49f), new Vector2(25f, 18f));
            count = Label("Charge count", font, 12, new Vector2(25f, -49f), new Vector2(43f, 18f));
            key.fontStyle = FontStyle.Bold;
            notice = Block<Text>("\u041f\u0440\u0438\u0447\u0438\u043d\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u043e\u0441\u0442\u0438 \u0430\u043a\u0442\u0438\u0432\u043d\u043e\u0433\u043e \u043f\u0440\u0435\u0434\u043c\u0435\u0442\u0430", panel.transform, new Vector2(74f, -38f), new Vector2(190f, 22f));
            notice.font = font;
            notice.fontSize = 12;
            notice.alignment = TextAnchor.MiddleLeft;
            notice.resizeTextForBestFit = true;
            notice.resizeTextMinSize = 9;
            notice.resizeTextMaxSize = 12;
            notice.color = Ink;
            AddOutline(notice);
            notice.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        internal bool NoticeVisible => panel.gameObject.activeSelf && notice.gameObject.activeSelf;

        internal void Draw(PlayerCombat player)
        {
            var item = player?.ActiveItem;
            if (panel.gameObject.activeSelf != (item != null))
                panel.gameObject.SetActive(item != null);
            if (item == null)
            {
                ClearNotice();
                lastItem = null;
                lastCharges = -1;
                return;
            }
            bool showNotice = noticeItem == item.Id && Time.unscaledTime < noticeUntil;
            if (notice.gameObject.activeSelf != showNotice)
                notice.gameObject.SetActive(showNotice);
            int charges = player.ActiveCharges;
            if (keyRevision != GameControls.BindingRevision || pad != GameControls.UsingGamepad)
            {
                keyRevision = GameControls.BindingRevision;
                pad = GameControls.UsingGamepad;
                key.text = GameControls.Prompt(ControlAction.ActiveItem);
            }
            bool changed = lastItem != item.Id || lastCharges != charges || icon.sprite != item.Icon;
            if (changed)
            {
                lastItem = item.Id;
                lastCharges = charges;
                icon.sprite = item.Icon;
                InkPulse.Play(icon.rectTransform);
                key.color = charges >= item.UseCost ? Ink : Dim;
                count.text = $"{charges}/{item.Capacity}" + (item.UseCost != item.Capacity ? $"\u00b7{item.UseCost}" : "");
            }
            bool normal = AccessibilitySettings.ColorMode == AccessibilityColorMode.Standard;
            Color32 filled = normal
                ? (charges >= item.UseCost ? new Color32(172, 216, 137, 255) : new Color32(203, 164, 103, 255))
                : (charges >= item.UseCost ? new Color32(147, 213, 255, 255) : new Color32(255, 194, 109, 255));
            float step = 44f / item.Capacity;
            for (int i = 0; i < marks.Length; i++)
            {
                bool visible = i < item.Capacity;
                if (marks[i].gameObject.activeSelf != visible) marks[i].gameObject.SetActive(visible);
                if (!visible) continue;
                if (changed)
                {
                    // Fill from bottom up, with an explicit unfilled gap for
                    // each missing pip, so colour is never the only signal.
                    marks[i].rectTransform.anchoredPosition = new Vector2(2f, -46f + (i + 1) * step);
                    marks[i].rectTransform.sizeDelta = new Vector2(7f, Mathf.Max(1f, step - 1.1f));
                }
                marks[i].color = i < charges ? filled : new Color32(83, 69, 62, 255);
            }
        }

        internal void ShowNotice(ActiveItemDefinition item, string reason)
        {
            if (item == null || string.IsNullOrEmpty(reason)) return;
            noticeItem = item.Id;
            notice.text = reason;
            noticeUntil = Time.unscaledTime + 1.65f;
            notice.gameObject.SetActive(true);
        }

        internal void ClearNotice()
        {
            noticeUntil = 0f;
            noticeItem = null;
            if (notice.gameObject.activeSelf) notice.gameObject.SetActive(false);
        }

        private Text Label(string name, Font font, int size, Vector2 position, Vector2 dimensions)
        {
            var label = Block<Text>(name, panel.transform, position, dimensions);
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Ink;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 9;
            label.resizeTextMaxSize = size;
            AddOutline(label);
            return label;
        }

        private static void AddOutline(Text label)
        {
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(24, 15, 17, 245);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static T Block<T>(string name, Transform parent, Vector2 position, Vector2 size) where T : Graphic
        {
            var graphic = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<T>();
            var rect = graphic.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}
