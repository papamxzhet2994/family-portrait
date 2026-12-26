using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // One illustration for the existing protected part of the encounter.
    // The boss owns the clock, the camera and the handoff to combat.
    internal sealed class BossIntroduction
    {
        private const float RevealStart = .59f, RevealEnd = .79f;
        private static readonly Color Ink = new Color32(16, 13, 12, 249);
        private static readonly Color Red = new Color32(205, 45, 28, 255);
        private readonly RectTransform root, left, right, adam, enemy, cross;
        private readonly CanvasGroup opacity, clash;
        private readonly Image downstroke, upstroke;
        private readonly RawImage portrait;
        private readonly Text name;
        private BossEncounter current;
        private bool struck, torn;

        internal BossIntroduction(RectTransform host)
        {
            root = Panel(host, "Встреча с боссом");
            opacity = root.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = opacity.interactable = false;
            var wallpaper = Resources.Load<Texture2D>("BossIntro/Wallpaper");
            var tear = Resources.Load<Material>("BossIntro/TornPaper");
            left = Panel(root, "Лист Адама");
            right = Panel(root, "Лист босса");
            Backdrop(left, wallpaper, tear, false);
            Backdrop(right, wallpaper, tear, true);

            adam = Panel(left, "Адам");
            enemy = Panel(right, "Кошмар");
            Picture(adam, Resources.Load<Texture2D>("BossIntro/Adam"), 492, 4);
            portrait = Picture(enemy, Resources.Load<Texture2D>("BossIntro/Nightmares"), 532, 30);
            portrait.material = Resources.Load<Material>("BossIntro/Charcoal");
            Caption(adam, 246, 4).text = "АДАМ";
            name = Caption(enemy, 493, -3);

            cross = Panel(root, "Против");
            clash = cross.gameObject.AddComponent<CanvasGroup>();
            downstroke = Stroke(cross, 116, 166, 14);
            upstroke = Stroke(cross, 48, 203, 21);
            root.gameObject.SetActive(false);
        }

        internal void Hide()
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        internal void Draw(BossEncounter encounter, int index, string title)
        {
            float t = encounter.IntroProgress;
            if (t >= RevealEnd)
            {
                Hide();
                return;
            }

            if (current != encounter)
            {
                current = encounter;
                struck = torn = false;
                portrait.uvRect = PortraitRect(index);
                name.text = title;
                if (t < .15f) PaperSounds.Play(true);
            }
            if (!struck && t >= .16f)
            {
                struck = true;
                if (t < .45f) PaperSounds.Play(false);
            }
            if (!torn && t >= RevealStart)
            {
                torn = true;
                Audio.Stage02Audio.Active?.PlayPhotoRip();
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            Pose(t, AccessibilitySettings.EffectsIntensity);
        }

        // Two pixels of inset prevent neighbouring cuts bleeding through the atlas.
        internal static Rect PortraitRect(int index) =>
            new((512 * (index % 3) + 2) / 1536f, (512 * (1 - index / 3) + 2) / 1024f,
                508f / 1536f, 508f / 1024f);

        private void Pose(float t, float motion)
        {
            Vector2 size = root.rect.size;
            float scale = Mathf.Min(size.x / 1280f, size.y / 720f);
            float close = 1 - Ease(t, 0, .145f);
            float open = Ease(t, RevealStart, RevealEnd);
            float travel = Mathf.Max(close, open);
            float drift = Ease(t, .145f, .65f);
            float impact = 1 - Ease(t, .145f, .27f);
            float offset = travel * motion * size.x * .64f;
            left.anchoredPosition = Vector2.left * offset;
            right.anchoredPosition = Vector2.right * offset;
            opacity.alpha = 1 - Mathf.Lerp(travel, Ease(travel, .76f, 1f), motion);

            // The smaller figure holds back. The nightmare keeps advancing
            // after the two pieces of the page have come to rest.
            float spacing = Mathf.Min(.23f * size.x, 352 * scale);
            adam.anchoredPosition = Vector2.left * (spacing + motion * scale * (16 * drift + 32 * close));
            enemy.anchoredPosition = Vector2.right * (spacing + scale * (22 + motion * (49 * close - 17 * drift)));
            adam.localScale = Vector3.one * (scale * (1 + motion * (.035f * impact - .025f * drift)));
            enemy.localScale = Vector3.one * (scale * (1 + motion * (.055f * impact + .055f * drift)));

            cross.localScale = Vector3.one * (scale * (1 + .26f * impact * motion));
            clash.alpha = Ease(t, .115f, .19f) * (1 - Ease(t, .54f, .63f));
            downstroke.fillAmount = Mathf.Lerp(1, Ease(t, .115f, .19f), motion);
            upstroke.fillAmount = Mathf.Lerp(1, Ease(t, .16f, .245f), motion);
        }

        private static float Ease(float value, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

        private static RectTransform Panel(RectTransform parent, string title)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private static RawImage Picture(RectTransform parent, Texture2D texture, float width, float y)
        {
            var image = new GameObject(texture.name, typeof(RectTransform)).AddComponent<RawImage>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(width, width);
            image.rectTransform.anchoredPosition = Vector2.up * y;
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private static void Backdrop(RectTransform parent, Texture2D texture, Material tear, bool second)
        {
            var box = Panel(parent, "Обои");
            var image = box.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.material = tear;
            image.raycastTarget = false;
            box.anchorMin = new Vector2(second ? .4f : 0, 0);
            box.anchorMax = new Vector2(second ? 1 : .6f, 1);
            image.uvRect = second ? new Rect(-.4f, 0, -.6f, 1) : new Rect(0, 0, .6f, 1);
        }

        private static Text Caption(RectTransform parent, float width, float tilt)
        {
            var strip = AlbumKit.Paste(parent, "Уголь", AlbumKit.Art.brush, 0, -202, width + 50, 90, tilt);
            strip.color = Ink;
            var line = AlbumKit.Paste(strip.transform, "Красный карандаш", AlbumKit.Art.scratch,
                5, -34, width * .85f, 18, 2);
            line.color = Red;
            var rect = Panel(strip.rectTransform, "Подпись");
            rect.sizeDelta = new Vector2(-40, 4);
            rect.anchoredPosition = Vector2.up * 5;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = AlbumKit.Art.hand;
            text.fontSize = 68;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 30;
            text.resizeTextMaxSize = 68;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(255, 232, 188, 255);
            text.raycastTarget = false;
            return text;
        }

        private static Image Stroke(Transform parent, float angle, float length, float width)
        {
            var line = AlbumKit.Paste(parent, "Штрих", AlbumKit.Art.brush, -15, 2, length, width, angle);
            line.color = Red;
            line.type = Image.Type.Filled;
            line.fillMethod = Image.FillMethod.Horizontal;
            line.fillOrigin = (int)Image.OriginHorizontal.Right;
            var shadow = line.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .8f);
            shadow.effectDistance = new Vector2(3, -4);
            return line;
        }
    }
}
