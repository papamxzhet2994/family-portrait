using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // Draw only a narrow, open ring. It never covers Adam's silhouette or
    // occupies the click/aim raycast path, and it owns no gameplay state.
    internal sealed class ScreamChargeRing : Graphic
    {
        private const int Segments = 48;
        internal const float Diameter = 30f;
        private const float Tau = Mathf.PI * 2f;
        private float fraction;
        private Color32 ink;
        private readonly static Color32 ShadowInk = new(25, 16, 17, 235);
        private readonly static Color32 InactiveInk = new(100, 75, 64, 220);
        internal float Fraction => fraction;

        internal void Draw(float value, Color32 tint)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(fraction, value) && ink.Equals(tint)) return;
            fraction = value;
            ink = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (fraction <= 0f) return;
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            Vector2 center = rectTransform.rect.center;
            // Underpainting and thin edge coverage keep the ring legible against
            // both moonlit floors and deep shadows, without a solid disk.
            Arc(mesh, center, radius - 5f, radius - .7f, 1f, ShadowInk);
            Arc(mesh, center, radius - 4.2f, radius - 1.5f, 1f, InactiveInk);
            Arc(mesh, center, radius - 4.2f, radius - 1.5f, fraction, ink);
        }

        private static void Arc(VertexHelper mesh, Vector2 center, float inner, float outer, float progress, Color32 tint)
        {
            if (progress <= 0f || inner <= 0f) return;
            int steps = Mathf.CeilToInt(Segments * progress);
            var clear = new Color32(tint.r, tint.g, tint.b, 0);
            for (int i = 0; i < steps; i++)
            {
                float a = Tau * i / Segments;
                float b = Tau * Mathf.Min((i + 1f) / Segments, progress);
                Vector2 first = new(Mathf.Sin(a), Mathf.Cos(a));
                Vector2 next = new(Mathf.Sin(b), Mathf.Cos(b));
                Band(inner - .65f, inner, clear, tint);
                Band(inner, outer, tint, tint);
                Band(outer, outer + .65f, tint, clear);

                void Band(float low, float high, Color32 lowColor, Color32 highColor)
                {
                    int start = mesh.currentVertCount;
                    mesh.AddVert(center + first * low, lowColor, Vector2.zero);
                    mesh.AddVert(center + first * high, highColor, Vector2.zero);
                    mesh.AddVert(center + next * high, highColor, Vector2.zero);
                    mesh.AddVert(center + next * low, lowColor, Vector2.zero);
                    mesh.AddTriangle(start, start + 1, start + 2);
                    mesh.AddTriangle(start, start + 2, start + 3);
                }
            }
        }

        // Try the right shoulder, then left, then nearby vertical alternatives.
        // Never pin a charge to the screen after its actor has left the view.
        internal static bool Place(Vector2 body, float separation, Rect viewport, Rect header, out Vector2 position)
        {
            float margin = Diameter * .5f + 5f;
            Rect safe = Rect.MinMaxRect(viewport.xMin + margin, viewport.yMin + margin,
                viewport.xMax - margin, viewport.yMax - margin);
            Rect avoid = Rect.MinMaxRect(header.xMin - margin, header.yMin - margin, header.xMax + margin, header.yMax + margin);
            if (!viewport.Contains(body) || safe.width <= 0 || safe.height <= 0)
            {
                position = default;
                return false;
            }
            Vector2 right = body + Vector2.right * separation;
            Vector2 left = body + Vector2.left * separation;
            Vector2 below = body + Vector2.down * separation;
            Vector2 above = body + Vector2.up * separation;
            if (Fits(right)) { position = right; return true; }
            if (Fits(left)) { position = left; return true; }
            if (Fits(below)) { position = below; return true; }
            if (Fits(above)) { position = above; return true; }
            position = default;
            return false;

            bool Fits(Vector2 candidate) => safe.Contains(candidate) && !avoid.Contains(candidate);
        }
    }
}
