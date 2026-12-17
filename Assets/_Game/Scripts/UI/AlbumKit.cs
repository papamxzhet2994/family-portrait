using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // One Inspector-editable palette. Keep atlas cuts shared by all canvases.
    public sealed class AlbumKit : MonoBehaviour
    {
        [SerializeField] internal Font hand;
        [SerializeField] internal Sprite spread, leaf, brush, scratch, strip;
        [SerializeField] private Texture2D marks, fears, tabs;
        private static AlbumKit current;
        private readonly Sprite[] cuts = new Sprite[38];

        internal static AlbumKit Art => current ? current :
            current = Resources.Load<GameObject>("Ink/AlbumKit").GetComponent<AlbumKit>();

        // Marks (4x4): hearts, coin and gift [0..3], stats [4..9], modifiers [10..11], Adam [12..15].
        // Fears (3x2): six encounters [16..21]. Tabs (4x4): archive [22..27], other stickers [28..37].
        internal static Sprite Mark(int index)
        {
            var art = Art;
            if (art.cuts[index]) return art.cuts[index];
            bool boss = index >= 16 && index < 22;
            int id = index >= 22 ? index - 22 : boss ? index - 16 : index;
            int columns = boss ? 3 : 4;
            var sheet = index >= 22 ? art.tabs : boss ? art.fears : art.marks;
            float size = sheet.width / (float)columns;
            float x = id % columns * size;
            float y = sheet.height - (id / columns + 1) * size;
            // The hand-cut second row is off-centre by the width of the shoelaces.
            if (index == 4) size -= 19;
            if (index == 5) { x -= 19; size += 12; }
            var stamp = Sprite.Create(sheet, new Rect(x + 2, Mathf.Max(0, y + 2), size - 4,
                sheet.width / (float)columns - 4), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            stamp.name = "Crayon " + index;
            return art.cuts[index] = stamp;
        }

        // A separate scrap layered behind the content gives each entry the edge of a loose print.
        internal static Image Scrap(Transform parent, string name, float x, float y,
            float width, float height, float turn = 0)
        {
            var paper = Paste(parent, name, Art.leaf, x, y, width, height, turn);
            Sheet(paper);
            paper.color = new Color32(255, 250, 238, 255);
            return paper;
        }

        internal static Image Paste(Transform parent, string name, Sprite art, float x, float y,
            float width, float height, float turn = 0)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            var box = image.rectTransform;
            box.SetParent(parent, false);
            box.anchoredPosition = new Vector2(x, y);
            box.sizeDelta = new Vector2(width, height);
            box.localRotation = Quaternion.Euler(0, 0, turn);
            image.sprite = art;
            image.raycastTarget = false;
            return image;
        }

        internal static void StyleSlider(Slider slider)
        {
            if (slider.fillRect)
            {
                if (slider.fillRect.TryGetComponent(out Image fill)) fill.sprite = Art.brush;
                if (slider.fillRect.parent.TryGetComponent(out Image track)) track.sprite = Art.brush;
            }
            if (slider.handleRect && slider.handleRect.TryGetComponent(out Image grip))
                grip.sprite = Art.scratch;
        }

        internal static void Sheet(Image sheet, Sprite paper = null)
        {
            sheet.sprite = paper ? paper : Art.leaf;
            sheet.type = Image.Type.Simple;
            sheet.color = new Color32(250, 239, 218, 255);
            if (!sheet.TryGetComponent(out Shadow shadow)) shadow = sheet.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(6, -8);
            shadow.effectColor = new Color(0, 0, 0, .52f);
        }
    }
}
