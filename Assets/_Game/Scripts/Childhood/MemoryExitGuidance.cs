using FamilyPortrait.Controls;
using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // One compact, non-interactive world-anchored HUD cue. The actual exit
    // interaction is still handled by Stage02Run, including pickup priority.
    internal sealed class MemoryExitGuidance
    {
        private static readonly Color Ink = new Color32(27, 24, 21, 232);
        private static readonly Color Warm = new Color32(252, 225, 175, 255);
        private static readonly Color Pale = new Color32(243, 234, 215, 255);
        private static readonly Vector2 CardSize = new(207f, 49f);
        private readonly RectTransform area, card, arrow;
        private readonly Text title, instruction;
        private readonly Canvas parentCanvas;
        private Camera worldCamera;

        internal MemoryExitGuidance(RectTransform area)
        {
            this.area = area;
            var canvas = area.GetComponentInParent<Canvas>();
            parentCanvas = canvas != null ? canvas.rootCanvas : null;
            card = Box(area, "Memory exit · guidance", CardSize, Vector2.zero);
            var plate = card.gameObject.AddComponent<Image>();
            plate.color = Ink;
            plate.raycastTarget = false;
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .6f);
            shadow.effectDistance = new Vector2(1f, -2f);
            var accent = Box(card, "Warm rule", new Vector2(177f, 1.5f), new Vector2(0, 1f));
            Fill(accent, new Color32(197, 149, 83, 200));
            Font regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font hand = AlbumKit.Art.hand != null ? AlbumKit.Art.hand : regular;
            title = Label(card, "Destination", hand, 21, Warm, new Vector2(0, 13f), new Vector2(197f, 26f));
            instruction = Label(card, "Interaction", regular, 12, Pale, new Vector2(0, -11f), new Vector2(197f, 21f));
            arrow = Box(card, "Direction", new Vector2(17f, 13f), new Vector2(0, -31f));
            Fill(Box(arrow, "Left stroke", new Vector2(10, 2.7f), new Vector2(-3.3f, 0), -42f), Warm);
            Fill(Box(arrow, "Right stroke", new Vector2(10, 2.7f), new Vector2(3.3f, 0), 42f), Warm);
            card.gameObject.SetActive(false);
        }

        // Returns whether the normal bottom prompt is replaced by a near-exit
        // action. An item in range always retains its normal pickup prompt.
        internal bool Draw(Stage02Run run, bool mapExpanded, bool canTake, bool canFinish)
        {
            var boss = run.CurrentRoom?.Boss;
            var exit = boss?.MemoryExit;
            if (mapExpanded || !run.PointerCanAim || boss == null || !boss.Cleared ||
                exit == null || !exit.isActiveAndEnabled)
                return Hide();
            if (!worldCamera) worldCamera = run.MemoryExitCamera;
            if (!worldCamera || !parentCanvas) return Hide();

            Vector3 screenPoint = worldCamera.WorldToScreenPoint(exit.GuidanceAnchor);
            if (screenPoint.z <= 0f) return Hide();
            Camera uiCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, uiCamera, out Vector2 point))
                return Hide();

            Vector2 size = area.rect.size;
            if (size.x < CardSize.x + 32f || size.y < CardSize.y + 100f) return Hide();
            Vector2 placement = Place(point, area.rect);
            // RectTransform anchoring is relative to the parent's centre;
            // screen conversion uses the parent's local pivot.
            card.anchoredPosition = placement - area.rect.center;
            Vector2 direction = point - placement;
            if (direction.sqrMagnitude < 1f) direction = Vector2.down;
            direction.Normalize();
            float edge = Mathf.Min(CardSize.x * .5f / Mathf.Max(.001f, Mathf.Abs(direction.x)),
                CardSize.y * .5f / Mathf.Max(.001f, Mathf.Abs(direction.y)));
            arrow.anchoredPosition = direction * (edge + 7f);
            arrow.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.down, direction));

            bool ready = canFinish && !canTake;
            SetText(title, run.AdvancesToSecondFloor ? "ВЫХОД · CHILDHOOD II" :
                run.AdvancesToThirdFloor ? "ВЫХОД · SCHOOL I" :
                run.Challenge == null && run.IsDemoCampaign ? "ЗАВЕРШЕНИЕ ДЕМО" : "ЗАВЕРШЕНИЕ ЗАБЕГА");
            SetText(instruction, ready ? $"[{GameControls.Prompt(ControlAction.Interact)}] Включить проектор" :
                canFinish && canTake ? "Сначала забери предмет" : "Подойди к проектору");
            if (!card.gameObject.activeSelf) card.gameObject.SetActive(true);
            return ready;
        }

        internal static Vector2 Place(Vector2 target, Rect rect)
        {
            float halfW = CardSize.x * .5f, halfH = CardSize.y * .5f;
            float left = rect.xMin + halfW + 19f, right = rect.xMax - halfW - 19f;
            float bottom = rect.yMin + halfH + 19f;
            // Keep the central upper area available for the exit cue. When the
            // tracking camera leaves the exit outside view, retain the pointer.
            float top = rect.yMax - halfH - 19f;
            Vector2 above = target + Vector2.up * 43f;
            // If over the minimap or health area, place the cue below the
            // corresponding top-corner widgets rather than covering them.
            float x = Mathf.Clamp(above.x, left, right);
            if (x + halfW > rect.xMax - 245f || x - halfW < rect.xMin + 235f)
                top = Mathf.Max(bottom, Mathf.Min(top, rect.yMax - halfH - 228f));
            return new Vector2(x, Mathf.Clamp(above.y, bottom, Mathf.Max(bottom, top)));
        }

        private bool Hide()
        {
            if (card.gameObject.activeSelf) card.gameObject.SetActive(false);
            return false;
        }

        private static void SetText(Text label, string value)
        {
            if (label.text != value) label.text = value;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 size, Vector2 position, float angle = 0f)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one * .5f;
            box.sizeDelta = size;
            box.anchoredPosition = position;
            box.localRotation = Quaternion.Euler(0, 0, angle);
            return box;
        }

        private static void Fill(RectTransform box, Color color)
        {
            var image = box.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Text Label(Transform parent, string name, Font font, int size, Color color, Vector2 position, Vector2 dimensions)
        {
            var text = Box(parent, name, dimensions, position).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            return text;
        }
    }
}
