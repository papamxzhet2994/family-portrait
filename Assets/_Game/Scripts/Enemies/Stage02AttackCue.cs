using System.Collections.Generic;
using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class Stage02AttackCue : MonoBehaviour
    {
        private static readonly Color Amber = new(.96f, .66f, .30f);
        private static readonly Color Iris = new(.42f, .81f, .64f);
        private static readonly Color Rose = new(.96f, .29f, .36f);
        private static readonly Color Dust = new(.88f, .66f, .43f);
        private static readonly Color Violet = new(.82f, .42f, .91f);
        private static readonly Color Copper = new(.90f, .48f, .23f);
        private enum Effect { Landing, Release, Hurt }

        private readonly List<Vector3> vertices = new(256);
        private readonly List<Color> colors = new(256);
        private readonly List<int> indices = new(512);
        private Mesh mesh;
        private MeshRenderer surface;
        private float effectAge, effectDuration, landingRadius, accent;
        private Effect effect;
        private Color releaseColor;

        private void Awake()
        {
            mesh = new Mesh { name = "Attack cue geometry" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            surface = GetComponent<MeshRenderer>();
            surface.sharedMaterial = Resources.Load<Material>("Stage02EnemyWarning");
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            Hide();
        }

        public void Show(Stage02Enemy.Archetype kind, Vector3 start, Vector3 forward, float distance, float progress,
            float impactRadius, bool locked, Vector3 focus, float[] fan, int lanes, int delayed)
        {
            effectDuration = 0f;
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward, Vector3.up));
            ResetGeometry();
            float opacity = Mathf.Lerp(.57f, .95f, progress);
            switch (kind)
            {
                case Stage02Enemy.Archetype.Watcher:
                    DrawAim(distance, progress, opacity, locked, transform.InverseTransformPoint(focus));
                    break;
                case Stage02Enemy.Archetype.Mockery:
                    DrawFan(fan, opacity, locked, transform.InverseTransformPoint(focus), lanes, delayed);
                    break;
                case Stage02Enemy.Archetype.Toy:
                    if (!locked)
                    {
                        for (int i = -1; i <= 1; i++)
                            Line(Point(i * .15f - .042f, .34f), Point(i * .15f + .042f, .43f),
                                .034f, Ink(Dust, opacity * .67f));
                        break;
                    }
                    LandingMark(distance, impactRadius, opacity);
                    for (int i = 1; i <= 3; i++)
                    {
                        float z = distance * i * .20f;
                        if (distance - z > impactRadius + .12f)
                            Line(Point(-.18f, z), Point(.18f, z), .041f, Ink(Rose, opacity * .46f));
                    }
                    break;
                case Stage02Enemy.Archetype.Crawler:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * impactRadius * .85f;
                        Line(Point(x, 0), Point(x, distance), .037f, Ink(Copper, .77f * opacity));
                        for (int i = 0; i < 3; i++)
                        {
                            float z = distance * (.24f + i * .29f);
                            Line(Point(x + .13f * side, z - .12f), Point(x * .75f, z), .033f, Ink(Copper, opacity));
                        }
                    }
                    break;
                default:
                    Color rush = kind == Stage02Enemy.Archetype.Tantrum ? Rose : Amber;
                    Strip(0f, distance, impactRadius, impactRadius, Ink(rush, opacity * .14f));
                    for (int side = -1; side <= 1; side += 2)
                        Line(Point(side * impactRadius, 0), Point(side * impactRadius, distance), .029f,
                            Ink(rush, opacity * .42f));
                    for (int i = 0; i < 3; i++)
                    {
                        float at = distance * (.24f + .29f * i + .10f * progress);
                        float behind = at - Mathf.Min(.24f, distance * .24f);
                        float width = impactRadius * (.30f + i * .09f);
                        Line(Point(-width, behind), Point(0, at), .057f, Ink(rush, opacity));
                        Line(Point(width, behind), Point(0, at), .057f, Ink(rush, opacity));
                    }
                    break;
            }
            Upload();
        }

        private void DrawFan(float[] distances, float opacity, bool locked, Vector3 focus, int lanes, int delayed)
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
                    Line(ray * (dash * step), ray * ((dash + length) * step), locked ? .054f : .033f,
                        Ink(Violet, opacity * (follows ? .59f : locked ? .91f : .56f)));
            }
            FrontArc(focus, locked ? .26f : .35f, -.75f, 4.9f, .04f, Ink(Violet, opacity));
        }

        private void DrawAim(float distance, float progress, float opacity, bool locked, Vector3 focus)
        {
            float dash = distance / 10f;
            if (distance > .10f)
            {
                for (int i = 0; i < 10; i++)
                    Line(Point(0, i * dash), Point(0, (i + (locked ? .73f : .45f)) * dash),
                        locked ? .056f : .037f, Ink(Iris, opacity * (locked ? .94f : .62f)));
                Ring(Mathf.Min(.31f, dash * .45f), .046f, distance - dash * .45f, 4, Ink(Iris, opacity));
            }

            float focusRadius = Mathf.Lerp(.35f, .21f, progress);
            float rotation = Mathf.Lerp(.4f, 2.7f, progress);
            FrontArc(focus, focusRadius, rotation, 1.57f, .038f, Ink(Iris, opacity));
            FrontArc(focus, focusRadius, rotation + Mathf.PI, 1.57f, .038f, Ink(Iris, opacity));
            if (locked)
                FrontArc(focus + Vector3.forward * .026f, focusRadius * .72f, .1f, 6.28f, .023f, Ink(Iris, opacity * .72f));
        }

        private void LandingMark(float distance, float radius, float opacity)
        {
            Ring(radius, .063f, distance, 16, Ink(Rose, opacity));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * .5f + .785f;
                Vector3 center = Point(0f, distance);
                Vector3 axis = Point(Mathf.Cos(a), Mathf.Sin(a));
                Line(center + axis * (radius * .62f), center + axis * (radius * .94f), .042f,
                    Ink(Rose, opacity * .82f));
            }
        }

        public void ShowRush(Stage02Enemy.Archetype kind, Vector3 position, Vector3 forward, float progress,
            float remaining, float radius)
        {
            effectDuration = 0f;
            transform.SetPositionAndRotation(position + Vector3.up * .065f, Quaternion.LookRotation(forward, Vector3.up));
            ResetGeometry();
            if (kind == Stage02Enemy.Archetype.Toy)
            {
                LandingMark(remaining, radius, .96f);
                Ring(.29f + .13f * progress, .048f, -.10f, 10, Ink(Dust, .53f));
            }
            else
            {
                float fade = 1f - .71f * progress;
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * .22f;
                    float tail = -.38f - .58f * fade - .11f * Mathf.Abs(i);
                    Line(new Vector3(x, .12f + .06f * Mathf.Abs(i), -.06f),
                        Point(x * 1.24f, tail), .048f * fade, Ink(Dust, .57f * fade));
                }
            }
            Upload();
        }

        public void PlayLanding(Vector3 position, Vector3 forward, float radius)
        {
            BeginEffect(position, forward, .45f);
            effect = Effect.Landing;
            landingRadius = radius;
            DrawEffect();
        }

        public void PlayRelease(Vector3 position, Vector3 forward, bool mockery = false)
        {
            BeginEffect(position, forward, .26f);
            effect = Effect.Release;
            releaseColor = mockery ? Violet : Iris;
            DrawEffect();
        }

        public void PlayHurt(Vector3 position, Vector3 forward)
        {
            BeginEffect(position, forward, .18f);
            effect = Effect.Hurt;
            DrawEffect();
        }

        private void BeginEffect(Vector3 position, Vector3 forward, float duration)
        {
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            effectAge = 0f;
            effectDuration = duration;
            accent = AudioPreferences.ReducedFlashes ? .58f : 1f;
        }

        public void Hide()
        {
            effectDuration = 0f;
            if (surface != null)
                surface.enabled = false;
        }

        private void LateUpdate()
        {
            if (effectDuration <= 0f || Time.deltaTime <= 0f)
                return;
            effectAge += Time.deltaTime;
            if (effectAge >= effectDuration)
                Hide();
            else
                DrawEffect();
        }

        private void DrawEffect()
        {
            float t = effectAge / effectDuration;
            float fade = (1f - t) * accent;
            ResetGeometry();
            if (effect == Effect.Landing)
            {
                float radius = landingRadius * Mathf.Lerp(.78f, 1.46f, 1f - (1f - t) * (1f - t));
                Ring(radius, .105f * fade, 0f, 14, Ink(Dust, .89f * fade));
                Ring(radius * .63f, .047f, 0f, 9, Ink(Rose, .58f * fade));
                for (int i = 0; i < 13; i++)
                {
                    float a = i * 2.39996f;
                    Vector3 direction = Point(Mathf.Cos(a), Mathf.Sin(a));
                    Vector3 tip = direction * (radius * (.56f + .20f * (i % 4))) +
                        Vector3.up * (Mathf.Sin(t * Mathf.PI) * (.18f + .065f * (i % 3)));
                    Vector3 tail = tip - direction * (.20f * (1f - t));
                    Line(tail, tip, .043f * fade, Ink(Dust, .88f * fade));
                }
            }
            else if (effect == Effect.Release)
            {
                float radius = Mathf.Lerp(.14f, .45f, t);
                FrontArc(Vector3.forward * .09f, radius, .15f + t, 5.3f, .065f * fade, Ink(releaseColor, .91f * fade));
                FrontArc(Vector3.forward * .20f, radius * .65f, -1.31f + t, 4.2f,
                    .034f * fade, Ink(releaseColor, .61f * fade));
            }
            else
            {
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 2.39996f;
                    Vector3 drift = new(Mathf.Cos(angle), .34f + .27f * (i % 3), Mathf.Sin(angle));
                    Vector3 tip = drift * (.10f + t * .46f);
                    Line(tip - drift * (.13f * fade), tip, .031f * fade, Ink(Copper, .88f * fade));
                }
            }
            Upload();
        }

        private void FrontArc(Vector3 center, float radius, float start, float sweep, float width, Color ink)
        {
            Vector3 axis = new(0f, .76f, -.65f);
            Vector3 normal = Vector3.Cross(Vector3.right, axis);
            const int segments = 10;
            Vector3 previous = center + radius * (Mathf.Cos(start) * Vector3.right + Mathf.Sin(start) * axis);
            for (int i = 1; i <= segments; i++)
            {
                float angle = start + sweep * i / segments;
                Vector3 next = center + radius * (Mathf.Cos(angle) * Vector3.right + Mathf.Sin(angle) * axis);
                Line(previous, next, width, ink, normal);
                previous = next;
            }
        }

        private void Ring(float radius, float width, float center, int segments, Color ink)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * (2f * Mathf.PI / segments);
                float b = (i + 1) * (2f * Mathf.PI / segments);
                Line(Point(radius * Mathf.Sin(a), center + radius * Mathf.Cos(a)),
                    Point(radius * Mathf.Sin(b), center + radius * Mathf.Cos(b)), width, ink);
            }
        }

        private void Strip(float start, float end, float first, float last, Color ink) =>
            Quad(Point(-first, start), Point(first, start), Point(last, end), Point(-last, end), ink);

        private void Line(Vector3 a, Vector3 b, float width, Color ink) => Line(a, b, width, ink, Vector3.up);

        private void Line(Vector3 a, Vector3 b, float width, Color ink, Vector3 normal)
        {
            Vector3 side = Vector3.Cross(b - a, normal).normalized * (width * .5f);
            Quad(a - side, a + side, b + side, b - side, ink);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ink)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            colors.Add(ink); colors.Add(ink); colors.Add(ink); colors.Add(ink);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        private void ResetGeometry()
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
        }

        private void Upload()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            surface.enabled = true;
        }

        private static Vector3 Point(float x, float z) => new(x, 0f, z);
        private static Color Ink(Color color, float a) => new(color.r, color.g, color.b, a);
        private void OnDestroy() => Destroy(mesh);
    }
}
