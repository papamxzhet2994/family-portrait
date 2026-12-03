using System;
using System.Collections;
using UnityEngine;

namespace FamilyPortrait.UI
{
    /// <summary>
    /// Plays an entrance animation every time the panel is activated (MainMenuController
    /// switches panels with SetActive, so no changes to it are needed).
    /// Items fade in and slide from the left one after another; "rules" grow horizontally instead.
    /// Leave Items empty to get a plain panel fade.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform[] items = Array.Empty<RectTransform>();
        [SerializeField] private RectTransform[] rules = Array.Empty<RectTransform>();
        [SerializeField, Min(0f)] private float startDelay = 0.25f;
        [SerializeField, Min(0f)] private float stagger = 0.08f;
        [SerializeField, Min(0.05f)] private float itemSeconds = 0.55f;
        [SerializeField] private float slide = 40f;
        [SerializeField, Min(0.01f)] private float panelFadeSeconds = 0.2f;

        private CanvasGroup group;
        private CanvasGroup[] itemGroups;
        private Vector2[] basePositions;
        private Vector3[] baseScales;
        private bool[] isRule;
        private Coroutine routine;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            items = Array.FindAll(items, item => item != null);

            int count = items.Length;
            itemGroups = new CanvasGroup[count];
            basePositions = new Vector2[count];
            baseScales = new Vector3[count];
            isRule = new bool[count];

            for (int i = 0; i < count; i++)
            {
                RectTransform item = items[i];
                itemGroups[i] = item.TryGetComponent(out CanvasGroup existing)
                    ? existing
                    : item.gameObject.AddComponent<CanvasGroup>();
                basePositions[i] = item.anchoredPosition;
                baseScales[i] = item.localScale;
                isRule[i] = Array.IndexOf(rules, item) >= 0;
            }
        }

        private void OnEnable()
        {
            if (routine != null)
                StopCoroutine(routine);
            routine = StartCoroutine(Play());
        }

        private void OnDisable()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            if (group != null)
                group.alpha = 1f;
            for (int i = 0; i < items.Length; i++)
                Apply(i, 1f);
        }

        private IEnumerator Play()
        {
            int count = items.Length;
            float total = panelFadeSeconds;
            if (count > 0)
                total = Mathf.Max(total, startDelay + stagger * (count - 1) + itemSeconds);

            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / panelFadeSeconds);
                for (int i = 0; i < count; i++)
                    Apply(i, Mathf.Clamp01((t - startDelay - i * stagger) / itemSeconds));
                yield return null;
            }

            group.alpha = 1f;
            for (int i = 0; i < count; i++)
                Apply(i, 1f);
            routine = null;
        }

        private void Apply(int index, float progress)
        {
            if (itemGroups == null || itemGroups[index] == null || items[index] == null)
                return;

            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            itemGroups[index].alpha = eased;

            RectTransform item = items[index];
            if (isRule[index])
            {
                Vector3 scale = baseScales[index];
                scale.x *= eased;
                item.localScale = scale;
            }
            else
            {
                item.anchoredPosition = basePositions[index] + Vector2.left * (slide * (1f - eased));
            }
        }
    }
}
