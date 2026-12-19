using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Environment
{
    // One draw for the old room and the soft shadow of the passing door frame.
    // The overlap conceals the change in scale between Adam's two poses.
    internal sealed class RoomSlideImage : RawImage
    {
        internal Vector2 Direction;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            Rect r = rectTransform.rect;
            bool horizontal = Direction.x != 0f;
            float edge = horizontal ? (Direction.x > 0f ? r.xMax : r.xMin)
                : (Direction.y > 0f ? r.yMax : r.yMin);
            var screen = ((RectTransform)rectTransform.parent).rect;
            float radius = Mathf.Min(screen.width, screen.height) * .14f;
            float progress = 1f - (horizontal ? r.width / screen.width : r.height / screen.height);
            float strength = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 7f);

            Strip(-1f, 0);
            Strip(-.58f, 100);
            Strip(-.24f, 237);
            Strip(0f, 255);
            Strip(.24f, 237);
            Strip(.58f, 100);
            Strip(1f, 0);

            void Strip(float offset, byte opacity)
            {
                float p = edge + offset * radius;
                Color32 shade = new(0, 0, 0, (byte)(opacity * strength));
                int i = mesh.currentVertCount;
                mesh.AddVert(horizontal ? new Vector2(p, r.yMin) : new Vector2(r.xMax, p), shade, Vector2.zero);
                mesh.AddVert(horizontal ? new Vector2(p, r.yMax) : new Vector2(r.xMin, p), shade, Vector2.zero);
                if (offset == -1f) return;
                mesh.AddTriangle(i - 2, i - 1, i);
                mesh.AddTriangle(i, i - 1, i + 1);
            }
        }
    }
}
