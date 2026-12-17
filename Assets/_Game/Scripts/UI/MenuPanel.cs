using System;
using System.Collections;
using System.Collections.Generic;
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
        private readonly List<Part> parts = new();
        private Coroutine routine;
        private float clock, travel;

        private sealed class Part
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Vector2 Position;
            public Vector3 Scale;
            public bool IsRule;
        }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            foreach (RectTransform item in items)
                if (item != null)
                    parts.Add(CreatePart(item, item.anchoredPosition, Array.IndexOf(rules, item) >= 0));
        }

        private static Part CreatePart(RectTransform rect, Vector2 position, bool isRule)
        {
            return new Part
            {
                Rect = rect,
                Position = position,
                Scale = rect.localScale,
                IsRule = isRule,
                Group = rect.TryGetComponent(out CanvasGroup existing)
                    ? existing : rect.gameObject.AddComponent<CanvasGroup>()
            };
        }

        private int IndexOf(RectTransform item) => parts.FindIndex(part => part.Rect == item);

        internal Vector2 RestPosition(RectTransform item)
        {
            int index = IndexOf(item);
            return index < 0 ? item.anchoredPosition : parts[index].Position;
        }

        // Runtime rows must update the entrance animation's targets, not just the current transform.
        internal void PlaceRow(RectTransform item, Vector2 position, RectTransform before = null)
        {
            int index = IndexOf(item);
            if (index >= 0)
                parts[index].Position = position;
            else
            {
                index = before != null ? IndexOf(before) : -1;
                if (index < 0)
                    index = parts.Count;
                parts.Insert(index, CreatePart(item, position, false));
            }
            Apply(parts[index], routine != null ? Progress(index) : 1f);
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
            foreach (Part part in parts)
                Apply(part, 1f);
        }

        private float Progress(int index) =>
            Mathf.Clamp01((clock - startDelay - index * stagger) / itemSeconds);

        private float TotalDuration() => parts.Count == 0 ? panelFadeSeconds :
            Mathf.Max(panelFadeSeconds, startDelay + stagger * (parts.Count - 1) + itemSeconds);

        private IEnumerator Play()
        {
            clock = 0f;
            travel = slide * AccessibilitySettings.EffectsIntensity;
            while (clock < TotalDuration())
            {
                clock += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(clock / panelFadeSeconds);
                for (int i = 0; i < parts.Count; i++)
                    Apply(parts[i], Progress(i));
                yield return null;
            }

            group.alpha = 1f;
            foreach (Part part in parts)
                Apply(part, 1f);
            routine = null;
        }

        private void Apply(Part part, float progress)
        {
            if (part.Group == null || part.Rect == null)
                return;

            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            part.Group.alpha = eased;

            RectTransform item = part.Rect;
            if (part.IsRule)
            {
                Vector3 scale = part.Scale;
                scale.x *= eased;
                item.localScale = scale;
            }
            else
            {
                item.anchoredPosition = part.Position + Vector2.left * (travel * (1f - eased));
            }
        }
    }
}
