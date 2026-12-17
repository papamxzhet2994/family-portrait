using System.Collections;
using UnityEngine;

namespace FamilyPortrait.UI
{
    internal sealed class PageTurn : MonoBehaviour
    {
        private Quaternion rest;
        private Vector2 position;
        private RectTransform page;
        private void OnEnable()
        {
            page = (RectTransform)transform;
            rest = page.localRotation;
            position = page.anchoredPosition;
            StartCoroutine(Turn());
        }

        internal static void Flip(GameObject panel, int direction)
        {
            if (!panel.activeInHierarchy || !panel.TryGetComponent(out PageTurn motion)) return;
            PaperSounds.Play(true);
            motion.StopAllCoroutines();
            motion.page.localRotation = motion.rest;
            motion.page.anchoredPosition = motion.position;
            motion.StartCoroutine(motion.Turn(direction < 0 ? -.38f : .38f));
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (!page) return;
            page.localRotation = rest;
            page.anchoredPosition = position;
        }

        private IEnumerator Turn(float distance = 1f)
        {
            float amount = AccessibilitySettings.EffectsIntensity;
            if (amount <= 0f) yield break;
            for (float t = 0; t < .18f; t += Time.unscaledDeltaTime)
            {
                float f = Mathf.Pow(1 - t / .18f, 3) * amount * distance;
                page.localRotation = rest * Quaternion.Euler(0, -48 * f, -3 * f);
                page.anchoredPosition = position + Vector2.right * (.18f * Mathf.Max(400f, page.rect.width) * f);
                yield return null;
            }
            page.localRotation = rest;
            page.anchoredPosition = position;
        }
    }
}
