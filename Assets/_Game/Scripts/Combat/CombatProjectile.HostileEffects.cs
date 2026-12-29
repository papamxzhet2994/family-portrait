using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    public sealed partial class CombatProjectile
    {
        private float deadPixelsSince, deadPixelsUntil;
        private int deadPixelsFrame;

        internal bool TryFreezeDeadPixels(float seconds)
        {
            if (!(seconds > 0f) || !isActiveAndEnabled || !IsHostileFlight || deadPixelsUntil > 0f)
                return false;

            deadPixelsSince = Time.time;
            deadPixelsUntil = deadPixelsSince + Mathf.Clamp(seconds, .35f, 3f);
            deadPixelsFrame = 0;
            if (familyShot != FamilyShot.None) SetRibbonMaterial();
            Draw();
            return true;
        }

        private void ResetDeadPixels()
        {
            deadPixelsSince = deadPixelsUntil = 0f;
            deadPixelsFrame = 0;
        }

        // A still picture of the original shot, not a global slow or a lingering AoE.
        // Leave the flight before movement, sweep casts, flight animation or range advance.
        private bool TickDeadPixels()
        {
            if (deadPixelsUntil <= 0f || !IsHostileFlight)
                return false;

            if (Time.time >= deadPixelsUntil)
            {
                ResetDeadPixels();
                gameObject.SetActive(false);
                return true;
            }

            var progress = Mathf.InverseLerp(deadPixelsSince, deadPixelsUntil, Time.time);
            int next = Mathf.Min(4, Mathf.FloorToInt(Mathf.InverseLerp(.72f, 1f, progress) * 5f));
            if (next != deadPixelsFrame || drawnFlash != AccessibilitySettings.FlashIntensity ||
                drawnDensity != CombatVisuals.Density || drawnContrast != CombatVisuals.Contrast ||
                drawnPalette != AccessibilitySettings.ColorMode)
            {
                deadPixelsFrame = next;
                Draw();
            }
            return true;
        }

        private void DrawDeadPixels(ShotInk ink)
        {
            float spread = Mathf.Max(.12f, size) * (1.1f + .12f * deadPixelsFrame);
            float alpha = 1f - .14f * deadPixelsFrame;
            Color slate = CombatVisuals.Safe(new Color(.12f, .20f, .28f));
            Color light = CombatVisuals.Safe(Color.Lerp(new Color(.72f, .94f, .98f), ink.Edge, .14f));
            float height = Mathf.Max(.12f, size * .72f);
            for (int i = 0; i < 5; i++)
            {
                if (i != 0 && deadPixelsFrame >= 5 - i)
                    continue;
                float x = i == 0 ? 0f : ((i & 1) == 1 ? -1f : 1f) * spread * (i < 3 ? 1f : .45f);
                float z = i < 3 ? 0f : ((i & 1) == 1 ? -1f : 1f) * spread;
                Vector3 p = new(x, height + spread * (i % 3) * .17f, z);
                float w = spread * (i == 0 ? .56f : .28f), dim = i == 0 ? alpha : alpha * .79f;
                Pixel(p, w, Ink(slate, dim));
                Pixel(p + Vector3.up * .016f, w * .68f, Ink(light, dim));
            }

            void Pixel(Vector3 p, float w, Color tint)
            {
                Vector3 x = Vector3.right * w, z = Vector3.forward * w;
                HostileTriangle(p - x - z, p - x + z, p + x + z, tint, tint);
                HostileTriangle(p - x - z, p + x + z, p + x - z, tint, tint);
            }
        }

        private readonly struct ShotInk
        {
            internal readonly Color Shadow, Core, Edge;

            internal ShotInk(Color shadow, Color core, Color edge)
            {
                Shadow = shadow;
                Core = core;
                Edge = edge;
            }
        }

        private static readonly ShotInk EyeGlass = new(new Color(.12f, .37f, .33f),
            new Color(.38f, .82f, .66f), new Color(.79f, 1f, .78f));
        private static readonly ShotInk Bile = new(new Color(.44f, .105f, .072f),
            new Color(.91f, .32f, .14f), new Color(1f, .77f, .44f));
        private static readonly ShotInk Laugh = new(new Color(.42f, .10f, .25f),
            new Color(.89f, .36f, .64f), new Color(1f, .74f, .78f));
        private static readonly ShotInk Mockery = new(new Color(.31f, .14f, .43f),
            new Color(.72f, .42f, .90f), new Color(.92f, .71f, .98f));
        private static readonly ShotInk Dust = new(new Color(.50f, .25f, .115f),
            new Color(1f, .53f, .20f), new Color(1f, .88f, .56f));

        private static readonly ShotInk Crt = new(new Color(.115f, .23f, .47f),
            new Color(.37f, .75f, .97f), new Color(.79f, 1f, .96f));

        private ShotInk OriginalInk => hostileStyle switch
        {
            HostileShot.Spit => Bile,
            HostileShot.Laughter => Laugh,
            HostileShot.Shockwave => Dust,
            HostileShot.Mockery => Mockery,
            HostileShot.Broadcast => Crt,
            _ => EyeGlass
        };

        private ShotInk FlightInk
        {
            get
            {
                ShotInk original = OriginalInk;
                return new ShotInk(CombatVisuals.Hazard(original.Shadow), CombatVisuals.Hazard(original.Core),
                    CombatVisuals.Hazard(original.Edge));
            }
        }

        private void DrawHostileShot()
        {
            ShotInk ink = FlightInk;
            if (deadPixelsUntil > 0f)
            {
                if (mouthModel) mouthModel.enabled = false;
                DrawDeadPixels(ink);
                return;
            }
            float light = CombatVisuals.Flash(.65f);
            if (usesMouthArt)
            {
                // This material renders the contrast contour directly on the moving model.
                DrawMouthFlight(ink, light);
                return;
            }
            switch (hostileStyle)
            {
                case HostileShot.Spit:
                    Wake(1.09f, 1.05f, .10f, ink, light);
                    Facets(size * 1.02f, size * 1.48f, .93f, phase * 2.8f, ink, light);
                    Droplets(ink, light);
                    break;
                case HostileShot.Laughter:
                case HostileShot.Mockery:
                    LaughCrest(ink, light);
                    break;
                case HostileShot.Broadcast:
                    BroadcastRaster(ink, light);
                    break;
                case HostileShot.Shockwave:
                    GroundCrest(ink, light);
                    break;
                default:
                    WatcherSplinter(ink, light);
                    break;
            }
            if (!schoolPilotShot && CombatVisuals.DangerEdge > 0f)
                DrawThreatBrackets(ink);
        }

        // Two pairs of square brackets, seen from above: enemies cannot be mistaken for
        // Adam's crescent-shaped impulses solely because the palette is hard to distinguish.
        private void DrawThreatBrackets(ShotInk ink)
        {
            float strength = CombatVisuals.DangerEdge;
            float radius = Mathf.Max(.12f, size) * 1.24f;
            float lift = hostileStyle == HostileShot.Shockwave ? .22f : size * .96f;
            Color edge = Ink(Color.Lerp(ink.Edge, new Color(.98f, .94f, .83f), .46f), .95f * strength);
            Color shadow = new(.055f, .047f, .043f, .98f * strength);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = new(x * radius, lift, z * radius);
                Vector3 along = corner - Vector3.right * (x * radius * .46f);
                Vector3 down = corner - Vector3.forward * (z * radius * .46f);
                ThreatStroke(along, corner, radius * .24f, shadow);
                ThreatStroke(corner, down, radius * .24f, shadow);
                ThreatStroke(along, corner, radius * .12f, edge);
                ThreatStroke(corner, down, radius * .12f, edge);
            }
        }

        private void ThreatStroke(Vector3 from, Vector3 to, float width, Color color)
        {
            Vector3 offset = Vector3.Cross(to - from, Vector3.up).normalized * width;
            HostileTriangle(from - offset, from + offset, to + offset, color, color);
            HostileTriangle(from - offset, to + offset, to - offset, color, color);
        }

        private void WatcherSplinter(ShotInk ink, float light)
        {
            // A narrow solid wedge, with a bright line across the upper face to read from above.
            Wake(.59f, .71f, .04f, ink, light);
            float roll = Mathf.Sin(phase * 9f) * .19f;
            Vector3 axis = new(Mathf.Cos(roll), Mathf.Sin(roll), 0f);
            Vector3 up = new(-axis.y, axis.x, 0f);
            Vector3 nose = Vector3.forward * (size * 1.68f);
            Vector3 heel = Vector3.back * (size * 1.28f);
            Vector3 left = -axis * (size * .72f);
            Vector3 right = axis * (size * .72f);
            Vector3 keel = -up * (size * .68f) + Vector3.back * (size * .17f);
            Vector3 spine = up * (size * .94f) + Vector3.back * (size * .18f);
            Color rind = Ink(ink.Shadow, .95f);
            Color glass = Ink(ink.Core, .93f * light);
            Color rim = Ink(ink.Edge, light);
            HostileTriangle(nose, left, spine, glass, rim);
            HostileTriangle(right, nose, spine, rind, glass);
            HostileTriangle(heel, right, spine, glass, rim);
            HostileTriangle(left, heel, spine, rind, glass);
            HostileTriangle(nose, right, keel, rind, glass);
            HostileTriangle(left, nose, keel, rind, glass);
            HostileTriangle(right, heel, keel, rind, glass);
            HostileTriangle(heel, left, keel, rind, glass);
            Shard(Vector3.Lerp(spine, nose, .21f) + up * (size * .033f), Vector3.forward,
                size * 1.16f, size * .20f, rim);
        }

        private void BroadcastRaster(ShotInk ink, float light)
        {
            // Three solid slivers of a broken CRT image. Unlike the Shard, the silhouette is
            // broad, stepped, and blue; it doesn't need bloom to read in the Game view.
            const int bands = 3;
            float drift = Mathf.Sin(phase * 10f) * .16f;
            for (int i = 0; i < bands; i++)
            {
                float j = i - (bands - 1) * .5f;
                Vector3 p = new(size * j * drift, size * j * .59f, size * (.84f - Mathf.Abs(j) * .21f));
                float halfWidth = size * (1.39f - Mathf.Abs(j) * .18f);
                ScanSlat(p, halfWidth, size * .18f, size * (.66f + Mathf.Abs(j) * .13f), ink, light);
            }

            // Loose scan fragments are actually behind the shot, and never extend behind the muzzle.
            int scraps = CombatVisuals.Details(5);
            for (int i = scraps - 1; i >= 0; i--)
            {
                float back = size * (1.40f + i * .97f);
                if (back > travel)
                    continue;
                float side = Mathf.Sin(i * 2.73f + phase * 7f);
                Vector3 p = Behind(back) + new Vector3(side * size * .84f, size * ((i % 3) - 1) * .31f, 0f);
                ScanSlat(p, size * (.64f - i * .07f), size * .068f, size * .19f, ink,
                    light * (.72f - i * .10f));
            }
        }

        private void ScanSlat(Vector3 p, float halfWidth, float rise, float depth, ShotInk ink, float light)
        {
            Vector3 left = p - Vector3.right * halfWidth;
            Vector3 right = p + Vector3.right * halfWidth;
            Vector3 ridge = Vector3.up * rise;
            Vector3 back = Vector3.back * depth;
            Vector3 a = left + ridge, b = right + ridge;
            Vector3 c = b + back, d = a + back;
            Vector3 toe = Vector3.down * rise;
            Color dark = Ink(ink.Shadow, .69f * light);
            Color body = Ink(ink.Core, .87f * light);
            Color line = Ink(ink.Edge, .97f * light);
            HostileTriangle(a, b, d, line, body);
            HostileTriangle(b, c, d, body, dark);
            HostileTriangle(left + toe, right + toe, a, dark, line);
            HostileTriangle(right + toe, b, a, body, line);
            HostileTriangle(b, right + toe, c, dark, body);
            HostileTriangle(right + toe, right + toe + back, c, dark, body);
            HostileTriangle(a, d, left + toe, body, dark);
            HostileTriangle(d, left + toe + back, left + toe, dark, body);
        }

        private void LaughCrest(ShotInk ink, float light)
        {
            Wake(.87f, .92f, .22f, ink, light);
            float tilt = .13f * Mathf.Sin(phase * 11f);
            Band(size * 1.38f, .63f, .045f, .17f + tilt, 3.07f + tilt, 12,
                Ink(ink.Shadow, .91f * light), size * .70f);
            Band(size * 1.31f, .63f, .085f, .23f + tilt, 2.97f + tilt, 12,
                Ink(ink.Core, .93f * light), size * .43f);
            Band(size * 1.12f, .52f, .12f, .51f + tilt, 2.57f + tilt, 10,
                Ink(ink.Edge, .86f * light), size * .19f);
            Shard(Vector3.forward * size, Vector3.forward, size * 2.1f, size * .81f, Ink(ink.Shadow, .88f));
            if (hostileStyle == HostileShot.Laughter)
                Band(size * .87f, .59f, -.22f, -.65f, 2.31f, 9,
                    Ink(ink.Core, .61f * light), size * .24f);
        }

        private void GroundCrest(ShotInk ink, float light)
        {
            float floor = -size + .036f;
            Wake(1.08f, 1.16f, .05f, ink, light, floor);
            // The broad stroke hugs the floor while the inner edge rises in the direction of travel.
            Vector3 left = new(-size * 1.22f, floor, -size * .68f);
            Vector3 right = new(size * 1.22f, floor, -size * .68f);
            Vector3 first = new(-size * .39f, floor + .105f, size * .74f);
            Vector3 second = new(size * .39f, floor + .15f, size * .74f);
            Vector3 tip = new(size * .03f, floor + .21f, size * 1.18f);
            HostileTriangle(left, right, tip, Ink(ink.Shadow, .88f), Ink(ink.Core, .95f * light));
            HostileTriangle(left, first, tip, Ink(ink.Core, .82f * light), Ink(ink.Edge, .96f * light));
            HostileTriangle(tip, second, right, Ink(ink.Core, .85f * light), Ink(ink.Edge, .93f * light));
            Band(size * 1.40f, 1f, floor - .015f, -.24f, 3.23f, 12,
                Ink(ink.Core, .82f * light), size * .39f, floor: true);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 chip = new(i * size * .72f, floor + .083f + .055f * Mathf.Sin(phase * 16f + i),
                    -size * (.50f + .28f * Mathf.Abs(i)));
                Shard(chip, Vector3.forward, size * .51f, size * .17f, Ink(ink.Edge, .71f * light));
            }
        }

        private void Facets(float front, float back, float height, float spin, ShotInk ink, float light)
        {
            Vector3 tip = Vector3.forward * front;
            Vector3 heel = Vector3.back * back;
            const int faces = 6;
            for (int i = 0; i < faces; i++)
            {
                float a = spin + i * (2f * Mathf.PI / faces);
                float b = a + 2f * Mathf.PI / faces;
                Vector3 left = new(Mathf.Cos(a) * size, Mathf.Sin(a) * size * height, -.11f * size);
                Vector3 right = new(Mathf.Cos(b) * size, Mathf.Sin(b) * size * height, -.11f * size);
                float facet = .42f + .55f * Mathf.Clamp01((Mathf.Sin(a) + Mathf.Sin(b)) * .34f + .44f);
                Color near = Color.Lerp(ink.Shadow, ink.Core, facet);
                HostileTriangle(left, right, tip, Ink(near, .94f), Ink(ink.Edge, light * .93f));
                HostileTriangle(right, left, heel, Ink(near, .87f), Ink(ink.Shadow, .70f));
            }
        }

        private void Droplets(ShotInk ink, float light)
        {
            for (int i = 0; i < CombatVisuals.Details(4); i++)
            {
                float behind = .17f + i * .12f;
                if (behind > travel)
                    break;
                Vector3 drop = Behind(behind) + new Vector3(size * ((i & 1) == 0 ? -.66f : .65f),
                    -size * (.06f + .19f * i), 0);
                Shard(drop, Vector3.forward, size * (.64f - i * .045f), size * .31f,
                    Ink(i % 2 == 0 ? ink.Core : ink.Edge, light * (.59f - i * .09f)));
            }
        }

        private void Wake(float reach, float width, float weaving, ShotInk ink, float light, float height = 0f)
        {
            float length = Mathf.Min(reach * CombatVisuals.Density, travel);
            if (length <= .04f)
                return;
            const int sections = 6;
            for (int strand = -1; strand <= 1; strand += 2)
            {
                for (int i = 0; i < sections; i++)
                {
                    float near = i / (float)sections;
                    float far = (i + 1f) / sections;
                    Vector3 a = WakePoint(near, strand, length, weaving, height);
                    Vector3 b = WakePoint(far, strand, length, weaving, height);
                    Vector3 left = Vector3.right * (size * width * .51f * (1f - near));
                    Vector3 right = Vector3.right * (size * width * .51f * (1f - far));
                    Color from = Ink(i % 2 == 0 ? ink.Core : ink.Shadow, .57f * light * (1f - near));
                    Color to = Ink(ink.Core, .29f * light * (1f - far));
                    HostileTriangle(a - left, a + left, b + right, from, to);
                    HostileTriangle(b + right, b - right, a - left, to, from);
                }
            }
        }

        private Vector3 WakePoint(float fraction, int strand, float length, float weaving, float height)
        {
            float width = size * strand * (.27f + fraction * .38f);
            float sway = Mathf.Sin(phase * 12f + fraction * 6f + strand) * weaving * size;
            return Behind(fraction * length) + new Vector3(width + sway, height, 0f);
        }

        private Vector3 Behind(float distance) => new(0f,
            HostileHeight(Mathf.Max(0f, travel - distance)) - castPosition.y, -distance);

        private void DrawHostileImpact()
        {
            ShotInk ink = FlightInk;
            float t = phase / ImpactTime;
            float fade = (1f - t) * CombatVisuals.Flash(.32f) * Mathf.Lerp(.36f, 1f, CombatVisuals.Density);
            if (!admitImpactFlash && drawnFlash < .999f)
                fade *= .55f;
            if (usesMouthArt)
            {
                DrawMouthImpact(ink, t, fade);
                return;
            }
            float radius = size * Mathf.Lerp(.75f, 2.22f, 1f - (1f - t) * (1f - t));
            if (hostileStyle is HostileShot.Broadcast or HostileShot.Shard)
            {
                DrawSplitImpact(ink, t, fade, radius);
                return;
            }
            const float curl = .64f;
            bool low = hitBody && hostileStyle == HostileShot.Shockwave;
            if (hostileStyle == HostileShot.Spit)
            {
                for (int i = 0; i < CombatVisuals.Details(8); i++)
                {
                    float a = i * Mathf.PI * .25f;
                    Vector3 left = new(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * .70f, .018f);
                    Vector3 right = new(Mathf.Cos(a + .79f) * radius, Mathf.Sin(a + .79f) * radius * .70f, .018f);
                    HostileTriangle(left * (.82f + .17f * (i % 3)), right, Vector3.forward * .045f,
                        Ink(ink.Shadow, fade * .33f), Ink(ink.Core, fade * .74f));
                }
            }
            Band(radius * 1.16f, curl, .08f, -2.34f, 3.65f, 14, Ink(ink.Core, .80f * fade),
                .36f * size, floor: low);
            Band(radius * .76f, curl, .096f, -.79f, 4.14f, 11, Ink(ink.Edge, .79f * fade),
                .21f * size, floor: low);
            int flecks = CombatVisuals.Details(10);
            for (int i = 0; i < flecks; i++)
            {
                float a = i * 2.39996f + .52f;
                Vector3 direction = low
                    ? new Vector3(Mathf.Cos(a), .38f + .23f * (i % 3), Mathf.Sin(a))
                    : new Vector3(Mathf.Cos(a), Mathf.Sin(a), .32f + .17f * (i % 3));
                Vector3 at = direction * (radius * (.65f + .19f * (i % 4))) +
                    Vector3.up * (-.17f * t * t);
                Shard(at, direction, size * (.40f + .25f * (i % 3)) * (1f - .71f * t), size * .15f,
                    Ink(i % 3 == 0 ? ink.Core : ink.Edge, fade * (.56f + .12f * (i % 3))));
            }
        }

        private void DrawSplitImpact(ShotInk ink, float t, float fade, float radius)
        {
            int pieces = CombatVisuals.Details(9, 1);
            bool raster = hostileStyle == HostileShot.Broadcast;
            for (int i = 0; i < pieces; i++)
            {
                float angle = i * 2.399963f + .44f;
                Vector3 outward = new(Mathf.Cos(angle), .34f + .26f * Mathf.Sin(angle), Mathf.Sin(angle) * .76f);
                Vector3 point = outward * (radius * (.54f + .14f * (i % 4))) -
                    Vector3.up * (size * .72f * t * t);
                float width = size * (.28f + .10f * (i % 3)) * (1f - .51f * t);
                if (raster)
                    ScanSlat(point, width, size * .066f, size * .33f, ink, fade);
                else
                {
                    Vector3 side = Vector3.Cross(Vector3.up, outward).normalized * width * .44f;
                    Vector3 ridge = Vector3.up * (width * .49f);
                    Vector3 tip = point + outward * width;
                    Color core = Ink(ink.Core, .84f * fade);
                    Color edge = Ink(ink.Edge, fade);
                    HostileTriangle(point - side, point + side, tip + ridge, core, edge);
                    HostileTriangle(point + side, point + ridge, tip + ridge, Ink(ink.Shadow, fade), edge);
                }
            }
        }

        private void HostileTriangle(Vector3 a, Vector3 b, Vector3 c, Color baseInk, Color tipInk)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            colors.Add(baseInk);
            colors.Add(baseInk);
            colors.Add(tipInk);
            refraction.Add(Vector4.zero);
            refraction.Add(Vector4.zero);
            refraction.Add(Vector4.zero);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
    }
}
