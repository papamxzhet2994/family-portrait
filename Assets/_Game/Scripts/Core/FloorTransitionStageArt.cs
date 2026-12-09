using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Core
{
    internal static class FloorTransitionLayout
    {
        internal const float Aspect = 16f / 9f;
        internal static readonly Vector2 WindowMin = new(.105f, .301f);
        internal static readonly Vector2 WindowMax = new(.895f, .869f);
        internal static readonly Vector2 MapMin = new(.350f, .885f);
        internal static readonly Vector2 MapMax = new(.650f, .990f);
        internal static readonly Vector2 ThoughtSource = new(.540f, .254f);
    }

    // Original cut-paper silhouettes, small graphite marks and a sparse dusty spotlight.
    internal sealed class FloorTransitionStageArt : MaskableGraphic
    {
        private int frame = -1;

        internal void Animate(float elapsed)
        {
            int fresh = Mathf.FloorToInt(Mathf.Max(0f, elapsed) * 12f);
            if (fresh == frame)
                return;
            frame = fresh;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var g = new FloorTransitionInk(v, GetPixelAdjustedRect(), new Vector2(960f, 540f));
            float time = Mathf.Max(0, frame) / 12f;
            // Black at the outer edge, layered warmth immediately around the figure.
            g.Halo(new Vector2(480f, 97f), 261f, 101f, C(39, 34, 30, 37));
            g.Halo(new Vector2(480f, 106f), 151f, 104f, C(114, 94, 70, 32));
            g.Halo(new Vector2(476f, 41f), 153f, 27f, C(151, 129, 96, 142));
            g.Halo(new Vector2(474f, 39f), 108f, 15f, C(171, 144, 106, 73));
            g.Halo(new Vector2(479f, 36f), 64f, 8.5f, C(22, 18, 19, 232));
            for (int i = 0; i < 38; ++i)
            {
                float x = 340f + (i * 73 % 281);
                float y = 42f + (i * 29 % 106);
                float gain = 8f + 36f * Mathf.Clamp01(1f - Mathf.Abs(x - 481f) / 137f) *
                    (1f - (y - 42f) / 120f);
                x += 3.2f * Mathf.Sin(i * 4.9f + time * .63f);
                y += 3.5f * Mathf.Sin(i * .49f + time * .51f);
                g.Speck(new Vector2(x, y), i % 4 == 0 ? 1f : .54f, C(182, 149, 109, (int)gain));
            }
            // Little ground scratches should never become another menu divider.
            g.Stroke(new Vector2(382f, 35f), new Vector2(430f, 34f), .45f, C(185, 164, 125, 64));
            g.Stroke(new Vector2(527f, 39f), new Vector2(568f, 41f), .55f, C(183, 157, 121, 61));

            DrawAdam(g, time);
        }

        private static void DrawAdam(FloorTransitionInk stage, float time)
        {
            float breath = .83f * Mathf.Sin(time * 2.3f);
            // Adam's work jacket over a grey hoodie; grounded feet and knees pulled in.
            var g = stage.Offset(new Vector2(480f, 39f));
            Color32 nearBlack = C(26, 23, 24), darkJacket = C(48, 47, 44), jacket = C(76, 73, 62);
            Color32 sleeve = C(86, 82, 68), seam = C(153, 138, 109, 161), jeans = C(58, 68, 71);
            Color32 fadedDenim = C(86, 99, 99), leather = C(49, 45, 43), sole = C(150, 128, 99);
            Color32 skin = C(158, 118, 94), litSkin = C(196, 143, 111), grey = C(95, 92, 83);
            Color32 brown = C(50, 37, 34), hair = C(40, 30, 29), hairRidge = C(78, 53, 43);
            Color32 red = C(137, 65, 53), redEdge = C(202, 105, 75), rust = C(185, 115, 77);

            g.Poly(nearBlack, -42,1,-37,17,-32,37,-31,64,-19,76,15,73,28,58,37,35,43,23,41,9,24,1);
            g.Poly(jeans, -37,13,-29,36,-16,49,10,47,19,23,2,11,-22,7);
            g.Poly(fadedDenim, -34,25,-25,38,-14,44,-6,39,-7,30,-15,21,-24,14);
            g.Poly(darkJacket, -32,37,-31,54,-22,72,8,79,26,66,34,41,22,22,-11,28);
            g.Poly(jacket, -27,48,-24,68,-11,75,5,74,14,61,7,49,-6,37,-22,40);
            g.Poly(grey, -18,66,-10,79,7,82,21,71,16,58,4,53,-6,56);
            g.Poly(C(126,117,99), -15,66,-9,73,12,71,17,66,11,61,-4,64);

            g.Poly(jeans, -15,12,-4,24,3,44,15,52,27,45,33,32,28,18,17,10,0,6);
            g.Poly(fadedDenim, 1,29,9,44,16,50,24,44,27,36,13,34,7,22);
            g.Stroke(new Vector2(5f, 14f), new Vector2(19f, 43f), .87f, C(139, 146, 132, 134));
            g.Stroke(new Vector2(9f, 17f), new Vector2(20f, 39f), .43f, C(119, 130, 120, 122));

            g.Poly(leather, -43,2,-42,7,-32,14,-20,17,-12,12,-17,4,-35,1);
            g.Poly(sole, -45,1,-44,5,-36,3,-17,6,-14,3,-21,-1,-39,-2);
            g.Stroke(new Vector2(-32f, 10f), new Vector2(-23f, 11f), .8f, seam);
            g.Poly(leather, 13,1,16,11,25,18,37,17,43,10,42,3,30,-1);
            g.Poly(sole, 13,1,15,5,31,3,41,6,43,4,40,0,29,-2);
            g.Stroke(new Vector2(23f, 12f), new Vector2(31f, 9.5f), .85f, seam);
            g.Stroke(new Vector2(25f, 14f), new Vector2(33f, 11.5f), .76f, seam);

            g.Poly(darkJacket, -30,55,-24,61,-19,60,-11,54,-13,46,-7,40,10,34,8,26,-12,31,-25,41);
            g.Poly(sleeve, -29,49,-25,58,-21,56,-17,48,-20,43,-17,40,-24,42);
            g.Poly(litSkin, -3,36,9,34,15,29,14,25,10,25,8,28,2,27,-4,30);
            g.Stroke(new Vector2(7f,30f), new Vector2(13f,27f), .64f, brown);
            g.Poly(jacket, 18,58,25,63,29,55,26,44,18,40,4,39,0,45,10,48);
            g.Poly(sleeve, 22,52,28,56,28,50,23,45,13,42,11,46);
            g.Poly(skin, -4,45,4,48,11,45,12,40,5,36,-4,38,-8,42);
            g.Stroke(new Vector2(-5f,43f), new Vector2(6f,45f), .65f, litSkin);
            g.Stroke(new Vector2(-25f,46f), new Vector2(-19f,51f), .6f, seam);

            var head = g.Offset(new Vector2(1f, 78f + breath));
            // Pronounced side-swept fringe, downturned cheek, and red wired headphones with repair tape.
            head.Poly(brown, -21,-8,-24,2,-25,14,-21,24,-14,30,1,32,15,27,23,18,22,4,18,-6,8,-14,-4,-16);
            head.Poly(skin, -18,7,-17,20,-7,26,7,25,17,18,21,8,17,-2,11,-5,
                11,-10,3,-15,-9,-10,-15,-5);
            head.Poly(litSkin, 0,14,10,13,15,8,19,3,13,-2,15,-5,9,-7,1,-4,-2,3);
            head.Poly(hair, -24,14,-21,24,-14,30,1,32,15,27,23,18,19,10,12,12,
                15,5,6,10,6,4,-2,8,-10,2,-7,10,-16,6,-22,1);
            head.Poly(hairRidge, -20,18,-15,26,-3,29,9,27,18,21,9,23,-1,22,-8,18,-16,10);
            head.Stroke(new Vector2(-12f,19f), new Vector2(4f,25f), .73f, C(111,83,60,145));
            head.Stroke(new Vector2(3f,4f), new Vector2(11f,3.2f), 1.05f, brown);
            head.Stroke(new Vector2(5f,3.7f), new Vector2(7f,2.1f), .66f, brown);
            head.Stroke(new Vector2(6f,-6.8f), new Vector2(10.2f,-7f), .60f, brown);

            head.Stroke(new Vector2(-23f,10f), new Vector2(-23f,20f), 3.4f, nearBlack);
            head.Stroke(new Vector2(-23f,20f), new Vector2(-17f,29f), 3.5f, red);
            head.Stroke(new Vector2(-17f,29f), new Vector2(-6f,33f), 3.5f, red);
            head.Stroke(new Vector2(-6f,33f), new Vector2(5f,32f), 3.3f, redEdge);
            head.Stroke(new Vector2(5f,32f), new Vector2(17f,26f), 3.3f, red);
            head.Stroke(new Vector2(17f,26f), new Vector2(22f,18f), 3.2f, red);
            head.Poly(nearBlack,-27,10,-25,15,-19,15,-16,12,-16,3,-21,-1,-25,0,-28,3);
            head.Poly(red,-26,11,-24,14,-20,14,-17,11,-18,4,-21,1,-25,3);
            head.Poly(redEdge,-25,10,-22,13,-20,13,-20,8,-22,5,-25,6);
            head.Stroke(new Vector2(-25f,8f),new Vector2(-19f,6f),1.25f,rust);
            head.Poly(red,18,19,22,19,24,15,23,11,20,10,18,13);
            g.Stroke(new Vector2(-21f, 79f + breath), new Vector2(-24f, 68f), .8f, nearBlack);
            g.Stroke(new Vector2(-24f, 68f), new Vector2(-18f, 56f), .85f, nearBlack);
            g.Stroke(new Vector2(-18f, 56f), new Vector2(-19f, 47f), .68f, C(115, 72, 58, 155));
        }

        private static Color32 C(int r, int g, int b, int a = 255) => new((byte)r, (byte)g, (byte)b, (byte)a);
    }

    // Lives on the fitted movie rect. Nothing in here covers the decoded picture rectangle.
    internal sealed class FloorTransitionThoughtFrame : MaskableGraphic
    {
        private RectTransform stage;

        internal void SetStage(RectTransform viewport)
        {
            stage = viewport;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect r = GetPixelAdjustedRect();
            if (stage == null || r.width < 1f || r.height < 1f)
                return;
            float u = stage.rect.height / 540f;
            var g = new FloorTransitionInk(v);
            float l = r.xMin - 5.1f * u, t = r.yMax + 5.7f * u;
            float h = r.yMin - 5.5f * u, e = r.xMax + 5.2f * u;
            float k = 10.1f * u, c = 1.3f * u;
            Color32 under = new(97, 85, 71, 145), over = new(157, 145, 123, 212);
            Vector2 a = new(l, h + k), b = new(l + k, h), d = new(e - k, h), f = new(e, h + k),
                rr = new(e, t - k), j = new(e - k, t), m = new(l + k, t), n = new(l, t - k);

            // Deliberately incomplete double line: pencil pressure gathers at the corners.
            Corner(g, a, b, d, over, c, .000f);
            g.Stroke(b, b + new Vector2((d.x - b.x) * .78f, -.86f * u), c, over);
            g.Stroke(d - new Vector2(26f * u, 0f), d, c * .77f, under);
            Corner(g, d, f, rr, over, c, .003f);
            g.Stroke(f, rr, c * .87f, over);
            Corner(g, rr, j, m, over, c, .002f);
            g.Stroke(j, m, c * .91f, over);
            Corner(g, m, n, a, over, c, .004f);
            g.Stroke(n, a, c, over);
            g.Stroke(new Vector2(l - 2.4f * u, t - 35f * u), new Vector2(l - 2.6f * u, h + 18f * u),
                .62f * u, under);
            g.Stroke(new Vector2(l + k, t + 2.5f * u), new Vector2(e - 40f * u, t + 2.3f * u), .73f * u, under);
            g.Stroke(new Vector2(e + 2.3f * u, h + 19f * u), new Vector2(e + 2.1f * u, t - 53f * u),
                .79f * u, under);

            Vector2 p = new(r.xMin + r.width * .61f, h - 4.6f * u);
            Vector2 target = this.rectTransform.InverseTransformPoint(stage.TransformPoint(new Vector2(
                Mathf.Lerp(stage.rect.xMin, stage.rect.xMax, FloorTransitionLayout.ThoughtSource.x),
                Mathf.Lerp(stage.rect.yMin, stage.rect.yMax, FloorTransitionLayout.ThoughtSource.y))));
            float gap = Mathf.Max(0f, p.y - target.y);
            int steps = gap < 27f * u ? 2 : 3;
            for (int i = 0; i < steps; i++)
            {
                float f1 = (i + 1f) / (steps + 1f);
                Vector2 center = Vector2.Lerp(p, target, f1);
                center.x += (i % 2 == 0 ? -1.7f : 1.4f) * u;
                float size = Mathf.Lerp(4.5f, 1.25f, f1) * u;
                g.EllipseStroke(center, size * 1.28f, size * .72f, .95f * u, over, 11);
            }
        }

        private static void Corner(FloorTransitionInk g, Vector2 a, Vector2 b, Vector2 next,
            Color32 color, float width, float relief)
        {
            g.Stroke(a, b, width, color);
            g.Stroke(b, Vector2.Lerp(b, next, .11f + relief), width * 1.02f, color);
        }
    }

    internal sealed class FloorTransitionMarks : MaskableGraphic
    {
        private static readonly Color32 Filled = new(187, 172, 143, 210);
        private static readonly Color32 Next = new(180, 193, 179, 240);
        private static readonly Color32 Faint = new(117, 110, 93, 162);
        private int previous = 1, following = 2;

        internal void SetFloors(string from, string to)
        {
            previous = Number(from, 1);
            following = Number(to, previous + 1);
            SetVerticesDirty();
        }

        private static int Number(string label, int fallback)
        {
            if (string.IsNullOrEmpty(label))
                return fallback;
            string tail = label.Trim();
            tail = tail.Substring(tail.LastIndexOf(' ') + 1);
            return tail switch { "I" => 1, "II" => 2, "III" => 3, "IV" => 4, "V" => 5, _ => fallback };
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var g = new FloorTransitionInk(v, GetPixelAdjustedRect(), new Vector2(288f, 56f));
            var a = new Vector2(106f, 31f);
            var b = new Vector2(182f, 31f);
            Room(g.Offset(a), false);
            Room(g.Offset(b), true);
            for (int i = 0; i < 7; i++)
            {
                float x = 121 + i * 6.4f, y = 30f + Mathf.Sin(i * 1.67f) * .7f;
                g.Stroke(new Vector2(x, y), new Vector2(x + 3.8f, y + .44f), .81f, Faint);
            }
            g.Stroke(new Vector2(158.7f, 27.8f), new Vector2(164.2f, 31.7f), 1.35f, Next);
            g.Stroke(new Vector2(164.2f, 31.7f), new Vector2(158.3f, 34.7f), 1.32f, Next);
            Numeral(g.Offset(a + new Vector2(0f, -17f)), previous, Filled);
            Numeral(g.Offset(b + new Vector2(0f, -17f)), following, Next);
        }

        private static void Room(FloorTransitionInk g, bool next)
        {
            Color32 ink = next ? Next : Filled;
            g.Poly(next ? new Color32(41, 46, 42, 206) : new Color32(62, 52, 42, 202),
                -13,-9.6f,12,-10.9f,13,10.6f,-12.1f,11.3f);
            g.Stroke(new Vector2(-13f, -9.6f), new Vector2(12f, -10.9f), 1.4f, ink);
            g.Stroke(new Vector2(12f, -10.9f), new Vector2(13f, 10.6f), 1.7f, ink);
            g.Stroke(new Vector2(13f, 10.6f), new Vector2(-12.1f, 11.3f), 1.28f, ink);
            g.Stroke(new Vector2(-12.1f, 11.3f), new Vector2(-13f, -9.6f), 1.46f, ink);
            if (next)
            {
                g.Stroke(new Vector2(-5f,-5f), new Vector2(-5.4f,2.6f),1.15f,ink);
                g.Stroke(new Vector2(-5.4f,2.6f), new Vector2(-1f,6f),1.12f,ink);
                g.Stroke(new Vector2(-1f,6f), new Vector2(5.1f,3.2f),1.11f,ink);
                g.Stroke(new Vector2(5.1f,3.2f), new Vector2(5.3f,-5.7f),1.18f,ink);
                g.Speck(new Vector2(0f,18f),2.0f,ink);
            }
            else
            {
                g.Stroke(new Vector2(-5f,.5f), new Vector2(-1.6f,-3.6f),1.4f,ink);
                g.Stroke(new Vector2(-1.6f,-3.6f), new Vector2(5.7f,5.1f),1.65f,ink);
                g.Stroke(new Vector2(-9.5f,-6.8f), new Vector2(7f,-8.4f),.65f,Faint);
            }
        }

        private static void Numeral(FloorTransitionInk g, int number, Color32 ink)
        {
            int stems = Mathf.Clamp(number, 1, 3);
            for (int i = 0; i < stems; i++)
            {
                float x = (i - (stems - 1) * .5f) * 3.25f;
                g.Stroke(new Vector2(x,3.2f), new Vector2(x+.29f,-3.1f), .95f, ink);
            }
        }
    }

    internal readonly struct FloorTransitionInk
    {
        private readonly VertexHelper mesh;
        private readonly Vector2 origin, scale;

        internal FloorTransitionInk(VertexHelper mesh) { this.mesh = mesh; origin = Vector2.zero; scale = Vector2.one; }
        internal FloorTransitionInk(VertexHelper mesh, Rect rect, Vector2 source)
        {
            this.mesh = mesh;
            origin = rect.min;
            scale = new Vector2(rect.width / source.x, rect.height / source.y);
        }
        private FloorTransitionInk(VertexHelper mesh, Vector2 origin, Vector2 scale)
        {
            this.mesh = mesh;
            this.origin = origin;
            this.scale = scale;
        }

        internal FloorTransitionInk Offset(Vector2 at) => new(mesh, origin + Vector2.Scale(at, scale), scale);

        private void Vertex(Vector2 pos, Color32 color) =>
            mesh.AddVert(origin + Vector2.Scale(pos, scale), color, Vector2.zero);

        internal void Stroke(Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 delta = b - a;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            int i = mesh.currentVertCount;
            Vertex(a - normal, color);
            Vertex(a + normal, color);
            Vertex(b + normal * .74f, color);
            Vertex(b - normal * .74f, color);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        internal void Poly(Color32 color, params float[] pairs)
        {
            int count = pairs.Length / 2, start = mesh.currentVertCount;
            if (count < 3)
                return;
            for (int i = 0; i < count; i++)
                Vertex(new Vector2(pairs[i * 2], pairs[i * 2 + 1]), color);
            for (int i = 1; i < count - 1; i++)
                mesh.AddTriangle(start, start + i, start + i + 1);
        }

        internal void Speck(Vector2 center, float size, Color32 color)
        {
            int start = mesh.currentVertCount;
            Vertex(center + new Vector2(-size, 0f), color);
            Vertex(center + new Vector2(0f, size), color);
            Vertex(center + new Vector2(size, .1f), color);
            Vertex(center + new Vector2(.1f, -size), color);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        internal void Halo(Vector2 center, float x, float y, Color32 tint)
        {
            const int segments = 36;
            int first = mesh.currentVertCount;
            for (int ring = 0; ring < 4; ring++)
            {
                float radius = ring / 3f;
                var shade = tint;
                shade.a = (byte)(tint.a * (1f - Mathf.SmoothStep(0f, 1f, radius)));
                for (int i = 0; i <= segments; i++)
                {
                    float angle = 2f * Mathf.PI * i / segments;
                    Vertex(center + new Vector2(x * Mathf.Cos(angle), y * Mathf.Sin(angle)) * radius, shade);
                    if (ring == 0 || i == segments)
                        continue;
                    int inner = first + (ring - 1) * (segments + 1) + i, outer = inner + segments + 1;
                    mesh.AddTriangle(inner, outer, outer + 1);
                    mesh.AddTriangle(inner, outer + 1, inner + 1);
                }
            }
        }

        internal void EllipseStroke(Vector2 center, float x, float y, float width, Color32 color, int steps)
        {
            Vector2 at = center + new Vector2(x, 0f);
            for (int i = 1; i <= steps; i++)
            {
                float angle = i * (2f * Mathf.PI / steps);
                Vector2 next = center + new Vector2(x * Mathf.Cos(angle), y * Mathf.Sin(angle));
                Stroke(at, next, width, color);
                at = next;
            }
        }
    }
}
