using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    // Selection belongs to the EventSystem. Animate the ink only while a stroke is being drawn.
    [DisallowMultipleComponent]
    internal sealed class PencilFocus : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        private Image stroke, pen;
        private void OnEnable()
        {
            if (EventSystem.current?.currentSelectedGameObject == gameObject) Trace(false);
        }

        public void OnPointerEnter(PointerEventData data)
        {
            // A page turning under a stationary cursor must not steal keyboard or pad focus.
            if (data.delta.sqrMagnitude < .01f) return;
            if (EventSystem.current && !EventSystem.current.alreadySelecting && GetComponent<Selectable>().IsInteractable())
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData data) => Trace(true);
        public void OnDeselect(BaseEventData data) => Clear();
        private void OnDisable() => Clear();

        private void Clear()
        {
            StopAllCoroutines();
            if (stroke) stroke.enabled = false;
            if (pen) pen.enabled = false;
        }

        private void Trace(bool sound)
        {
            if (!isActiveAndEnabled) return;
            if (!stroke)
            {
                stroke = AlbumKit.Paste(transform, "Chinagraph", AlbumKit.Art.scratch, 0, 0, 0, 9);
                var r = stroke.rectTransform;
                r.anchorMin = new Vector2(.025f, .05f);
                r.anchorMax = new Vector2(.975f, .05f);
                stroke.type = Image.Type.Filled;
                stroke.fillMethod = Image.FillMethod.Horizontal;
                stroke.color = new Color32(152, 35, 23, 255);
                stroke.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var box = (RectTransform)transform;
                if (box.rect.height >= 48 && box.rect.width > 180 && transform.parent.name == "Home")
                {
                    pen = AlbumKit.Paste(transform, "Margin pen", AlbumKit.Mark(36), -27, 4, 56, 56, -8);
                    pen.rectTransform.anchorMin = pen.rectTransform.anchorMax = new Vector2(0, .5f);
                }
            }
            if (sound) PaperSounds.Play(false);
            stroke.enabled = true;
            if (pen) pen.enabled = true;
            StopAllCoroutines();
            StartCoroutine(Draw());
        }

        private IEnumerator Draw()
        {
            float duration = .105f * AccessibilitySettings.EffectsIntensity;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                stroke.fillAmount = .24f + .76f * t / duration;
                yield return null;
            }
            stroke.fillAmount = 1;
        }
    }
}
