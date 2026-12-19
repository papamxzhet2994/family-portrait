using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Environment
{
    // A soft edge occlusion over the live world. No scene capture or extra camera.
    internal sealed class DoorwayShadow : RawImage
    {
        private float occlusion;

        internal static DoorwayShadow Create(Transform parent)
        {
            var root = new GameObject("Doorway shadow", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(parent, false);
            var layer = root.GetComponent<Canvas>();
            layer.renderMode = RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder = short.MinValue + 1;
            var shade = new GameObject("Penumbra", typeof(RectTransform), typeof(CanvasRenderer), typeof(DoorwayShadow))
                .GetComponent<DoorwayShadow>();
            shade.rectTransform.SetParent(root.transform, false);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = Vector2.zero;
            shade.rectTransform.anchoredPosition = Vector2.zero;
            shade.raycastTarget = false;
            return shade;
        }

        internal void SetDepth(float value)
        {
            enabled = value > 0f;
            occlusion = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            const int segments = 32;
            for (int ring = 0; ring <= 4; ring++)
            {
                float radius = ring * .36f;
                float alpha = Mathf.SmoothStep(0f, 1f, occlusion + (radius - .65f) * occlusion * (1f - occlusion) * 2f);
                Color32 shade = new(3, 3, 5, (byte)(255f * alpha));
                for (int j = 0; j < segments; j++)
                {
                    float angle = j * (2f * Mathf.PI / segments);
                    Vector2 point = new(Mathf.Cos(angle) * r.width, Mathf.Sin(angle) * r.height);
                    mesh.AddVert(r.center + point * (radius * .5f), shade, Vector2.zero);
                    if (ring == 0) continue;
                    int a = ring * segments + j, b = ring * segments + (j + 1) % segments;
                    mesh.AddTriangle(a - segments, b, a);
                    mesh.AddTriangle(a - segments, b - segments, b);
                }
            }
        }
    }
}
