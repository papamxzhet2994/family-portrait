using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class BossHealthGraphic : Graphic
    {
        private static readonly Color32 Ink = new(45, 28, 27, 247);
        private static readonly Color32 Paper = new(116, 95, 73, 255);
        private Color32 pigment;
        private string currentId;
        internal void SetInk(string id)
        {
            if (currentId == id) return;
            currentId = id;
            pigment = id switch
            {
                "no_signal" => new Color32(62, 94, 103, 255),
                "mr_cuddles" => new Color32(155, 80, 46, 255),
                "puppet_master" => new Color32(118, 52, 72, 255),
                "other_me" => new Color32(64, 54, 91, 255),
                "uninvited" => new Color32(63, 75, 58, 255),
                _ => new Color32(159, 39, 31, 255)
            };
            SetVerticesDirty();
        }
        private static readonly Color32 DryInk = new(172, 70, 55, 190);
        private static readonly Vector2[] Edge =
        {
            new(.02f, .52f), new(.38f, .15f), new(.15f, .85f), new(.10f, .10f), new(.25f, .57f),
            new(.13f, .30f), new(.06f, .38f), new(.19f, .74f), new(.03f, .11f), new(.44f, .72f)
        };
        private float fraction;

        internal void Draw(float value)
        {
            if (Mathf.Approximately(value, fraction))
                return;
            fraction = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Band(mesh, rect, Ink, 1f);
            rect = Rect.MinMaxRect(rect.xMin + 2f, rect.yMin + 2f, rect.xMax - 2f, rect.yMax - 2f);
            Band(mesh, rect, Paper, 1f);
            rect = Rect.MinMaxRect(rect.xMin + 1f, rect.yMin + 1f, rect.xMax - 1f, rect.yMax - 1f);
            Band(mesh, rect, pigment, fraction);
            if (fraction <= 0f)
                return;
            for (int i = 1; i < Edge.Length; i++)
            {
                float start = (i - .8f) / Edge.Length;
                float end = Mathf.Min(fraction, (i - .29f) / Edge.Length);
                if (start >= end)
                    break;
                float y = rect.yMin + 2f + ((i * 3) % 4) * .8f;
                Quad(mesh, new(rect.xMin + start * rect.width, y), new(rect.xMin + start * rect.width, y + .55f),
                    new(rect.xMin + end * rect.width, y + .88f), new(rect.xMin + end * rect.width, y + .32f), DryInk);
            }
        }

        private static void Band(VertexHelper mesh, Rect rect, Color32 shade, float visible)
        {
            for (int i = 0; i + 1 < Edge.Length; i++)
            {
                float from = i / (Edge.Length - 1f);
                float to = (i + 1f) / (Edge.Length - 1f);
                if (from >= visible)
                    return;
                float end = Mathf.Min(visible, to);
                Vector2 a = Edge[i];
                Vector2 b = Vector2.Lerp(a, Edge[i + 1], Mathf.InverseLerp(from, to, end));
                float x0 = rect.xMin + from * rect.width;
                float x1 = rect.xMin + end * rect.width;
                Quad(mesh, new(x0, rect.yMin + a.x * rect.height * .25f),
                    new(x0, rect.yMax - a.y * rect.height * .25f),
                    new(x1, rect.yMax - b.y * rect.height * .25f),
                    new(x1, rect.yMin + b.x * rect.height * .25f), shade);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 shade)
        {
            int offset = mesh.currentVertCount;
            mesh.AddVert(a, shade, Vector2.zero);
            mesh.AddVert(b, shade, Vector2.zero);
            mesh.AddVert(c, shade, Vector2.zero);
            mesh.AddVert(d, shade, Vector2.zero);
            mesh.AddTriangle(offset, offset + 1, offset + 2);
            mesh.AddTriangle(offset + 2, offset + 3, offset);
        }
    }
}
