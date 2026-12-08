using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    // Batches with the world-space chalk text; no collider, event camera, decal shader or input.
    internal sealed class BedroomChalkGraphic : MaskableGraphic
    {
        private Vector3[] points;
        private int[] indices;
        private Color32[] pigment;

        internal void Draw(int symbol)
        {
            Mesh picture = BedroomChalkArt.Build(symbol);
            points = picture.vertices;
            indices = picture.triangles;
            pigment = picture.colors32;
            Destroy(picture);
            raycastTarget = maskable = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (points == null)
                return;
            float size = rectTransform.rect.width;
            Color32 tint = color;
            for (int i = 0; i < points.Length; i++)
            {
                var shade = tint;
                shade.a = (byte)(tint.a * pigment[i].a / 255);
                mesh.AddVert(points[i] * size, shade, Vector2.zero);
            }

            // Match the winding of the other local UGUI graphics.
            for (int i = 0; i < indices.Length; i += 3)
                mesh.AddTriangle(indices[i], indices[i + 2], indices[i + 1]);
        }
    }
}
