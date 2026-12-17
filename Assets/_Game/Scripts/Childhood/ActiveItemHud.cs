using FamilyPortrait.Combat;
using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class ActiveItemHud
    {
        private readonly Image panel, icon;
        private readonly Text key, count, notice;
        private string noticeItem;
        private int lastCharges = -1, keyRevision = -1;
        private bool pad;
        private float noticeUntil;
        private readonly Image[] marks = new Image[16];
        private static readonly Color Ink = new Color32(224, 204, 169, 255);
        private static readonly Color Dim = new Color32(163, 126, 112, 220);
        private static readonly Color Charge = new Color32(189, 111, 73, 255);

        internal ActiveItemHud(Transform parent)
        {
            panel = Block<Image>("Слот активного предмета", parent, new Vector2(0f, 1f),
                new Vector2(72f, -102f), new Vector2(116f, 65f));
            panel.sprite = UI.AlbumKit.Art.brush;
            panel.color = new Color32(33, 25, 23, 235);
            icon = Block<Image>("Active item icon", panel.transform, new Vector2(.5f, .5f),
                new Vector2(-30f, 3f), new Vector2(42f, 42f));
            icon.preserveAspect = true;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            key = Label("Activation key", font, 15, new Vector2(26f, 15f));
            key.resizeTextForBestFit = true;
            key.resizeTextMinSize = 10;
            key.resizeTextMaxSize = 15;
            count = Label("Charge count", font, 14, new Vector2(26f, -5f));
            notice = Block<Text>("Причина недоступности активного предмета", panel.transform,
                new Vector2(.5f, 0f), new Vector2(0f, -12f), new Vector2(126f, 22f));
            notice.font = font;
            notice.fontSize = 12;
            notice.alignment = TextAnchor.MiddleCenter;
            notice.resizeTextForBestFit = true;
            notice.resizeTextMinSize = 9;
            notice.resizeTextMaxSize = 12;
            notice.color = Ink;
            notice.gameObject.SetActive(false);
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = Block<Image>("Charge mark " + i, panel.transform, new Vector2(.5f, .5f),
                    new Vector2(-46f + i * 6f, -25f), new Vector2(5f, 4f));
                marks[i].sprite = UI.AlbumKit.Art.scratch;
                marks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 12f);
            }
            panel.gameObject.SetActive(false);
        }

        internal void Draw(PlayerCombat player)
        {
            var item = player?.ActiveItem;
            if (panel.gameObject.activeSelf != (item != null))
                panel.gameObject.SetActive(item != null);
            if (item == null)
            {
                ClearNotice();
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
            if (icon.sprite == item.Icon && lastCharges == charges) return;
            lastCharges = charges;
            icon.sprite = item.Icon;
            InkPulse.Play(icon.rectTransform);
            key.color = charges >= item.UseCost ? Ink : Dim;
            count.text = $"{charges}/{item.Capacity} · {item.UseCost}";
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i].gameObject.activeSelf != (i < item.Capacity))
                    marks[i].gameObject.SetActive(i < item.Capacity);
                marks[i].color = i < charges ? Charge : new Color32(78, 60, 53, 255);
            }
        }

        internal void ShowNotice(ActiveItemDefinition item, string reason)
        {
            if (item == null || string.IsNullOrEmpty(reason))
                return;
            noticeItem = item.Id;
            notice.text = reason;
            noticeUntil = Time.unscaledTime + 1.65f;
            notice.gameObject.SetActive(true);
        }

        internal void ClearNotice()
        {
            noticeUntil = 0f;
            noticeItem = null;
            if (notice.gameObject.activeSelf)
                notice.gameObject.SetActive(false);
        }

        private Text Label(string name, Font font, int size, Vector2 position)
        {
            var label = Block<Text>(name, panel.transform, new Vector2(.5f, .5f), position, new Vector2(58f, 19f));
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Ink;
            return label;
        }

        private static T Block<T>(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
            where T : Graphic
        {
            var graphic = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<T>();
            var rect = graphic.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}
