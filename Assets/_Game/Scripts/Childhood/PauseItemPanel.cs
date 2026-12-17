using FamilyPortrait.Combat;
using FamilyPortrait.UI;
using FamilyPortrait.Floors;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // A read-only second page of the existing pause card; leaves EventSystem navigation untouched.
    internal sealed class PauseItemPanel
    {
        private const float Width = 386f, Gap = 30f, RowHeight = 64f, ModifierHeight = 63f;
        private const int VisibleRows = 4;
        private readonly RectTransform pauseCard, overlay, page, content;
        private readonly Vector2 cardCentre;
        private readonly Font labelFont, detailFont;
        private readonly ItemRewardCatalog catalog;
        private readonly Sprite microphone;
        private readonly ScrollRect scroll;
        private readonly Text caption, scrollHint;
        private FloorModifier shownModifiers;
        private int count;
        private float rowsHeight, visibleHeight;
        private bool showing;

        internal PauseItemPanel(Stage02HudView view)
        {
            pauseCard = (RectTransform)view.overlayCard.transform;
            overlay = (RectTransform)view.overlay.transform;
            cardCentre = pauseCard.anchoredPosition;
            labelFont = AlbumKit.Art.hand;
            detailFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            microphone = AlbumKit.Mark(31);

            var paper = Node("Run items", overlay);
            page = paper;
            var image = paper.gameObject.AddComponent<Image>();
            AlbumKit.Sheet(image);
            page.localRotation = Quaternion.Euler(0, 0, -2f);
            image.raycastTarget = false;
            page.anchorMin = page.anchorMax = new Vector2(.5f,.5f);
            page.pivot = new Vector2(.5f,.5f);

            caption = Label("Run item heading",page,labelFont,23,new Color32(80,48,38,255));
            caption.text = "Предметы забега";
            Place(caption.rectTransform,14,7,Width-28,28);
            scrollHint = Label("Scroll hint",page,detailFont,12,MenuPaper.Muted);
            scrollHint.alignment = TextAnchor.MiddleRight;
            Place(scrollHint.rectTransform,220,8,Width-240,27);
            var border = Node("Ink line",page).gameObject.AddComponent<Image>();
            border.sprite = AlbumKit.Art.scratch;
            border.raycastTarget = false;
            border.color = new Color32(133,72,49,185);
            Place(border.rectTransform,17,36,Width-34,2);

            var viewport = Node("Run item viewport",page);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(9f,8f);
            viewport.offsetMax = new Vector2(-9f,-42f);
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
                if (showing)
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

            page.gameObject.SetActive(count > 0);
            if (scroll.vertical)
                scrollHint.text = Controls.GameControls.UsingGamepad ? "Правый стик" : "Колесо / PgUp / PgDn";
            if (count == 0)
            {
                pauseCard.anchoredPosition = cardCentre;
                return;
            }
            float height = 50f + visibleHeight;
            page.sizeDelta = new Vector2(Width,height);
            bool wide = overlay.rect.width >= pauseCard.rect.width + Width + 2f*Gap;
            pauseCard.anchoredPosition = cardCentre + (wide
                ? new Vector2(-(Width+Gap)*.5f,0f)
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
                        FloorModifierIcons.Icon(modifier.Id), false, true);
            if (loadout.ActiveItem != null)
                Row(loadout.ActiveItem.Id, loadout.ActiveItem.Title + $"  {loadout.ActiveCharges}/{loadout.ActiveItem.Capacity}",
                    loadout.ActiveItem.Description, loadout.ActiveItem.Icon, false);
            if (loadout.Overloaded)
                Row("broken_microphone","Сломанный микрофон","+20% к урону, +19% к радиусу",microphone,false);
            if (loadout.Silenced)
                Row("silenced","Тишина","+30% к базовому урону крика",AlbumKit.Mark(32),false);
            if (catalog != null)
                foreach (CatalogPickup item in catalog.Entries())
                {
                    if (item == null || !loadout.OwnsItem(item.ItemId))
                        continue;
                    bool spent = item.ItemId == "sister_gift" && loadout.SisterGiftSpent;
                    Row(item.ItemId,item.ItemName,spent ? "Потрачен: спас от смертельного удара" :
                        loadout.PickupEffect(item.ItemId, item.Effect),item.Icon,spent);
                }
            content.sizeDelta = new Vector2(0f, rowsHeight);
            content.anchoredPosition = Vector2.zero;
            scroll.vertical = count > VisibleRows;
            scrollHint.enabled = scroll.vertical;
            if (scroll.vertical) caption.text += "  ·  " + count;
        }

        private void Row(string id,string title,string description,Sprite sprite,bool spent,bool modifier = false)
        {
            var row = Node(id,content);
            float width = Width-18f;
            float height = modifier ? ModifierHeight : RowHeight;
            Place(row, 0, rowsHeight, width, height - 1f);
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
            Place(icon.rectTransform,8,7,36,36);
            if (sprite == null)
            {
                var mark = Label("Item mark",row,detailFont,20,new Color32(112,67,48,230));
                mark.text = "×";
                mark.alignment = TextAnchor.MiddleCenter;
                Place(mark.rectTransform,8,7,36,36);
            }

            var heading = Label("Item title",row,detailFont,17,new Color32(75,41,33,255));
            heading.fontStyle = FontStyle.Bold;
            heading.text = title;
            Place(heading.rectTransform,52,5,width-59,20);
            var detail = Label("Item detail",row,detailFont,13,new Color32(102,69,55,255));
            detail.text = description;
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            detail.verticalOverflow = VerticalWrapMode.Truncate;
            detail.resizeTextForBestFit = true;
            detail.resizeTextMinSize = 10;
            detail.resizeTextMaxSize = 13;
            Place(detail.rectTransform, 52, 25, width - 60, 35);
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