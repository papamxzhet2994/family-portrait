using FamilyPortrait.Combat;
using FamilyPortrait.UI;
using FamilyPortrait.Floors;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // Shared read-only item list for the pause journal and the original result card.
    internal sealed class PauseItemPanel
    {
        private const float LegacyWidth = 386f, Gap = 30f, RowHeight = 64f, ModifierHeight = 63f;
        internal const float JournalWidth = 505f;
        internal const float JournalHeight = 284f;
        private const float JournalRowWidth = JournalWidth - 19f;
        private readonly bool embedded;
        private readonly float width;
        private const int VisibleRows = 4;
        private readonly RectTransform pauseCard, overlay, page, content;
        private readonly Vector2 cardCentre;
        private readonly Font labelFont, detailFont;
        private readonly ItemRewardCatalog catalog;
        private readonly Sprite microphone;
        private readonly ScrollRect scroll;
        private readonly Scrollbar journalScrollbar;
        private readonly Text caption, scrollHint, emptyLabel;
        private FloorModifier shownModifiers;
        private int count;
        private float rowsHeight, visibleHeight;
        private bool showing;

        internal PauseItemPanel(Stage02HudView view, RectTransform journalHost = null)
        {
            embedded = journalHost != null;
            width = embedded ? JournalWidth : LegacyWidth;
            pauseCard = (RectTransform)view.overlayCard.transform;
            overlay = (RectTransform)view.overlay.transform;
            cardCentre = pauseCard.anchoredPosition;
            labelFont = AlbumKit.Art.hand;
            detailFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            microphone = AlbumKit.Mark(31);

            page = Node("Run items", embedded ? journalHost : overlay);
            if (embedded)
            {
                Place(page, 0, 0, width, JournalHeight);
                emptyLabel = Label("Empty inventory", page, detailFont, 17, MenuPaper.Muted);
                emptyLabel.text = "Предметов пока нет.\nПодобранные предметы и эффекты появятся здесь.";
                emptyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                emptyLabel.verticalOverflow = VerticalWrapMode.Truncate;
                emptyLabel.alignment = TextAnchor.MiddleCenter;
                Place(emptyLabel.rectTransform, 16, 75, width - 40, 100);
            }
            else
            {
                var image = page.gameObject.AddComponent<Image>();
                AlbumKit.Sheet(image);
                page.localRotation = Quaternion.Euler(0, 0, -2f);
                image.raycastTarget = false;
                page.anchorMin = page.anchorMax = new Vector2(.5f,.5f);
                page.pivot = new Vector2(.5f,.5f);
            }

            caption = Label("Run item heading",page,labelFont,23,new Color32(80,48,38,255));
            caption.text = "Предметы забега";
            Place(caption.rectTransform, embedded ? 2f : 14f, embedded ? 4f : 7f,
                embedded ? width * .59f : width - 28, embedded ? 29f : 28f);
            if (embedded)
            {
                caption.horizontalOverflow = HorizontalWrapMode.Wrap;
                caption.verticalOverflow = VerticalWrapMode.Truncate;
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 17;
                caption.resizeTextMaxSize = 23;
            }
            scrollHint = Label("Scroll hint",page,detailFont,12,MenuPaper.Muted);
            scrollHint.alignment = TextAnchor.MiddleRight;
            Place(scrollHint.rectTransform, embedded ? width * .58f : 220f, 8,
                embedded ? width * .42f - 10 : width - 240, 27);
            var border = Node("Ink line",page).gameObject.AddComponent<Image>();
            border.sprite = AlbumKit.Art.scratch;
            border.raycastTarget = false;
            border.color = new Color32(133,72,49,185);
            Place(border.rectTransform, embedded ? 0f : 17f, 36, width - (embedded ? 0f : 34f), 2);

            var viewport = Node("Run item viewport",page);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(embedded ? 0f : 9f,8f);
            viewport.offsetMax = new Vector2(embedded ? -19f : -9f,-42f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            content = Node("Run item rows",viewport);
            content.anchorMin = new Vector2(0,1);
            content.anchorMax = new Vector2(1,1);
            content.pivot = new Vector2(.5f,1);
            content.sizeDelta=Vector2.zero;

            scroll = page.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 22f;
            if (embedded)
            {
                var track = Node("Inventory scrollbar", page);
                Place(track, width - 14f, 42f, 12f, JournalHeight - 50f);
                var trackImage = track.gameObject.AddComponent<Image>();
                trackImage.color = new Color32(124, 77, 60, 38);
                var sliding = Node("Sliding area", track);
                sliding.anchorMin = Vector2.zero;
                sliding.anchorMax = Vector2.one;
                sliding.offsetMin = new Vector2(2, 2);
                sliding.offsetMax = new Vector2(-2, -2);
                var handle = Node("Scrollbar handle", sliding).gameObject.AddComponent<Image>();
                handle.color = MenuPaper.Accent;
                handle.rectTransform.anchorMin = Vector2.zero;
                handle.rectTransform.anchorMax = Vector2.one;
                handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
                journalScrollbar = track.gameObject.AddComponent<Scrollbar>();
                journalScrollbar.direction = Scrollbar.Direction.BottomToTop;
                journalScrollbar.targetGraphic = handle;
                journalScrollbar.handleRect = handle.rectTransform;
                journalScrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
                scroll.verticalScrollbar = journalScrollbar;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
                journalScrollbar.gameObject.SetActive(false);
            }
            page.gameObject.SetActive(false);
        }

        internal void Scroll(float axis)
        {
            if (!showing || !scroll.vertical || Mathf.Abs(axis) < .24f)
                return;
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition +
                axis * Time.unscaledDeltaTime * .95f);
        }

        internal void Show(bool shouldShow, PlayerCombat loadout, FloorModifier modifiers = FloorModifier.None)
        {
            if (!shouldShow || loadout == null)
            {
                if (showing && !embedded)
                    pauseCard.anchoredPosition = cardCentre;
                showing = false;
                page.gameObject.SetActive(false);
                return;
            }

            if (!showing || modifiers != shownModifiers)
            {
                showing = true;
                shownModifiers = modifiers;
                Populate(loadout, modifiers);
            }

            page.gameObject.SetActive(embedded || count > 0);
            if (scroll.vertical)
            {
                string prompt = Controls.GameControls.UsingGamepad ? "Правый стик" : "Колесо / PgUp / PgDn";
                if (scrollHint.text != prompt) scrollHint.text = prompt;
            }
            if (embedded)
            {
                emptyLabel.gameObject.SetActive(count == 0);
                if (journalScrollbar.gameObject.activeSelf != scroll.vertical)
                    journalScrollbar.gameObject.SetActive(scroll.vertical);
                return;
            }
            if (count == 0)
            {
                pauseCard.anchoredPosition = cardCentre;
                return;
            }
            float height = 50f + visibleHeight;
            page.sizeDelta = new Vector2(width,height);
            bool wide = overlay.rect.width >= pauseCard.rect.width + width + 2f*Gap;
            pauseCard.anchoredPosition = cardCentre + (wide
                ? new Vector2(-(width+Gap)*.5f,0f)
                : new Vector2(0f,(height+Gap)*.5f));
            page.anchoredPosition = cardCentre + (wide
                ? new Vector2((pauseCard.rect.width+Gap)*.5f,0f)
                : new Vector2(0f,-(pauseCard.rect.height+Gap)*.5f));
        }

        private void Populate(PlayerCombat loadout, FloorModifier modifiers)
        {
            for(int i=content.childCount-1;i>=0;i--)
            {
                Transform row=content.GetChild(i);
                row.gameObject.SetActive(false);
                Object.Destroy(row.gameObject);
            }
            count = 0;
            rowsHeight = visibleHeight = 0f;
            caption.text = modifiers == FloorModifier.None ? "Предметы забега" : "Эффекты и предметы";
            foreach (var modifier in FloorModifierRules.Definitions)
                if ((modifiers & modifier.Id) != 0)
                    Row(modifier.Id.ToString(), modifier.Title, modifier.Description,
                        FloorModifierIcons.Icon(modifier.Id), false, true, modifier.Tone);
            string Quality(string id) => loadout.BuildRecipeEnabled && catalog != null ? $" · Q{catalog.Quality(id)}" : "";
            if (loadout.BuildRecipeEnabled)
            {
                var s = loadout.Stats;
                Row("build-stats", "Крик", $"Урон {s.Damage:0.##}; темп {s.FireRate:0.##}; дальность {s.Range:0.##}; радиус {s.Radius:0.##}; скорость волны {s.ProjectileSpeed:0.##}; отбрасывание {s.Knockback:0.##}", AlbumKit.Mark(4), false);
                Row("build-stats-condition", "Состояние", $"Ходьба {s.MoveSpeed:0.##}; ОЗ {s.MaxHealth:0.##}; шанс призыва {s.EffectChance:P0}", AlbumKit.Mark(5), false);
            }
            if (loadout.ActiveItem != null)
                Row(loadout.ActiveItem.Id, loadout.ActiveItem.Title + $"  {loadout.ActiveCharges}/{loadout.ActiveItem.Capacity}" + Quality(loadout.ActiveItem.Id),
                    loadout.PickupEffect(loadout.ActiveItem.Id,loadout.ActiveItem.Description), loadout.ActiveItem.Icon, false);
            if (loadout.Overloaded)
                Row("broken_microphone","Сломанный микрофон"+Quality("broken_microphone"),loadout.PickupEffect("broken_microphone","+20% к урону, +19% к радиусу"),microphone,false);
            if (loadout.Silenced)
                Row("silenced","Тишина"+Quality("silenced"),loadout.PickupEffect("silenced","+30% к базовому урону крика"),AlbumKit.Mark(32),false);
            if (catalog != null)
                foreach (CatalogPickup item in catalog.Entries())
                {
                    if (item == null || !loadout.OwnsItem(item.ItemId))
                        continue;
                    bool spent = item.ItemId == "sister_gift" && loadout.SisterGiftSpent;
                    Row(item.ItemId,item.ItemName + Quality(item.ItemId),spent ? "Потрачен: спас от смертельного удара" :
                        loadout.PickupEffect(item.ItemId, item.Effect),item.Icon,spent);
                }
            content.sizeDelta = new Vector2(0f, rowsHeight);
            scroll.StopMovement();
            content.anchoredPosition = Vector2.zero;
            scroll.vertical = count > VisibleRows;
            scrollHint.enabled = scroll.vertical;
            if (embedded || scroll.vertical) caption.text += "  ·  " + count;
        }

        private void Row(string id,string title,string description,Sprite sprite,bool spent,bool modifier = false,
            FloorModifierTone? tone = null)
        {
            var row = Node(id,content);
            float rowWidth = embedded ? JournalRowWidth : width-18f;
            float height = embedded ? 58f : modifier ? ModifierHeight : RowHeight;
            Place(row, 0, rowsHeight, rowWidth, height - 1f);
            rowsHeight += height;
            if (count < VisibleRows)
                visibleHeight += height;
            var paper = row.gameObject.AddComponent<Image>();
            paper.raycastTarget = false;
            paper.sprite = AlbumKit.Art.brush;
            paper.color = new Color32(95,65,41,count%2==0?(byte)30:(byte)16);

            var icon = Node("Item icon",row).gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = sprite == null ? new Color32(102,61,44,82) :
                modifier ? new Color32(120,58,43,255) :
                spent ? new Color32(167,142,121,170) : Color.white;
            Place(icon.rectTransform,8,embedded ? 6f : 7f,embedded ? 42f : 36f,embedded ? 42f : 36f);
            if (sprite == null)
            {
                var mark = Label("Item mark",row,detailFont,20,new Color32(112,67,48,230));
                mark.text = "×";
                mark.alignment = TextAnchor.MiddleCenter;
                Place(mark.rectTransform,8,embedded ? 6f : 7f,embedded ? 42f : 36f,embedded ? 42f : 36f);
            }

            Color headingTint = new Color32(75,41,33,255);
            if (embedded && spent) headingTint = MenuPaper.Muted;
            if (embedded && modifier)
                headingTint = tone == FloorModifierTone.Boon ? MenuPaper.Success :
                    tone == FloorModifierTone.Curse ? MenuPaper.Accent : MenuPaper.Ink;
            var heading = Label("Item title",row,detailFont,embedded ? 18 : 17,headingTint);
            heading.fontStyle = FontStyle.Bold;
            heading.text = title;
            if (embedded)
            {
                heading.horizontalOverflow = HorizontalWrapMode.Wrap;
                heading.verticalOverflow = VerticalWrapMode.Truncate;
                heading.resizeTextForBestFit = true;
                heading.resizeTextMinSize = 12;
                heading.resizeTextMaxSize = 18;
            }
            Place(heading.rectTransform,embedded ? 60f : 52f,embedded ? 4f : 5f,rowWidth-(embedded ? 68f : 59f),20);
            var detail = Label("Item detail",row,detailFont,embedded ? 14 : 13,new Color32(102,69,55,255));
            detail.text = description;
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            detail.verticalOverflow = VerticalWrapMode.Truncate;
            detail.resizeTextForBestFit = true;
            detail.resizeTextMinSize = 10;
            detail.resizeTextMaxSize = embedded ? 14 : 13;
            Place(detail.rectTransform, embedded ? 60f : 52f, 25, rowWidth - (embedded ? 68f : 60f), embedded ? 31f : 35f);
            count++;
        }

        private static RectTransform Node(string name, Transform parent)
        {
            var child = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent,false);
            return child;
        }

        private static Text Label(string name,Transform parent,Font font,int size,Color color)
        {
            var t = Node(name,parent).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void Place(RectTransform t,float left,float top,float width,float height)
        {
            t.anchorMin=t.anchorMax=new Vector2(0f,1f);
            t.pivot=new Vector2(0f,1f);
            t.anchoredPosition=new Vector2(left,-top);
            t.sizeDelta=new Vector2(width,height);
        }
    }
}