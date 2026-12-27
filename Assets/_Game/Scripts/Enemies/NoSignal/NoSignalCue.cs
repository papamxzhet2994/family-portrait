using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    internal enum CableCueStage { Single, BothWarn, EchoWarn, EchoStrike, FirstStrike }
    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class NoSignalCue : MonoBehaviour
    {
        [SerializeField] private Material ribbon;
        private readonly List<Vector3> vertices = new(1536);
        private readonly List<int> indices = new(2304);
        private readonly List<Color> colors = new(1536);
        private Mesh mesh;
        private MeshRenderer surface;
        private Material temporary;
        private float height;

        private void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            if (ribbon != null)
                surface.sharedMaterial = ribbon;
            else if (surface.sharedMaterial == null &&
                Shader.Find("FamilyPortrait/ScreamRibbon") is Shader shader)
            {
                temporary = new Material(shader);
                surface.sharedMaterial = temporary;
            }
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            mesh = new Mesh { name = "No Signal · danger layout" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            Clear();
        }

        public void Clear()
        {
            if (surface != null)
                surface.enabled = false;
        }

        internal void Draw(NoSignalAttack mode, Rect area, Vector2 origin, Vector2 cableEnd,
            float floor, float progress, bool conducting, bool flipped, float cableWidth, int channel,
            Vector2 echoEnd = default, CableCueStage echoStage = CableCueStage.Single)
        {
            if (mesh == null)
                return;
            ResetGeometry(floor);
            float t = Mathf.Clamp01(progress);
            float gain = Mathf.Lerp(.69f, .89f, AccessibilitySettings.FlashIntensity);
            var ink = mode switch
            {
                NoSignalAttack.Static => new Color(.57f, .84f, .72f),
                _ => new Color(.90f, .49f, .43f)
            };
            ink = CombatVisuals.Hazard(ink);
            ink.a = gain * (conducting ? .88f : Mathf.Lerp(.56f, .79f, t));
            Color fill = new(ink.r, ink.g, ink.b, ink.a * (conducting ? .29f : .13f));
            if (mode == NoSignalAttack.Static)
            {
                for (int i = 0; i < 4; i++)
                {
                    Rect tile = NoSignalPattern.Tile(area, i, flipped);
                    if (channel == 1 && (i == 0 || i == 3))
                        continue;
                    Patch(tile, ink, fill);
                    StaticInterference(tile, ink, t, conducting, i);
                }
            }
            else
            {
                if (echoStage is CableCueStage.Single or CableCueStage.BothWarn or CableCueStage.FirstStrike)
                    Cable(origin, cableEnd, cableWidth, ink, fill, conducting);
                if (echoStage is CableCueStage.BothWarn or CableCueStage.EchoWarn or CableCueStage.FirstStrike)
                {
                    Color echo = new(.76f, .82f, 1f, ink.a * (echoStage == CableCueStage.BothWarn ? .75f : 1f));
                    CableDashed(origin, echoEnd, cableWidth, CombatVisuals.Hazard(echo));
                }
                else if (echoStage == CableCueStage.EchoStrike)
                {
                    Color echo = new(.77f, .87f, 1f, ink.a);
                    echo = CombatVisuals.Hazard(echo);
                    Cable(origin, echoEnd, cableWidth, echo, new Color(echo.r, echo.g, echo.b, echo.a * .29f), true);
                }

            }
            CommitGeometry();
        }

        // CRT phosphor builds from the far edge of the locked tile, then lifts out of
        // the floor as broken scanlines. The existing Patch stays the damage boundary.
        // Never place elevated geometry outside the tile, including on reduced effects.
        private void StaticInterference(Rect tile, Color ink, float t, bool conducting, int tileIndex)
        {
            if (tile.width <= .25f || tile.height <= .25f)
                return;
            float density = CombatVisuals.Density;
            float flash = AccessibilitySettings.FlashIntensity;
            float inset = Mathf.Min(.16f, Mathf.Min(tile.width, tile.height) * .10f);
            float left = tile.xMin + inset, right = tile.xMax - inset;
            float bottom = tile.yMin + inset, top = tile.yMax - inset;
            Color guide = StaticTint(ink, .30f);
            int rows = CombatVisuals.Details(8, 4);
            for (int row = 1; row <= rows; row++)
            {
                float z = Mathf.Lerp(bottom, top, row / (rows + 1f));
                Line(new Vector2(left, z), new Vector2(right, z), .024f, guide);
            }

            // Stable corner marks and a progressive scan head show direction and timing
            // without relying on colour, flicker or decorative particles.
            float bracket = Mathf.Min(.33f, (right - left) * .20f);
            float tick = Mathf.Min(.22f, (top - bottom) * .15f);
            Color bracketInk = StaticTint(ink, .77f);
            for (int corner = 0; corner < 4; corner++)
            {
                bool onRight = (corner & 1) != 0, onTop = (corner & 2) != 0;
                Vector2 pin = new(onRight ? right : left, onTop ? top : bottom);
                Line(pin, pin + new Vector2(onRight ? -bracket : bracket, 0), .052f, bracketInk);
                Line(pin, pin + new Vector2(0, onTop ? -tick : tick), .052f, bracketInk);
            }

            if (!conducting)
            {
                float scan = Mathf.Lerp(bottom, top, t);
                float tail = Mathf.Max(bottom, scan - Mathf.Min(.48f, (top - bottom) * .16f));
                Quad(new Vector2(left, tail), new Vector2(right, tail), new Vector2(right, scan),
                    new Vector2(left, scan), StaticTint(ink, .16f));
                Line(new Vector2(left, scan), new Vector2(right, scan), .085f, StaticTint(ink, .93f));
                return;
            }

            // Continuous rise and decay rather than a full-screen flash. At zero
            // effects the original floor outline and the solid strike remain readable.
            float burst = Mathf.SmoothStep(0f, 1f, t / .13f) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .98f, t)));
            float sweep = Mathf.Lerp(bottom, top, t);
            float breadth = Mathf.Min(.45f, (top - bottom) * .16f);
            for (int row = -1; row <= 1; row++)
            {
                float z = Mathf.Clamp(sweep + row * breadth, bottom, top);
                Line(new Vector2(left, z), new Vector2(right, z),
                    row == 0 ? .12f : .042f, StaticTint(ink, row == 0 ? .93f : .48f));
            }

            if (density <= .01f || burst <= .01f)
                return;
            int columns = CombatVisuals.Details(7, 2);
            float width = right - left, depth = top - bottom;
            float liftScale = Mathf.Lerp(.38f, 1f, flash);
            Color shadow = StaticTint(ink, .29f * burst, .24f);
            Color glass = StaticTint(ink, .48f * burst, .63f);
            Color edge = StaticTint(ink, .83f * burst);
            for (int i = 0; i < columns; i++)
            {
                // Inset each panel in its own cell. A deterministic phase offsets
                // the torn strips; no random calls or per-frame particle objects.
                float n = (i + .5f) / columns;
                float center = Mathf.Lerp(left, right, n);
                float half = Mathf.Min(.24f, width / columns * .30f);
                float phase = tileIndex * 1.77f + i * 2.19f;
                float z = Mathf.Clamp(sweep + Mathf.Sin(phase + t * 2.1f) * depth * .17f,
                    bottom + depth * .10f, top - depth * .10f);
                float zBack = Mathf.Min(top, z + Mathf.Min(.13f, depth * .055f));
                float h = (.44f + .27f * (Mathf.Sin(phase) * .5f + .5f)) *
                    burst * liftScale;
                float lean = half * .32f;
                Vector3 a = new(center - half, 0f, z), b = new(center + half, 0f, z);
                Vector3 c = new(center + half - lean, h, zBack);
                Vector3 d = new(center - half + lean, h * .76f, zBack);
                RasterFace(a, b, c, shadow, glass);
                RasterFace(a, c, d, glass, edge);
                for (int stripe = 1; stripe <= 3; stripe++)
                {
                    float f = stripe / 4f;
                    Vector3 stripeL = Vector3.Lerp(a, d, f), stripeR = Vector3.Lerp(b, c, f);
                    RasterEdge(stripeL, stripeR, Mathf.Min(.025f, h * .075f), edge);
                }
                // A detached phosphor fragment lifts behind the panel, stays
                // inside the same danger rectangle and dissolves with the strike.
                if (density > .62f && flash > .25f && i % 2 == 0)
                {
                    float pixelZ = Mathf.Clamp(zBack + depth * .065f, bottom, top);
                    float pixel = half * .35f;
                    Vector3 p = new(center, h + .18f * burst, pixelZ);
                    RasterFace(p + new Vector3(-pixel, 0f, 0f), p + new Vector3(pixel, 0f, 0f),
                        p + new Vector3(0f, .11f * burst, 0f), glass, edge);
                }
            }
        }

        private static Color StaticTint(Color ink, float alpha, float shade = 1f) =>
            new Color(ink.r * shade, ink.g * shade, ink.b * shade, ink.a * alpha);

        private void CableDashed(Vector2 origin, Vector2 end, float width, Color ink)
        {
            Vector2 heading = (end - origin).normalized;
            Vector2 side = new Vector2(-heading.y, heading.x) * width;
            float length = Vector2.Distance(origin, end);
            for (float distance = 0f; distance < length; distance += .54f)
            {
                Vector2 from = origin + heading * distance, to = origin + heading * Mathf.Min(length, distance + .27f);
                Line(from - side, to - side, .044f, ink);
                Line(from + side, to + side, .044f, ink);
            }
            Color none = new(0f, 0f, 0f, 0f);
            CableCap(end, heading, width, ink, none);
        }

        private void Cable(Vector2 origin, Vector2 end, float width, Color ink, Color fill, bool conducting)
        {
            Vector2 span = end - origin;
            float length = span.magnitude;
            if (length <= .01f)
                return;
            Vector2 heading = span / length;
            Vector2 side = new Vector2(-heading.y, heading.x) * width;
            Quad(origin - side, origin + side, end + side, end - side, fill);
            CableCap(origin, -heading, width, ink, fill);
            CableCap(end, heading, width, ink, fill);
            Line(origin - side, end - side, .044f, ink);
            Line(origin + side, end + side, .044f, ink);
            if (!conducting)
            {
                for (int i = 1; i < 9; i++)
                {
                    float u = i / 9f;
                    Vector2 start = Vector2.Lerp(origin, end, u);
                    Line(start, start + side * ((i & 1) == 0 ? 1f : -1f) + heading * .29f, .044f, ink);
                }
            }
        }

        internal void DrawRaster(Rect area, Rect safe, float floor, float progress, bool active, bool reverse, int pass)
        {
            if (mesh == null)
                return;
            ResetGeometry(floor);
            bool reduced = AccessibilitySettings.FlashIntensity < .65f;
            float gain = reduced ? .71f : .91f;
            float t = Mathf.Clamp01(progress);
            DrawRasterCorridor(area, safe, gain, reduced);

            Color head = Color.Lerp(new Color(.37f, .83f, 1f, gain),
                new Color(.93f, .64f, 1f, gain), pass / 2f);
            head = CombatVisuals.Hazard(head);
            float start = reverse ? area.yMax - .11f : area.yMin + .11f;
            if (safe.xMin > area.xMin + .01f)
                RasterSide(area, area.xMin, safe.xMin, start, t, active, reverse, head, reduced, true);
            if (safe.xMax < area.xMax - .01f)
                RasterSide(area, safe.xMax, area.xMax, start, t, active, reverse, head, reduced, false);
            CommitGeometry();
        }

        private static readonly int[] RasterSides = { -1, 1 };

        private void DrawRasterCorridor(Rect area, Rect safe, float gain, bool reduced)
        {
            Color chalk = CombatVisuals.Safe(new Color(.83f, .98f, .88f, gain));
            Color backing = new(.053f, .091f, .084f, gain * .94f);
            Color wash = CombatVisuals.Safe(new Color(.28f, .77f, .58f, reduced ? .06f : .092f));
            Quad(safe.min, new Vector2(safe.xMax, safe.yMin), safe.max,
                new Vector2(safe.xMin, safe.yMax), wash);

            // These are fixed borders of the current safe rectangle, not timers or moving hazards.
            float inset = Mathf.Min(.095f, safe.width * .08f);
            float arrow = Mathf.Min(.37f, safe.width * .18f);
            float halfTick = Mathf.Min(.15f, area.height * .027f);
            int pairs = Mathf.Clamp(Mathf.FloorToInt(area.height / 1.5f), 3, 10);
            foreach (int side in RasterSides)
            {
                float edge = side < 0 ? safe.xMin : safe.xMax;
                float inner = edge - side * inset;
                Vector2 from = new(inner, area.yMin + halfTick);
                Vector2 to = new(inner, area.yMax - halfTick);
                Line(from, to, inset * 1.64f, backing);
                Line(from, to, inset * .71f, chalk);
                for (int i = 1; i <= pairs; i++)
                {
                    float z = Mathf.Lerp(area.yMin, area.yMax, i / (pairs + 1f));
                    Vector2 tip = new(inner - side * arrow, z);
                    Vector2 a = new(inner, z - halfTick);
                    Vector2 b = new(inner, z + halfTick);
                    Line(a, tip, inset * 1.65f, backing);
                    Line(tip, b, inset * 1.65f, backing);
                    Line(a, tip, inset * .64f, chalk);
                    Line(tip, b, inset * .64f, chalk);
                }
            }
        }

        private void RasterSide(Rect area, float left, float right, float start, float t, bool active,
            bool reverse, Color head, bool reduced, bool gapOnRight)
        {
            float direction = reverse ? -1f : 1f;
            if (!active)
            {
                // Dim scan lines give direction long before the first damaging strip enters the room.
                Color guide = new(head.r, head.g, head.b, head.a * .27f);
                for (int i = 0; i < 5; i++)
                {
                    float z = Mathf.Clamp(start + direction * (i * .49f + .44f * t), area.yMin, area.yMax);
                    Line(new Vector2(left, z), new Vector2(right, z), .035f, guide);
                }
                Line(new Vector2(left, start), new Vector2(right, start), .109f, head);
                float mid = (left + right) * .5f;
                Vector2 tip = new(mid, start + direction * 1.48f);
                Line(new Vector2(mid - .41f, start + direction * 1.05f), tip, .087f, head);
                Line(tip, new Vector2(mid + .41f, start + direction * 1.05f), .087f, head);
                return;
            }

            Rect band = NoSignalPattern.RasterBand(area, reverse, t, t);
            if (band.height <= .001f)
                return;
            float edge = reverse ? band.yMin : band.yMax;
            float trail = reverse ? band.yMax : band.yMin;
            Color fill = new(head.r, head.g, head.b, head.a * (reduced ? .18f : .26f));
            Quad(new Vector2(left, trail), new Vector2(right, trail),
                new Vector2(right, edge), new Vector2(left, edge), fill);
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(edge, trail, i / 5f);
                Color line = new(head.r, head.g, head.b, head.a * (1f - i * .15f));
                Line(new Vector2(left, z), new Vector2(right, z), i == 0 ? .12f : .042f, line);
            }

            if (CombatVisuals.Density <= .2f)
                return;

            // Break the living wall into bent glass cells. Each cell has thickness and a ridge,
            // not a card aimed at the camera. The open corridor receives no volume geometry.
            float stride = right - left;
            int cells = Mathf.Max(1, Mathf.CeilToInt(stride / Mathf.Lerp(1.95f, reduced ? 1.65f : 1.12f, CombatVisuals.Density)));
            float rise = Mathf.SmoothStep(0f, 1f, band.height / .85f);
            Color shadow = new(.055f, .09f, .17f, head.a * (reduced ? .18f : .45f));
            Color seam = new(head.r, head.g, head.b, head.a * (reduced ? .37f : .68f));
            Color glass = new(head.r * .66f, head.g * .76f, head.b, head.a * (reduced ? .19f : .42f));
            for (int i = 0; i < cells; i++)
            {
                float from = left + stride * (i + .045f) / cells;
                float to = left + stride * (i + .955f) / cells;
                float mid = (from + to) * .5f;
                float fromGap = gapOnRight ? right - mid : mid - left;
                // Keep the glass wall tall farther out, then fold it down on the safe side.
                // This stops the bright top from visually crowding the rail in the angled camera.
                float clearance = Mathf.SmoothStep(.38f, 1f, fromGap / 1.82f);
                float h = (1.25f + .46f * Mathf.Sin(i * 2.4f + t * 9f)) * rise * clearance *
                    (reduced ? .63f : 1f);
                float z0 = Mathf.Lerp(edge, trail, .08f);
                float z1 = Mathf.Lerp(edge, trail, .53f + .17f * Mathf.Sin(i * 1.7f + t * 5f));
                float z2 = Mathf.Lerp(edge, trail, .94f);
                Vector3 a = new(from, .06f, z0), b = new(to, .06f, z0);
                Vector3 crown = new(mid, h, z1), back = new(mid, .13f, z2);
                RasterFace(a, b, crown, shadow, glass);
                RasterFace(b, back, crown, glass, seam);
                RasterFace(back, a, crown, shadow, seam);

                for (int ring = 1; ring <= (reduced ? 2 : 4); ring++)
                {
                    float y = .20f + ring * .145f;
                    Vector3 l = Vector3.Lerp(a, crown, y);
                    Vector3 r = Vector3.Lerp(b, crown, y);
                    Vector3 behind = Vector3.Lerp(back, crown, y);
                    RasterEdge(l, r, .038f + .01f * (ring % 2), seam);
                    RasterEdge(r, behind, .035f, seam);
                }

                if (!reduced && CombatVisuals.Density > .65f && cells > 1 && fromGap > 1.04f)
                {
                    float lift = (.93f + .42f * Mathf.Sin(i * 2.13f - t * 7f)) * rise;
                    float x = Mathf.Lerp(from, to, .49f + .23f * Mathf.Sin(i * 1.32f + t * 8f));
                    float side = Mathf.Min(.095f, (to - from) * .20f);
                    Vector3 tip = new(x, lift + .21f, z2);
                    Vector3 low = new(x, lift - .12f, z1);
                    Vector3 wide = new(x - side, lift, (z1 + z2) * .5f);
                    Vector3 other = new(x + side, lift, (z1 + z2) * .5f);
                    RasterFace(wide, low, tip, glass, seam);
                    RasterFace(low, other, tip, shade: shadow, apex: seam);
                    RasterFace(other, wide, tip, shade: glass, apex: seam);
                }
            }
        }

        // Arbitrary local heights go through the same vertex-color mesh as the ground cue.
        private void RasterFace(Vector3 a, Vector3 b, Vector3 c, Color shade, Color apex)
        {
            int i = vertices.Count;
            RasterPoint(a, shade); RasterPoint(b, shade); RasterPoint(c, apex);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }

        private void RasterEdge(Vector3 a, Vector3 b, float thickness, Color ink)
        {
            Vector3 lift = Vector3.up * thickness;
            RasterFace(a, b, b + lift, ink, ink);
            RasterFace(a, b + lift, a + lift, ink, ink);
        }

        private void RasterPoint(Vector3 p, Color tint) => Point(new Vector2(p.x, p.z), tint, p.y);

        internal void DrawRecovery(Vector2 center, float floor, float elapsed)
        {
            if (mesh == null)
                return;
            ResetGeometry(floor);
            Color ash = CombatVisuals.Safe(new Color(.83f, .90f, .82f, Mathf.Lerp(.54f, .70f, AccessibilitySettings.FlashIntensity)));
            float span = Mathf.Lerp(66f, 8f, Mathf.Clamp01(elapsed));
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 start = Rotate(Vector2.right, corner * 90f + 12f);
                Vector2 last = center + start * 1.12f;
                Line(center + start * 1.01f, last, .035f, ash);
                for (int step = 1; step <= 8; step++)
                {
                    Vector2 point = center + Rotate(start, span * step / 8f) * 1.12f;
                    Line(last, point, .045f, ash);
                    last = point;
                }
            }
            CommitGeometry();
        }

        private void CableCap(Vector2 center, Vector2 outward, float width, Color ink, Color fill)
        {
            Vector2 last = center + Rotate(outward, -90f) * width;
            for (int i = 1; i <= 8; i++)
            {
                Vector2 point = center + Rotate(outward, -90f + i * 22.5f) * width;
                Triangle(center, last, point, fill);
                Line(last, point, .044f, ink);
                last = point;
            }
        }

        private void ResetGeometry(float floor)
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            height = floor + .041f;
        }

        private void CommitGeometry()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
            surface.enabled = true;
        }

        private void Patch(Rect tile, Color outline, Color fill)
        {
            Vector2 a = tile.min, b = new(tile.xMax, tile.yMin), c = tile.max, d = new(tile.xMin, tile.yMax);
            Quad(a, b, c, d, fill);
            Line(a, b, .067f, outline); Line(b, c, .067f, outline);
            Line(c, d, .067f, outline); Line(d, a, .067f, outline);
        }

        private void Line(Vector2 a, Vector2 b, float width, Color ink)
        {
            Vector2 step = (b - a).normalized;
            Vector2 offset = new Vector2(-step.y, step.x) * (width * .5f);
            float strength = CombatVisuals.DangerEdge;
            if (strength > 0f && ink.a > .23f && width < .16f)
            {
                Vector2 backing = offset * (1f + .62f * strength);
                Quad(a - backing, a + backing, b + backing, b - backing,
                    new Color(.035f, .039f, .049f, ink.a * strength));
            }
            Quad(a - offset, a + offset, b + offset, b - offset, ink);
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = vertices.Count;
            Point(a, tint); Point(b, tint); Point(c, tint); Point(d, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int i = vertices.Count;
            Point(a, tint); Point(b, tint); Point(c, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }

        private void Point(Vector2 point, Color tint, float elevation = 0f)
        {
            vertices.Add(transform.InverseTransformPoint(new Vector3(point.x, height + elevation, point.y)));
            colors.Add(tint);
        }

        private static Vector2 Rotate(Vector2 value, float degrees)
        {
            float t = degrees * Mathf.Deg2Rad, c = Mathf.Cos(t), s = Mathf.Sin(t);
            return new Vector2(value.x * c - value.y * s, value.x * s + value.y * c);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (temporary != null) Destroy(temporary);
        }
    }
}
