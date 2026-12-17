using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    // Changes the existing subtitle card, not the Timeline, line timing or audio.
    internal sealed class SubtitlePresentation
    {
        private readonly RectTransform box, parent;
        private readonly Text text;
        private readonly Vector2 authoredSize, authoredPosition;
        private readonly int authoredFont, authoredFitMin, authoredFitMax;
        private float appliedScale = -1f, parentWidth = -1f;

        public SubtitlePresentation(CanvasGroup panel, Text label)
        {
            box = panel.transform as RectTransform;
            parent = box.parent as RectTransform;
            text = label;
            if (box && box.TryGetComponent(out Image sheet))
                sheet.sprite = UI.AlbumKit.Art.strip;
            authoredSize = box.sizeDelta;
            authoredPosition = box.anchoredPosition;
            authoredFont = text.fontSize;
            authoredFitMin = text.resizeTextMinSize;
            authoredFitMax = text.resizeTextMaxSize;
        }

        public void Refresh()
        {
            float scale = AccessibilitySettings.SubtitleScale;
            float width = parent != null ? parent.rect.width : 0f;
            if (appliedScale == scale && parentWidth == width) return;
            appliedScale = scale;
            parentWidth = width;
            // Keep the bottom edge fixed; on narrow windows trade width for a third wrapped line.
            float desiredWidth = authoredSize.x * Mathf.Max(1f, scale);
            float cardWidth = width > 1f ? Mathf.Min(desiredWidth, width * .92f) : desiredWidth;
            float extraLine = cardWidth < desiredWidth * .85f ? authoredFont * scale * 1.25f : 0f;
            float height = authoredSize.y * scale + extraLine;
            box.sizeDelta = new Vector2(cardWidth, height);
            box.anchoredPosition = authoredPosition + Vector2.up * ((height - authoredSize.y) * box.pivot.y);
            text.fontSize = Mathf.Max(1, Mathf.RoundToInt(authoredFont * scale));
            if (text.resizeTextForBestFit)
            {
                text.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(authoredFitMin * scale));
                text.resizeTextMaxSize = Mathf.Max(text.resizeTextMinSize, Mathf.RoundToInt(authoredFitMax * scale));
            }
        }
    }
}
