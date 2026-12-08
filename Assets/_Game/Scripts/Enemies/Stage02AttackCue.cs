using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Enemies
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class Stage02AttackCue : MonoBehaviour
    {
        private static readonly Color Amber = new(.97f, .67f, .35f);
        private static readonly Color Iris = new(.49f, .88f, .70f);
        private static readonly Color Rose = new(.96f, .34f, .39f);
        private static readonly Color Dust = new(.74f, .51f, .33f);
        private static readonly Color Chalk = new(1f, .86f, .66f);
        private static readonly Color Violet = new(.84f, .48f, .91f);
        private static readonly Color Copper = new(.95f, .48f, .23f);
        private static readonly Vector3 ArchUp = new(0f, .76f, -.65f);
        private static readonly Vector3 ArchNormal = Vector3.Cross(Vector3.right, ArchUp);

        private AttackEffectMesh inkMesh;
        private float effectAge, effectDuration, landingRadius;

        private void Awake() => inkMesh = new AttackEffectMesh(this, "Enemy warning and sweep marks", hazard: true);

        internal void Show(Stage02Enemy.Archetype kind, Vector3 start, Vector3 forward, float distance, float progress,
            float impactRadius, bool locked, Vector3 focus, float[] fan, int lanes, int delayed)
        {
            effectDuration = 0f;
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward, Vector3.up));
            inkMesh.Begin();
            float opacity = Mathf.Lerp(.55f, .94f, progress);
            float light = Mathf.Lerp(.57f, 1f, AccessibilitySettings.FlashIntensity);
            switch (kind)
            {
                case Stage02Enemy.Archetype.Watcher:
                    DrawAim(distance, progress, opacity, light, locked, transform.InverseTransformPoint(focus));
                    break;
                case Stage02Enemy.Archetype.Mockery:
                    DrawFan(fan, opacity, light, progress, locked, transform.InverseTransformPoint(focus), lanes, delayed);
                    break;
                case Stage02Enemy.Archetype.Toy:
                    if (locked)
                    {
                        LandingMark(distance, impactRadius, opacity);
                        for (int i = 1; i <= 3; i++)
                        {
                            float z = distance * i * .20f;
                            if (distance - z > impactRadius + .12f)
                                inkMesh.Line(Point(-.18f, z), Point(.18f, z), .062f, Ink(Rose, opacity * .55f), Brush.Ink);
                        }
                    }
                    else
                    {
                        float wind = .13f * progress;
                        for (int i = -1; i <= 1; i++)
                            inkMesh.Line(Point(i * .15f - .042f, .31f + wind), Point(i * .15f + .07f, .45f + wind),
                                .061f, Ink(Chalk, opacity * .60f * light), Brush.Ink);
                    }
                    break;
                case Stage02Enemy.Archetype.Crawler:
                    DrawClaws(distance, impactRadius, opacity, progress);
                    break;
                default:
                    DrawChargeLane(distance, impactRadius, opacity, progress, kind == Stage02Enemy.Archetype.Tantrum);
                    break;
            }
            inkMesh.Upload();
        }

        internal void ShowWatcherFork(Vector3 start, Vector3 forward, float left, float right, float progress,
            bool locked, Vector3 focus)
        {
            effectDuration = 0f;
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward, Vector3.up));
            inkMesh.Begin();
            float opacity = Mathf.Lerp(.55f, .94f, progress);
            float light = Mathf.Lerp(.57f, 1f, AccessibilitySettings.FlashIntensity);
            DrawAim(0f, progress, opacity, light, locked, transform.InverseTransformPoint(focus));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 ray = Quaternion.Euler(0f, side * Stage02Enemy.WatcherForkAngle, 0f) * Vector3.forward;
                float length = side < 0 ? left : right;
                if (length <= .12f)
                    continue;
                float step = length / 9f;
                for (int dash = 1; dash < 9; dash++)
                    inkMesh.Line(ray * (dash * step), ray * ((dash + (locked ? .76f : .45f)) * step),
                        locked ? .055f : .035f, Ink(Amber, opacity * (locked ? .94f : .62f)), Brush.Ink);
            }
            inkMesh.Upload();
        }

        private void DrawChargeLane(float length, float radius, float opacity, float progress, bool tantrum)
        {
            Color rim = tantrum ? Rose : Amber;
            inkMesh.Quad(Point(-radius, 0), Point(radius, 0), Point(radius, length), Point(-radius, length),
                Ink(rim, .15f * opacity), Ink(rim, .035f * opacity));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * radius;
                inkMesh.Line(Point(x, 0f), Point(x, length), .035f, Ink(rim, opacity * .64f));
                if (!tantrum)
                    continue;
                for (int i = 1; i <= 4; i++)
                {
                    float z = length * (.13f + i * .16f);
                    inkMesh.Line(Point(x * .72f, z), Point(x * .94f, z + .14f),
                        .057f, Ink(rim, opacity * .62f), Brush.Ink);
                }
            }

            for (int i = 0; i < 3; i++)
            {
                float at = length * (.24f + .28f * i + .10f * progress);
                float behind = at - Mathf.Min(.24f, length * .24f);
                float width = radius * (.26f + i * .10f);
                inkMesh.Ribbon(Point(-width, behind), Point(0, at), .055f, .092f,
                    Ink(rim, opacity * .62f), Ink(Chalk, opacity * .88f), Vector3.up);
                inkMesh.Ribbon(Point(width, behind), Point(0, at), .055f, .092f,
                    Ink(rim, opacity * .62f), Ink(Chalk, opacity * .88f), Vector3.up);
            }
        }

        private void DrawClaws(float length, float radius, float opacity, float progress)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * radius;
                inkMesh.Line(Point(x, 0), Point(x, length), .039f, Ink(Copper, .79f * opacity));
                for (int i = 0; i < 4; i++)
                {
                    float z = length * (.13f + i * .21f + .05f * progress);
                    Vector3 start = Point(x * .96f, z - .12f);
                    Vector3 end = Point(x * .68f, z + .04f);
                    inkMesh.Ribbon(start, end, .095f, .014f, Ink(Copper, opacity), Ink(Chalk, opacity * .69f), Vector3.up);
                }
            }
        }

        private void DrawFan(float[] distances, float opacity, float light, float progress, bool locked,
            Vector3 focus, int lanes, int delayed)
        {
            for (int i = 0; i < distances.Length; i++)
            {
                if ((lanes & (1 << i)) == 0)
                    continue;
                bool follows = (delayed & (1 << i)) != 0;
                Vector3 ray = Stage02Enemy.FanDirection(Vector3.forward, i);
                float step = distances[i] / 7f;
                float length = follows ? .24f : .52f;
                for (int dash = 1; dash < 7; dash++)
                {
                    Vector3 from = ray * (dash * step);
                    Vector3 to = ray * ((dash + length) * step);
                    float strength = opacity * (follows ? .59f : locked ? .91f : .56f);
                    inkMesh.Line(from, to, .15f, Ink(Violet, strength * .43f), Brush.Ink);
                    inkMesh.Line(from, to, locked ? .038f : .026f, Ink(Violet, strength));
                }
            }

            float ring = Mathf.Lerp(.40f, .22f, progress);
            FrontArc(focus, ring, -.6f, 4.65f, .083f, Ink(Violet, opacity * light));
            FrontArc(focus + Vector3.forward * .09f, ring * .65f, 2.45f, 3.25f,
                .061f, Ink(Rose, opacity * .72f * light));
        }

        private void DrawAim(float distance, float progress, float opacity, float light, bool locked, Vector3 focus)
        {
            float dash = distance / 10f;
            if (distance > .10f)
            {
                for (int i = 0; i < 10; i++)
                {
                    Vector3 from = Point(0, i * dash);
                    Vector3 to = Point(0, (i + (locked ? .73f : .45f)) * dash);
                    inkMesh.Line(from, to, locked ? .15f : .10f, Ink(Iris, opacity * .32f), Brush.Ink);
                    inkMesh.Line(from, to, locked ? .046f : .032f, Ink(Iris, opacity * (locked ? .91f : .62f)));
                }
                Ring(Mathf.Min(.31f, dash * .45f), .047f, distance - dash * .45f, 4, Ink(Iris, opacity));
            }

            float ring = Mathf.Lerp(.43f, .23f, progress);
            float rotation = Mathf.Lerp(.4f, 2.7f, progress);
            inkMesh.Stamp(focus, Vector3.right * (ring * 1.25f), ArchUp * (ring * .94f), Ink(Iris, .26f * light), Brush.Dust);
            FrontArc(focus, ring, rotation, 1.73f, .091f, Ink(Iris, opacity * light));
            FrontArc(focus, ring, rotation + Mathf.PI, 1.73f, .091f, Ink(Iris, opacity * light));
            if (locked)
                FrontArc(focus + Vector3.forward * .036f, ring * .76f, .18f, 6.12f, .041f, Ink(Chalk, opacity * .7f * light));
        }

        private void LandingMark(float distance, float radius, float opacity)
        {
            inkMesh.Stamp(Point(0, distance), Vector3.right * radius, Vector3.forward * radius,
                Ink(Rose, .31f * opacity), Brush.Dust);
            Ring(radius, .16f, distance, 20, Ink(Rose, opacity * .48f));
            Ring(radius, .047f, distance, 20, Ink(Rose, opacity));
            for (int i = 0; i < 6; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 3f;
                Vector3 center = Point(0f, distance);
                Vector3 ray = Point(Mathf.Cos(angle), Mathf.Sin(angle));
                inkMesh.Line(center + ray * (radius * .63f), center + ray * (radius * .92f), .062f,
                    Ink(Chalk, opacity * .72f), Brush.Ink);
            }
        }

        internal void ShowRush(Stage02Enemy.Archetype kind, Vector3 position, Vector3 forward, float progress,
            float remaining, float radius)
        {
            effectDuration = 0f;
            transform.SetPositionAndRotation(position + Vector3.up * .065f, Quaternion.LookRotation(forward, Vector3.up));
            inkMesh.Begin();
            float fade = (1f - .66f * progress) * (Mathf.Lerp(.56f, 1f, AccessibilitySettings.FlashIntensity));
            if (kind == Stage02Enemy.Archetype.Toy)
            {
                LandingMark(remaining, radius, .96f);
                float height = Mathf.Sin(progress * Mathf.PI) * .64f;
                Vector3 at = new(0f, height + .43f, -.15f);
                FrontArc(at, .32f, 3f + progress * 2f, 2.64f, .088f, Ink(Chalk, .71f * fade));
                Ring(.31f + .15f * progress, .085f, -.13f, 10, Ink(Dust, .65f * fade));
            }
            else
            {
                Color edge = kind == Stage02Enemy.Archetype.Crawler ? Copper
                    : kind == Stage02Enemy.Archetype.Tantrum ? Rose : Amber;
                float lift = kind == Stage02Enemy.Archetype.Crawler ? .10f : .30f;
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * radius * .44f;
                    Vector3 nose = new(x * .63f, lift + .038f * Mathf.Abs(i), .28f);
                    Vector3 kink = new(x, lift * .67f, -.18f);
                    Vector3 tail = new(x * 1.12f, .022f, -.61f - .66f * fade - .11f * Mathf.Abs(i));
                    inkMesh.Ribbon(tail, kink, .036f, .17f, Ink(Dust, 0f),
                        Ink(edge, .57f * fade), Vector3.up);
                    inkMesh.Ribbon(kink, nose, .17f, .034f, Ink(edge, .57f * fade),
                        Ink(Chalk, .88f * fade), Vector3.up);
                    if (i % 2 == 0 && CombatVisuals.Density > .4f)
                        inkMesh.Stamp(Vector3.Lerp(tail, kink, .54f), Vector3.right * .24f,
                            (Vector3.up - Vector3.forward * .57f) * .17f, Ink(Dust, .37f * fade), Brush.Dust);
                }
            }
            inkMesh.Upload();
        }

        internal void PlayLanding(Vector3 position, Vector3 forward, float radius) =>
            BeginFlecks(position, forward, .45f, radius);

        internal void PlayHurt(Vector3 position, Vector3 forward) => BeginFlecks(position, forward, .18f, 0f);

        private void BeginFlecks(Vector3 position, Vector3 forward, float duration, float radius)
        {
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            effectAge = 0f;
            effectDuration = duration;
            landingRadius = radius;
            DrawFlecks();
        }

        internal void Hide()
        {
            effectDuration = 0f;
            inkMesh?.Hide();
        }

        private void LateUpdate()
        {
            if (effectDuration <= 0f || Time.deltaTime <= 0f)
                return;
            effectAge += Time.deltaTime;
            if (effectAge >= effectDuration)
                Hide();
            else
                DrawFlecks();
        }

        private void DrawFlecks()
        {
            float t = effectAge / effectDuration;
            float fade = (1f - t) * CombatVisuals.Flash(.4f);
            inkMesh.Begin();
            if (landingRadius > 0f)
                Ring(landingRadius * Mathf.Lerp(.8f, 1.45f, t), .14f * fade, 0f, 14, Ink(Dust, .88f * fade));

            for (int i = 0; i < CombatVisuals.Details(9); i++)
            {
                float angle = i * 2.39996f;
                Vector3 drift = new(Mathf.Cos(angle), .34f + .22f * (i % 3), Mathf.Sin(angle));
                Vector3 tip = drift * (.10f + t * (.46f + landingRadius));
                inkMesh.Ribbon(tip - drift * (.15f * fade), tip, .018f, .052f,
                    Ink(Copper, .36f * fade), Ink(Chalk, .89f * fade), Vector3.up);
            }
            inkMesh.Upload();
        }

        private void FrontArc(Vector3 center, float radius, float start, float sweep, float width, Color ink)
        {
            const int segments = 13;
            for (int i = 0; i < segments; i++)
            {
                float a = start + sweep * i / segments;
                float b = start + sweep * (i + .95f) / segments;
                Vector3 from = center + radius * (Mathf.Cos(a) * Vector3.right + Mathf.Sin(a) * ArchUp);
                Vector3 to = center + radius * (Mathf.Cos(b) * Vector3.right + Mathf.Sin(b) * ArchUp);
                inkMesh.Ribbon(from, to, width, width * .82f, ink, Ink(ink, ink.a * .72f), ArchNormal);
            }
        }

        private void Ring(float radius, float width, float center, int segments, Color ink)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * (2f * Mathf.PI / segments);
                float b = (i + 1) * (2f * Mathf.PI / segments);
                inkMesh.Line(Point(radius * Mathf.Sin(a), center + radius * Mathf.Cos(a)),
                    Point(radius * Mathf.Sin(b), center + radius * Mathf.Cos(b)), width, ink, Brush.Ink);
            }
        }

        private static Vector3 Point(float x, float z) => new(x, 0f, z);
        private void OnDestroy() => inkMesh?.Release();
    }
}
