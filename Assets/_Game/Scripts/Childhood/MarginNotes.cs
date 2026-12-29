using System.Collections.Generic;
using FamilyPortrait.Combat;
using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class MarginNotes
    {
        private readonly Text[] numbers = new Text[6];
        private readonly float[] previous = new float[6];
        private readonly RectTransform stats, collection, area, collectibles;
        private readonly List<Image> stamps = new();
        private readonly Text coins;
        private readonly Image coin, gift;
        private int lastMoney = -1, revision = -1, visibleCount;
        private float layoutHeight;
        private bool spent;
        private float refresh;
        internal readonly ItemRewardCatalog Catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);

        internal MarginNotes(RectTransform parent)
        {
            area = parent;
            // One dedicated counter group below the complete item/heart row.
            // New real collectibles (bombs/keys) can become further vertical
            // rows here without faking inventory that the game does not have.
            collectibles = MenuPaper.Box(parent, "Collectibles", 17f, 78f, 110f, 34f);
            coin = AlbumKit.Paste(collectibles, "Coins", AlbumKit.Mark(2), 0, 0, 31, 31, -8);
            Top(coin.rectTransform, 16, 16);
            coins = Number(collectibles, "Amount", 37, 16, 27);
            coins.rectTransform.sizeDelta = new Vector2(70f, 32f);
            gift = AlbumKit.Paste(parent, "Sister reserve", AlbumKit.Mark(3), 0, 0, 29, 29, 7);
            Top(gift.rectTransform, 137, 94);
            stats = MenuPaper.Box(parent, "Voice notes", 0, 126, 124, 184);
            string[] names = { "Damage", "Movement", "Frequency", "Range", "Radius", "Impulses" };
            for (int i = 0; i < names.Length; ++i)
            {
                var icon = AlbumKit.Paste(stats, names[i], AlbumKit.Mark(4 + i), 0, 0, 26, 26, i % 2 == 0 ? -6 : 5);
                Top(icon.rectTransform, 33, i * 30 + 15);
                numbers[i] = Number(stats, names[i] + " value", 53, i * 30 + 15, 23);
                previous[i] = float.NaN;
            }
            collection = MenuPaper.Box(parent, "Scrap collection", 0, 0, 0, 0);
            collection.anchorMin = collection.anchorMax = collection.pivot = Vector2.one;
        }

        private static void Top(RectTransform box, float x, float y)
        {
            box.anchorMin = box.anchorMax = Vector2.up;
            box.anchoredPosition = new Vector2(x, -y);
        }

        private static Text Number(Transform parent, string name, float x, float y, int size)
        {
            var text = MenuPaper.Text(parent, name, "", AlbumKit.Art.hand, size, x, y - 16, 86, 32);
            text.color = new Color32(255, 238, 195, 255);
            var border = text.gameObject.AddComponent<Outline>();
            border.effectColor = new Color32(26, 15, 16, 240);
            border.effectDistance = new Vector2(1.2f, -1.2f);
            return text;
        }

        internal void Draw(PlayerCombat player, bool expanded)
        {
            if (Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + .12f;
            if (lastMoney != player.Coins)
            {
                lastMoney = player.Coins;
                coins.text = lastMoney.ToString();
                InkPulse.Play(coin.rectTransform);
            }
            gift.gameObject.SetActive(player.OwnsItem("sister_gift") && !player.SisterGiftSpent);
            stats.gameObject.SetActive(AccessibilitySettings.ShowStats);
            if (stats.gameObject.activeSelf)
            {
                stats.anchoredPosition = new Vector2(0f, -126f);
                var actual = player.Stats;
                var basis = player.HudBase;
                Stat(0, actual.Damage, basis.Damage);
                Stat(1, actual.MoveSpeed, basis.MoveSpeed);
                Stat(2, actual.FireRate, basis.FireRate);
                Stat(3, actual.Range, basis.Range);
                Stat(4, actual.Radius, basis.Radius);
                Stat(5, actual.Impulses, basis.Impulses);
            }
            collection.gameObject.SetActive(!expanded && AccessibilitySettings.ShowItems);
            if (!collection.gameObject.activeSelf) return;
            if (layoutHeight != area.rect.height)
            {
                layoutHeight = area.rect.height;
                ArrangeStamps();
            }
            if (revision == player.InventoryRevision && spent == player.SisterGiftSpent) return;
            spent = player.SisterGiftSpent;
            revision = player.InventoryRevision;
            int n = 0;
            if (player.Overloaded) Stamp(n++, AlbumKit.Mark(31), false);
            if (player.Silenced) Stamp(n++, AlbumKit.Mark(32), false);
            if (!Catalog) return;
            foreach (var item in Catalog.Entries())
                if (item && player.OwnsItem(item.ItemId))
                    Stamp(n++, item.Icon, spent && item.ItemId == "sister_gift");
            for (int i = n; i < stamps.Count; i++) stamps[i].gameObject.SetActive(false);
            visibleCount = n;
            ArrangeStamps();
        }

        private void ArrangeStamps()
        {
            // Reserve the bottom margin for achievement notices, even at 130% HUD scale.
            int maxRows = Mathf.Max(1, Mathf.FloorToInt((layoutHeight - 248 - 72) / 36));
            int columns = Mathf.Max(5, Mathf.CeilToInt(visibleCount / (float)maxRows));
            for (int i = 0; i < visibleCount; ++i)
                stamps[i].rectTransform.anchoredPosition = new Vector2(-35 - 36 * (i % columns), -266 - 36 * (i / columns));
        }

        private void Stamp(int i, Sprite sprite, bool used)
        {
            if (i == stamps.Count)
            {
                var mark = AlbumKit.Paste(collection, "Keepsake", sprite, 0, 0, 33, 33, i % 2 == 0 ? -7 : 6);
                mark.preserveAspect = true;
                stamps.Add(mark);
                InkPulse.Play(mark.rectTransform);
            }
            var image = stamps[i];
            image.sprite = sprite;
            image.color = used ? new Color(1,1,1,.42f) : Color.white;
            image.gameObject.SetActive(sprite);
        }

        private void Stat(int i, float value, float basis)
        {
            var label = numbers[i];
            if (!Mathf.Approximately(previous[i], value))
            {
                if (!float.IsNaN(previous[i])) InkPulse.Play(label.rectTransform, value < previous[i]);
                previous[i] = value;
                label.text = value.ToString("0.##") + (Mathf.Approximately(value, basis) ? "" : value > basis ? " +" : " -");
            }
            var normal = AccessibilitySettings.ColorMode == AccessibilityColorMode.Standard;
            label.color = Mathf.Approximately(value, basis) ? new Color32(254, 237, 199, 255) :
                value > basis ? normal ? new Color32(159, 224, 161, 255) : new Color32(147, 213, 255, 255)
                : normal ? new Color32(255, 131, 117, 255) : new Color32(255, 194, 109, 255);
        }
    }
}
