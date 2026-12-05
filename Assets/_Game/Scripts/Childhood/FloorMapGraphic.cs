using FamilyPortrait.Floors;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class FloorMapGraphic : Graphic
    {
        private FloorSession floor;
        private bool expanded;
        private Text legend;

        internal void Bind(FloorSession session, Font font)
        {
            floor = session;
            raycastTarget = false;
            RectTransform panel = rectTransform;
            panel.anchorMin = panel.anchorMax = Vector2.one;
            panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-24f, -93f);
            panel.sizeDelta = new Vector2(188f, 138f);
            legend = new GameObject("Подпись карты", typeof(RectTransform)).AddComponent<Text>();
            legend.transform.SetParent(panel, false);
            legend.font = font;
            legend.fontSize = 12;
            legend.color = new Color32(221, 193, 159, 255);
            legend.alignment = TextAnchor.MiddleCenter;
            legend.raycastTarget = false;
            var label = (RectTransform)legend.transform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.right;
            label.offsetMin = new Vector2(2, 2);
            label.offsetMax = new Vector2(-2, 24);
            legend.text = "Tab / Select  ·  развернуть";
            floor.Changed += SetVerticesDirty;
        }

        internal void ToggleSize()
        {
            expanded = !expanded;
            rectTransform.sizeDelta = expanded ? new Vector2(332f, 244f) : new Vector2(188f, 138f);
            legend.text = expanded
                ? "<color=#ECC790>◆ здесь</color>    <color=#B38A61>■ посещено</color>    <color=#BCCB9D>▪ зачищено</color>"
                : "Tab / Select  ·  развернуть";
            SetVerticesDirty();
        }

        protected override void OnDestroy()
        {
            if (floor != null)
                floor.Changed -= SetVerticesDirty;
            base.OnDestroy();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (floor == null || floor.Current == null)
                return;

            Rect panel = rectTransform.rect;
            Quad(mesh, panel, new Color32(27, 21, 17, 222));
            Quad(mesh, new Rect(panel.xMin, panel.yMax - 2f, panel.width, 2f), new Color32(136, 88, 59, 240));

            Vector2Int low = floor.Current.Cell;
            Vector2Int high = low;
            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!floor.IsVisible(room))
                    continue;
                low = Vector2Int.Min(low, room.Cell);
                high = Vector2Int.Max(high, room.Cell);
            }

            float step = Mathf.Min(expanded ? 49f : 30f, (panel.width - 18f) / (high.x - low.x + 1),
                (panel.height - 39f) / (high.y - low.y + 1));
            Vector2 origin = panel.center + Vector2.up * 10f - (Vector2)(high + low) * (step * .5f);
            Vector2 Center(FloorRoom room) => origin + (Vector2)room.Cell * step;

            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!floor.IsVisible(room) || floor.Status(room) == FloorSession.Visit.Unvisited)
                    continue;
                for (int i = 0; i < 4; i++)
                {
                    if (!floor.Layout.TryGetNeighbor(room, FloorGrid.Direction(i), out var adjacent) ||
                        !floor.IsVisible(adjacent))
                        continue;
                    if (adjacent.Id < room.Id && floor.Status(adjacent) != FloorSession.Visit.Unvisited)
                        continue;
                    Vector2 a = Center(room);
                    Vector2 b = Center(adjacent);
                    Quad(mesh, Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 1f, Mathf.Min(a.y, b.y) - 1f,
                        Mathf.Max(a.x, b.x) + 1f, Mathf.Max(a.y, b.y) + 1f), new Color32(155, 124, 92, 255));
                }
            }

            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!floor.IsVisible(room))
                    continue;
                bool current = room == floor.Current;
                FloorSession.Visit visit = floor.Status(room);
                bool visited = visit != FloorSession.Visit.Unvisited;
                Vector2 center = Center(room);
                var tile = new Rect(center - new Vector2(.38f, .29f) * step, new Vector2(.76f, .58f) * step);
                Quad(mesh, tile, current ? new Color32(236, 199, 144, 255) : visited ?
                    new Color32(172, 142, 106, 255) : new Color32(116, 95, 73, 255));
                Color32 inside = visit switch
                {
                    FloorSession.Visit.Cleared => new Color32(73, 91, 67, 255),
                    FloorSession.Visit.Active => new Color32(116, 49, 42, 255),
                    FloorSession.Visit.Visited => new Color32(82, 61, 43, 255),
                    _ => new Color32(51, 40, 31, 255)
                };
                Quad(mesh, Rect.MinMaxRect(tile.xMin + 1.5f, tile.yMin + 1.5f,
                    tile.xMax - 1.5f, tile.yMax - 1.5f), inside);
                DrawMark(mesh, room.Kind, center, step * .14f, current);
                if (visit == FloorSession.Visit.Cleared)
                    Quad(mesh, new Rect(tile.xMax - 6, tile.yMin + 3, 3, 3), new Color32(210, 218, 172, 255));
            }
        }

        private static void DrawMark(VertexHelper mesh, RoomKind kind, Vector2 center, float size, bool current)
        {
            Color32 tint = kind switch
            {
                RoomKind.Boss => new Color32(194, 80, 68, 255),
                RoomKind.Treasure => new Color32(216, 160, 83, 255),
                RoomKind.Shop => new Color32(125, 165, 140, 255),
                RoomKind.Event => new Color32(174, 151, 185, 255),
                _ => new Color32(225, 207, 165, 255)
            };
            if (kind == RoomKind.Combat && !current)
                return;

            Quad(mesh, new Rect(center.x - size, center.y - 1, size * 2f, 2f), tint);
            if (kind is RoomKind.Start or RoomKind.Treasure or RoomKind.Boss || current)
                Quad(mesh, new Rect(center.x - 1, center.y - size, 2f, size * 2f), tint);
            if (kind == RoomKind.Boss)
                Quad(mesh, new Rect(center.x - size, center.y + size * .5f, size * 2f, 2f), tint);
        }

        private static void Quad(VertexHelper mesh, Rect rectangle, Color32 color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(rectangle.xMin, rectangle.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(rectangle.xMin, rectangle.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(rectangle.xMax, rectangle.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(rectangle.xMax, rectangle.yMin), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
