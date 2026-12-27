using FamilyPortrait.Floors;
using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Floors
{
    internal enum RouteMapStyle { None, Hidden, Locked, Danger, Open }
}

namespace FamilyPortrait.Childhood
{
    internal sealed class FloorMapGraphic : Graphic
    {
        private static readonly Color32 Paper = new(228, 202, 155, 250);
        private static readonly Color32 Graphite = new(76, 62, 50, 255);
        private static readonly Color32 Grid = new(120, 111, 93, 52);
        private static readonly Color32 Seal = new(135, 49, 42, 255);
        private static readonly Color32 Green = new(62, 83, 59, 255);
        private static readonly Color32 RewardInk = new(119, 68, 23, 255);
        private static readonly Color32 RouteRiskInk = new(149, 76, 35, 255);
        private FloorSession floor;
        private bool expanded;
        internal bool Expanded => expanded;
        private RectTransform paper;
        private Text title;
        private Text legend, psycheKey;
        private bool showPsycheKey;
        private bool hintPad;
        private int hintRevision = -1;
        private string floorTitle;

        internal void Bind(FloorSession session, Font font, string chapterTitle)
        {
            floor = session;
            floorTitle = chapterTitle;
            raycastTarget = false;
            RectTransform panel = rectTransform;
            panel.anchorMin = panel.anchorMax = Vector2.one;
            panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-24f, -93f);
            panel.sizeDelta = new Vector2(188f, 138f);
            paper = UI.AlbumKit.Paste(panel.parent, "Torn plan", UI.AlbumKit.Art.leaf, 0, 0, 0, 0, -1.6f).rectTransform;
            paper.SetSiblingIndex(panel.GetSiblingIndex());
            paper.anchorMin = paper.anchorMax = paper.pivot = Vector2.one;
            FitPaper();
            title = Label("Заголовок схемы", font, 16, true);
            title.text = floorTitle ?? "План квартиры";
            legend = Label("Подпись карты", Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 11, false);
            psycheKey = Label("Пометка на полях", legend.font, 14, false);
            psycheKey.rectTransform.offsetMin = new Vector2(48, 23);
            psycheKey.rectTransform.offsetMax = new Vector2(-14, 45);
            psycheKey.alignment = TextAnchor.MiddleLeft;
            psycheKey.fontStyle = FontStyle.Bold;
            RefreshBindingHint();
            floor.Changed += OnFloorChanged;
            OnFloorChanged();
        }

        private Text Label(string label, Font font, int size, bool top)
        {
            var text = new GameObject(label, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(rectTransform, false);
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Graphite;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 9;
            text.resizeTextMaxSize = size;
            var box = text.rectTransform;
            box.anchorMin = new Vector2(0, top ? 1f : 0f);
            box.anchorMax = new Vector2(1f, top ? 1f : 0f);
            box.offsetMin = new Vector2(8f, top ? -23f : 4f);
            box.offsetMax = new Vector2(-8f, top ? -3f : 22f);
            return text;
        }

        private void FitPaper()
        {
            paper.sizeDelta = rectTransform.sizeDelta + new Vector2(25, 16);
            paper.anchoredPosition = rectTransform.anchoredPosition + new Vector2(7, 7);
        }

        internal void ToggleSize()
        {
            expanded = !expanded;
            hintRevision = -1;
            rectTransform.sizeDelta = expanded ? new Vector2(390f, 277f) : new Vector2(188f, 138f);
            FitPaper();
            UI.PaperSounds.Play(true);
            OnFloorChanged();
        }

        internal void RefreshBindingHint()
        {
            if (legend == null || expanded)
                return;
            if (hintRevision == GameControls.BindingRevision && hintPad == GameControls.UsingGamepad) return;
            hintRevision = GameControls.BindingRevision;
            hintPad = GameControls.UsingGamepad;
            legend.text = GameControls.Prompt(ControlAction.Map) + "   ·   Схема";
        }

        private bool MemoryLost => floor.HasModifier(FloorModifier.LostMemories);

        private bool DrawCell(FloorRoom room) => floor.IsVisible(room) &&
            (!MemoryLost || room == floor.Current || floor.Status(room) != FloorSession.Visit.Unvisited);

        private bool RememberDetails(FloorRoom room) => room == floor.Current || !MemoryLost || (room.ContentSeed & 3) == 0;

        private void OnFloorChanged()
        {
            if (title != null)
            {
                string mapTitle = MemoryLost ? (floorTitle == null ? "План по памяти" : floorTitle + " · по памяти") :
                    floorTitle ?? "План квартиры";
                string roomTitle = expanded && floor.Current != null
                    ? ChildhoodIISpecialRoomPlan.Title(floor.CurrentSpecialRoom) ??
                        floor.Current.Template.Title
                    : null;
                title.text = roomTitle != null
                    ? (floorTitle ?? "План квартиры") + "   /   " + roomTitle
                    : mapTitle;
            }
            var hiddenRoom = floor.RevealedPsycheRoom;
            showPsycheKey = expanded && hiddenRoom != null && DrawCell(hiddenRoom) && RememberDetails(hiddenRoom);
            psycheKey.gameObject.SetActive(showPsycheKey);
            if (showPsycheKey)
            {
                bool comfort = floor.SpecialKind(hiddenRoom) == ChildhoodIISpecialRoomKind.Consolation;
                string status = floor.PsycheChoiceMade ? "выбор сделан" :
                    floor.Status(hiddenRoom) != FloorSession.Visit.Unvisited && !floor.HasUnclaimedReward(hiddenRoom)
                        ? "все предметы уже есть" : comfort ? "один подарок" : "макс. ОЗ или монеты";
                psycheKey.text = ChildhoodIISpecialRoomPlan.Title(floor.SpecialKind(hiddenRoom)) + "   ·   " + status;
            }
            if (legend != null)
            {
                if (!expanded)
                    RefreshBindingHint();
                else if (HasKnownOptionalRoute())
                    legend.text = MemoryLost
                        ? "● здесь   ✓ зачищено   ╫ заперто   ··· риск   − выход"
                        : "● здесь   ◆ награда   ✓ зачищено   ╫ заперто   ··· риск";
                else
                    legend.text = MemoryLost
                        ? "● здесь   ✓ зачищено   · короткая черта: выход"
                        : $"<color=#{ColorUtility.ToHtmlStringRGB(SemanticInk(Seal, true))}>● здесь</color>   " +
                          $"<color=#{ColorUtility.ToHtmlStringRGB(RewardInk)}>◆ награда</color>   " +
                          $"<color=#{ColorUtility.ToHtmlStringRGB(SemanticInk(Green, false))}>✓ зачищено</color>   × испытание  ◧ сделка";
            }
            SetVerticesDirty();
        }

        internal void RefreshPalette() => OnFloorChanged();

        // Dark ink variants keep the map readable on light paper, independently of world effects.
        internal static Color SemanticInk(Color original, bool danger)
        {
            Color ink = AccessibilitySettings.ColorMode switch
            {
                AccessibilityColorMode.Protanopia => danger ? new Color32(122, 54, 18, 255) : new Color32(25, 66, 120, 255),
                AccessibilityColorMode.Deuteranopia => danger ? new Color32(118, 58, 17, 255) : new Color32(40, 59, 129, 255),
                AccessibilityColorMode.Tritanopia => danger ? new Color32(128, 32, 63, 255) : new Color32(10, 78, 70, 255),
                _ => original
            };
            ink.a = original.a;
            return ink;
        }

        private bool HasKnownOptionalRoute()
        {
            if (floor.Layout == null)
                return false;
            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!DrawCell(room) || floor.Status(room) == FloorSession.Visit.Unvisited)
                    continue;
                for (int i = 0; i < 4; i++)
                    if (floor.RouteStyle(room, FloorGrid.Direction(i)) is RouteMapStyle.Locked or RouteMapStyle.Danger)
                        return true;
            }
            return false;
        }

        protected override void OnDestroy()
        {
            if (floor != null)
                floor.Changed -= OnFloorChanged;
            base.OnDestroy();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (floor == null || floor.Current == null)
                return;

            Rect panel = rectTransform.rect;
            // The ripped sheet is behind the dynamic plan, so its texture never rebuilds on room changes.
            for (float x = panel.xMin + 13; x < panel.xMax - 8; x += 12)
                Stroke(mesh, new Vector2(x, panel.yMin + 7), new Vector2(x + .24f, panel.yMax - 6), .6f, Grid);
            for (float y = panel.yMin + 12; y < panel.yMax - 8; y += 12)
                Stroke(mesh, new Vector2(panel.xMin + 6, y), new Vector2(panel.xMax - 6, y + .24f), .6f, Grid);
            Stroke(mesh, new Vector2(panel.xMin + 6, panel.yMax - 22f),
                new Vector2(panel.xMax - 6, panel.yMax - 23f), .9f, new Color32(137, 65, 50, 140));

            if (showPsycheKey)
            {
                Stroke(mesh, new Vector2(panel.xMin + 12, panel.yMin + 47),
                    new Vector2(panel.xMax - 12, panel.yMin + 48), .9f, new Color32(137, 65, 50, 140));
                DrawPsycheSeal(mesh, floor.SpecialKind(floor.RevealedPsycheRoom),
                    new Vector2(panel.xMin + 31, panel.yMin + 34), 10f, false, false);
                panel.yMin += 24f;
            }
            Vector2Int low = floor.Current.Cell;
            Vector2Int high = low;
            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!DrawCell(room))
                    continue;
                low = Vector2Int.Min(low, room.Cell);
                high = Vector2Int.Max(high, room.Cell);
            }

            float step = Mathf.Min(expanded ? 47f : 27f, (panel.width - 22f) / (high.x - low.x + 1),
                (panel.height - 51f) / (high.y - low.y + 1));
            Vector2 origin = panel.center - (Vector2)(high + low) * (step * .5f);
            Vector2 Center(FloorRoom room) => origin + (Vector2)room.Cell * step;

            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!DrawCell(room) || floor.Status(room) == FloorSession.Visit.Unvisited)
                    continue;
                for (int i = 0; i < 4; i++)
                {
                    RoomExits side = FloorGrid.Direction(i);
                    if (!floor.Layout.TryGetNeighbor(room, side, out var adjacent))
                        continue;
                    RouteMapStyle route = floor.RouteStyle(room, side);
                    var specialNeighbor = floor.SpecialKind(adjacent);
                    bool undisclosedSpecial = (specialNeighbor is ChildhoodIISpecialRoomKind.WrongDoor or
                        ChildhoodIISpecialRoomKind.BehindTheWall) && !floor.IsVisible(adjacent);
                    if (route == RouteMapStyle.Hidden || undisclosedSpecial ||
                        route == RouteMapStyle.None && !floor.IsVisible(adjacent))
                        continue;
                    bool neighborShown = DrawCell(adjacent);
                    if (neighborShown && adjacent.Id < room.Id && floor.Status(adjacent) != FloorSession.Visit.Unvisited)
                        continue;

                    Vector2 from = Center(room);
                    Vector2 to = Center(adjacent);
                    Vector2 toward = (to - from).normalized;
                    float fromEdge = EdgeDistance(TileSize(room, step), toward);
                    // A known gate may still have only a stub under Lost Memories; its far tile
                    // never contributes its size or position to the visible connector.
                    if (!neighborShown)
                    {
                        Vector2 end = from + toward * (fromEdge + step * .14f);
                        DrawConnector(mesh, from, end, from + toward * fromEdge, end, route, step, true);
                        continue;
                    }
                    float toEdge = EdgeDistance(TileSize(adjacent, step), toward);
                    DrawConnector(mesh, from, to, from + toward * fromEdge, to - toward * toEdge,
                        route, step, false);
                }
            }

            foreach (FloorRoom room in floor.Layout.Rooms)
            {
                if (!DrawCell(room))
                    continue;
                bool current = room == floor.Current;
                FloorSession.Visit visit = floor.Status(room);
                Vector2 center = Center(room);
                Vector2 size = TileSize(room, step);
                var tile = new Rect(center - size * .5f, size);
                Color32 inside = visit switch
                {
                    FloorSession.Visit.Cleared => new Color32(191, 194, 139, 255),
                    FloorSession.Visit.Active => new Color32(212, 150, 114, 255),
                    FloorSession.Visit.Visited => new Color32(214, 176, 128, 255),
                    _ => new Color32(232, 209, 161, 255)
                };
                Color32 outInk = SemanticInk(Seal, true);
                Color32 clearInk = SemanticInk(Green, false);
                if (AccessibilitySettings.ColorMode != AccessibilityColorMode.Standard)
                {
                    if (visit == FloorSession.Visit.Active)
                        inside = Color.Lerp(Paper, outInk, .24f);
                    else if (visit == FloorSession.Visit.Cleared)
                        inside = Color.Lerp(Paper, clearInk, .17f);
                }
                bool rememberDetails = RememberDetails(room);
                var special = floor.SpecialKind(room);
                if (rememberDetails && PsycheRoomPlan.IsPsyche(special))
                {
                    DrawPsycheSeal(mesh, special, center, size.x * .5f, current, floor.PsycheChoiceMade);
                    continue;
                }
                var cutouts = rememberDetails ? floor.RoomCutouts(room) : default;
                if (cutouts.IsEmpty)
                {
                    Quad(mesh, tile, inside);
                    Outline(mesh, tile, current ? 2f : 1f, current ? outInk : Graphite);
                }
                else
                    DrawShapeTile(mesh, tile, room.Template.RoomSize, cutouts, inside,
                        current ? outInk : Graphite, current ? 2f : 1f);
                float markSize = Mathf.Min(step * .14f, Mathf.Min(size.x, size.y) * .29f);
                if (special != ChildhoodIISpecialRoomKind.None && rememberDetails && visit != FloorSession.Visit.Unvisited)
                    DrawSpecialMark(mesh, special, center, markSize, current);
                else
                    DrawMark(mesh, rememberDetails && special == ChildhoodIISpecialRoomKind.None
                        ? room.Kind : RoomKind.Combat, center, markSize, current);
                if (rememberDetails && floor.HasUnclaimedReward(room))
                {
                    float radius = Mathf.Min(Mathf.Clamp(step * .12f, 1.3f, 4.2f),
                        Mathf.Min(size.x, size.y) * .24f);
                    Vector2 stamp = new(cutouts.IsEmpty ? tile.xMax - radius - .65f : center.x,
                        tile.yMax - radius - .65f);
                    Quad(mesh, stamp + Vector2.up * radius, stamp + Vector2.right * radius,
                        stamp + Vector2.down * radius, stamp + Vector2.left * radius, RewardInk);
                }
                if (visit == FloorSession.Visit.Cleared && step > 12 && Mathf.Min(size.x, size.y) > 5.5f)
                {
                    Vector2 v = new(cutouts.IsEmpty ? tile.xMax - 4.5f : center.x - 1f, tile.yMin + 3.4f);
                    Stroke(mesh, v + new Vector2(-2, 0), v + new Vector2(0, -1.6f), 1.1f, clearInk);
                    Stroke(mesh, v + new Vector2(0, -1.6f), v + new Vector2(3.2f, 3f), 1.1f, clearInk);
                }
            }
        }

        // The shape uses the same logical cell and cardinal connectors as every
        // other room. Subdivide only at authored corner boundaries, then trace
        // the exposed edges so there are no internal "wall" lines on the map.
        private static void DrawShapeTile(VertexHelper mesh, Rect tile, Vector2 size,
            System.ReadOnlySpan<Vector4> cutouts, Color32 fill, Color32 ink, float width)
        {
            var xs = new System.Collections.Generic.List<float>(6) { -size.x * .5f, size.x * .5f };
            var zs = new System.Collections.Generic.List<float>(6) { -size.y * .5f, size.y * .5f };
            foreach (Vector4 cut in cutouts)
            {
                if (!xs.Contains(cut.x)) xs.Add(cut.x);
                if (!xs.Contains(cut.z)) xs.Add(cut.z);
                if (!zs.Contains(cut.y)) zs.Add(cut.y);
                if (!zs.Contains(cut.w)) zs.Add(cut.w);
            }
            xs.Sort(); zs.Sort();
            int nx = xs.Count - 1, nz = zs.Count - 1;
            var playable = new bool[nx,nz];
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    playable[x,z] = !RoomTemplate.IsShapeVoid(
                        new Vector3((xs[x]+xs[x+1])*.5f, 0f, (zs[z]+zs[z+1])*.5f), cutouts);

            Vector2 ToMap(float x, float z) => tile.center +
                new Vector2(x / size.x * tile.width, z / size.y * tile.height);
            bool Live(int x, int z) => x >= 0 && x < nx && z >= 0 && z < nz && playable[x,z];
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    if (!playable[x,z]) continue;
                    Vector2 a = ToMap(xs[x], zs[z]), b = ToMap(xs[x+1], zs[z+1]);
                    Quad(mesh, new Rect(a,b-a), fill);
                }
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    if (!playable[x,z]) continue;
                    Vector2 a = ToMap(xs[x],zs[z]), b = ToMap(xs[x+1],zs[z+1]);
                    Vector2 c = new(a.x,b.y), d = new(b.x,a.y);
                    if (!Live(x-1,z)) Stroke(mesh,a,c,width,ink);
                    if (!Live(x+1,z)) Stroke(mesh,d,b,width,ink);
                    if (!Live(x,z-1)) Stroke(mesh,a,d,width,ink);
                    if (!Live(x,z+1)) Stroke(mesh,c,b,width,ink);
                }
        }

        private static float EdgeDistance(Vector2 size, Vector2 toward) =>
            (Mathf.Abs(toward.x) * size.x + Mathf.Abs(toward.y) * size.y) * .5f;

        private static void DrawConnector(VertexHelper mesh, Vector2 from, Vector2 to, Vector2 visibleStart,
            Vector2 visibleEnd, RouteMapStyle route, float step, bool stub)
        {
            if (route is RouteMapStyle.None or RouteMapStyle.Open)
            {
                Stroke(mesh, from, to, stub ? 1.15f : 1.5f, Graphite);
                return;
            }

            Color32 riskInk = SemanticInk(RouteRiskInk, true);
            Color32 gateInk = SemanticInk(Seal, true);
            Vector2 delta = visibleEnd - visibleStart;
            float length = delta.magnitude;
            if (length <= .01f)
                return;

            Vector2 center = (visibleStart + visibleEnd) * .5f;
            Vector2 along = delta / length;
            Vector2 perpendicular = new Vector2(-along.y, along.x);
            if (route == RouteMapStyle.Danger)
            {
                // Tiny maps may only leave a one-pixel gap between two wide rooms:
                // in that case draw the same three dashes across it rather than along it.
                if (length < 4.5f)
                {
                    float width = Mathf.Min(length * .44f, .8f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 mark = center + perpendicular * (i * 1.8f);
                        Stroke(mesh, mark - along * width, mark + along * width, .95f, riskInk);
                    }
                }
                else
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i / 3f;
                        Stroke(mesh, visibleStart + delta * a, visibleStart + delta * (a + .21f), 1.6f, riskInk);
                    }
                return;
            }

            Stroke(mesh, from, to, stub ? 1.15f : 1.5f, gateInk);
            Vector2 bar = perpendicular * Mathf.Clamp(step * .12f, 1.7f, 3.65f);
            float offset = Mathf.Min(length * .23f, 1.5f);
            Stroke(mesh, center - along * offset - bar, center - along * offset + bar, 1.15f, gateInk);
            if (length > 2.5f)
                Stroke(mesh, center + along * offset - bar, center + along * offset + bar, 1.15f, gateInk);
        }

        private Vector2 TileSize(FloorRoom room, float step)
        {
            if (room == floor.RevealedPsycheRoom && RememberDetails(room))
                return Vector2.one * step * .88f;
            Vector2 ordinary = new(.68f, .56f);
            Vector2 authored = room.Template.RoomSize;
            Vector2 effective = floor.RoomDimensions(room);
            // School's authored hall/closet variants also need to read at their
            // actual proportions, including the boss and the supply room.
            if (room.Kind != RoomKind.Combat &&
                (!room.Template.SchoolFormatEnvironment || effective == authored))
                return ordinary * step;
            float xRatio = authored.x > 0f ? effective.x / authored.x : 1f;
            float yRatio = authored.y > 0f ? effective.y / authored.y : 1f;
            // Keep each drawing inside its logical cell so doors and nearby rooms stay separate.
            return new Vector2(Mathf.Clamp(ordinary.x * xRatio, .26f, .87f),
                Mathf.Clamp(ordinary.y * yRatio, .24f, .81f)) * step;
        }

        // The same fabric canopy and torn cassette are inlaid in the physical thresholds.
        // Keep both silhouettes legible on the small plan without relying on ink colour.
        private static void DrawPsycheSeal(VertexHelper mesh, ChildhoodIISpecialRoomKind kind,
            Vector2 center, float r, bool current, bool taken)
        {
            bool comfort = kind == ChildhoodIISpecialRoomKind.Consolation;
            Color32 ink = comfort ? new Color32(43, 74, 73, 255) : new Color32(102, 39, 43, 255);
            if (AccessibilitySettings.ColorMode != AccessibilityColorMode.Standard) ink = Graphite;
            if (taken) ink = new Color32(115, 99, 81, 255);
            Color32 light = comfort ? new Color32(255, 227, 144, 255) : new Color32(255, 205, 182, 255);
            Vector2 P(float x, float y) => center + new Vector2(x, y) * r;
            void Line(float a, float b, float c, float d, float width) =>
                Stroke(mesh, P(a, b), P(c, d), Mathf.Max(1f, r * width), light);
            if (current)
                Outline(mesh, new Rect(P(-1, -1), Vector2.one * (r * 2)), Mathf.Max(1, r * .14f), SemanticInk(Seal, true));
            if (comfort)
            {
                Quad(mesh, P(-.95f, -.77f), P(-.80f, .4f), P(0, .98f), P(0, -.77f), ink);
                Quad(mesh, P(0, -.77f), P(0, .98f), P(.80f, .4f), P(.95f, -.77f), ink);
                Line(-.58f, -.48f, 0, .55f, .24f);
                Line(0, .55f, .58f, -.48f, .24f);
                if (r > 7) Line(-.12f, -.36f, .12f, -.36f, .25f);
            }
            else
            {
                Quad(mesh, P(-1, 0), P(0, 1), P(1, 0), P(0, -1), ink);
                Line(.12f, .7f, -.25f, -.03f, .24f);
                Line(-.34f, -.03f, .32f, .09f, .23f);
                Line(.24f, .14f, -.14f, -.69f, .24f);
            }
            if (taken)
            {
                Stroke(mesh, P(-.85f, -.8f), P(.85f, .8f), Mathf.Max(2, r * .32f), Paper);
                Stroke(mesh, P(-.85f, -.8f), P(.85f, .8f), Mathf.Max(1, r * .15f), Graphite);
            }
        }

        private static void DrawSpecialMark(VertexHelper mesh, ChildhoodIISpecialRoomKind kind,
            Vector2 center, float s, bool current)
        {
            if (s < 1.3f)
                return;
            Color32 tint = current ? (Color32)SemanticInk(Seal, true) : Graphite;
            float w = Mathf.Max(1f, s * .26f);
            void Mark(float x0, float y0, float x1, float y1) =>
                Stroke(mesh, center + new Vector2(x0, y0) * s, center + new Vector2(x1, y1) * s, w, tint);
            void Box(float x0, float y0, float x1, float y1) =>
                Outline(mesh, new Rect(center + new Vector2(x0, y0) * s, new Vector2(x1 - x0, y1 - y0) * s), w, tint);
            switch (kind)
            {
                case ChildhoodIISpecialRoomKind.LostAndFound: // Two offset paper tags.
                    Box(-.9f, -.61f, .22f, .37f);
                    Mark(-.18f, .56f, .85f, .75f); Mark(.85f, .75f, 1f, -.26f); Mark(1f, -.26f, .48f, -.35f);
                    break;
                case ChildhoodIISpecialRoomKind.TheBargain: // Hand-drawn scales.
                    Mark(-.98f, .34f, .98f, .34f); Mark(0f, .83f, 0f, -.79f); Mark(-.5f, -.79f, .5f, -.79f);
                    Mark(-.83f, .33f, -.58f, -.2f); Mark(.83f, .33f, .58f, -.2f);
                    break;
                case ChildhoodIISpecialRoomKind.WrongDoor:
                    Mark(-.71f, -.84f, -.72f, .68f); Mark(-.72f, .68f, .65f, .87f);
                    Mark(.65f, .87f, .82f, -.58f); Mark(.16f, -.09f, .45f, -.09f);
                    break;
                case ChildhoodIISpecialRoomKind.TheCollector:
                    Box(-.93f, -.58f, .89f, .14f); Box(-.59f, .14f, .5f, .7f);
                    Mark(-.45f, -.2f, .43f, -.2f);
                    break;
                case ChildhoodIISpecialRoomKind.BehindTheWall:
                    Mark(-.98f, .39f, -.26f, .39f); Mark(.23f, .39f, 1f, .39f);
                    Mark(-.98f, -.5f, -.45f, -.5f); Mark(.43f, -.5f, 1f, -.5f);
                    Mark(.12f, .87f, -.24f, -.15f); Mark(-.24f, -.15f, .27f, -.18f);
                    Mark(.27f, -.18f, -.11f, -.88f);
                    break;
                case ChildhoodIISpecialRoomKind.DoubleTrouble:
                    Mark(-.94f, -.73f, -.4f, .65f); Mark(-.4f, .65f, .03f, -.38f);
                    Mark(.03f, -.38f, .46f, .65f); Mark(.46f, .65f, 1f, -.73f);
                    break;
                case ChildhoodIISpecialRoomKind.SecondChance:
                    Mark(.65f, .67f, -.5f, .67f); Mark(-.5f, .67f, -.82f, .12f);
                    Mark(-.82f, .12f, -.53f, -.63f); Mark(-.53f, -.63f, .74f, -.63f);
                    Mark(.27f, .96f, .65f, .67f); Mark(.65f, .67f, .3f, .34f);
                    break;
                case ChildhoodIISpecialRoomKind.QuietRoom:
                    Mark(-.64f, -.65f, .64f, -.65f); Mark(-.94f, .19f, -.68f, -.32f);
                    Mark(-.68f, -.32f, .68f, -.32f); Mark(.68f, -.32f, .94f, .19f);
                    Mark(-.47f, .37f, -.37f, .66f); Mark(.1f, .34f, .21f, .63f);
                    break;
            }
        }

        private static void DrawMark(VertexHelper mesh, RoomKind kind, Vector2 center, float s, bool current)
        {
            if (s < 1.3f)
                return;
            Color32 tint = current || kind == RoomKind.Boss ? (Color32)SemanticInk(Seal, true) : Graphite;
            float w = Mathf.Max(1f, s * .3f);
            void Mark(float x0, float y0, float x1, float y1) =>
                Stroke(mesh, center + new Vector2(x0, y0) * s, center + new Vector2(x1, y1) * s, w, tint);
            switch (kind)
            {
                case RoomKind.Start: // Roof and threshold.
                    Mark(-1, 0, 0, .85f); Mark(0, .85f, 1, 0);
                    Mark(-.68f, 0, -.68f, -.75f); Mark(-.68f, -.75f, .68f, -.75f); Mark(.68f, -.75f, .68f, 0);
                    break;
                case RoomKind.Treasure: // Parcels, not a copied crown.
                    Outline(mesh, new Rect(center - Vector2.one * s * .72f, Vector2.one * s * 1.44f), w, tint);
                    Mark(0, -.7f, 0, .83f); Mark(-.75f, .16f, .75f, .16f);
                    break;
                case RoomKind.Shop:
                    Mark(-.82f, .72f, .82f, .72f); Mark(-.72f, .63f, -.54f, -.72f);
                    Mark(-.54f, -.72f, .54f, -.72f); Mark(.54f, -.72f, .72f, .63f);
                    Mark(-.6f, .14f, .6f, .14f);
                    break;
                case RoomKind.Event:
                    Outline(mesh, new Rect(center - new Vector2(s, s *.66f), new Vector2(2 * s, 1.32f * s)), w, tint);
                    Mark(-.65f, -.3f, -.15f, .32f); Mark(-.15f, .32f, .46f, -.28f);
                    break;
                case RoomKind.Choice:
                    Mark(0f, -.8f, 0f, 0f); Mark(0f, 0f, -.8f, .75f); Mark(0f, 0f, .8f, .75f);
                    break;
                case RoomKind.Sonya:
                    Mark(-.8f, -.8f, -.8f, .74f); Mark(-.8f, .74f, .8f, .74f);
                    Mark(.8f, .74f, .8f, -.8f); Mark(-.45f, -.17f, .45f, -.17f);
                    break;
                case RoomKind.Abandoned:
                    Mark(-.82f, -.7f, .82f, -.7f); Mark(-.7f, -.7f, -.7f, .65f);
                    Mark(.7f, -.7f, .7f, .3f); Mark(-.7f, .65f, .13f, .41f);
                    break;
                case RoomKind.Curse: // Split mirror.
                    Outline(mesh, new Rect(center - new Vector2(s * .66f, s * .92f),
                        new Vector2(s * 1.32f, s * 1.84f)), w, tint);
                    Mark(-.38f, .82f, .08f, .16f); Mark(.08f, .16f, -.15f, -.14f);
                    Mark(-.15f, -.14f, .39f, -.82f);
                    break;
                case RoomKind.Challenge: // Two crossed rehearsal sticks.
                    Mark(-.78f, -.75f, .76f, .78f); Mark(-.76f, .78f, .78f, -.75f);
                    Mark(-.88f, .61f, -.61f, .88f); Mark(.61f, .88f, .88f, .61f);
                    break;
                case RoomKind.Boss:
                    Mark(-.98f, .8f, -.61f, -.75f); Mark(-.61f, -.75f, 0, .2f);
                    Mark(0, .2f, .55f, -.75f); Mark(.55f, -.75f, .98f, .8f);
                    break;
                case RoomKind.Secret:
                    Mark(-.6f, .55f, 0, 1); Mark(0, 1, .6f, .56f);
                    Mark(.6f, .56f, -.06f, -.13f); Mark(-.06f, -.13f, -.06f, -.4f);
                    Mark(-.06f, -.85f, .02f, -.85f);
                    break;
                default:
                    if (current)
                    {
                        Mark(-.8f, 0, 0, .7f); Mark(0, .7f, .8f, 0);
                        Mark(.8f, 0, 0, -.7f); Mark(0, -.7f, -.8f, 0);
                    }
                    break;
            }
        }

        private static void Outline(VertexHelper mesh, Rect r, float width, Color32 color)
        {
            var p = new Vector2(r.xMin, r.yMin);
            var q = new Vector2(r.xMin, r.yMax);
            var s = new Vector2(r.xMax, r.yMax);
            var t = new Vector2(r.xMax, r.yMin);
            Stroke(mesh, p, q, width, color);
            Stroke(mesh, q, s, width, color);
            Stroke(mesh, s, t, width, color);
            Stroke(mesh, t, p, width, color);
        }

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 delta = b - a;
            Vector2 n = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            Quad(mesh, a + n, a - n, b - n, b + n, color);
        }

        private static void Quad(VertexHelper mesh, Rect rect, Color32 color) =>
            Quad(mesh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin), color);

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
