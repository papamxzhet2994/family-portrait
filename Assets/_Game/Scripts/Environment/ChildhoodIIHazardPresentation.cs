using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Environment
{
    // One room-local mesh, no emitted GameObjects, lights, or physics bodies.
    [DisallowMultipleComponent]
    internal sealed class ChildhoodIIHazardPresentation : MonoBehaviour
    {
        private static readonly Color Chalk = new(.97f, .90f, .73f);
        private static readonly Color Amber = new(.98f, .67f, .24f);
        private static readonly Color Graphite = new(.105f, .082f, .12f);
        private static readonly Color Current = new(.46f, .84f, 1f);
        private static readonly Color Signal = new(.55f, .86f, .72f);
        private static readonly Color Wood = new(.76f, .53f, .36f);
        private static readonly Color Glass = new(.71f, .91f, .98f);
        private static readonly Color Spring = new(.88f, .69f, .94f);
        private static readonly Color Dust = new(.67f, .54f, .45f);
        private static readonly Color Heat = new(.98f, .51f, .19f);
        private const float Tau = Mathf.PI * 2f;

        private ChildhoodIIHazardKind kind;
        private AttackEffectMesh inkMesh;
        private Transform canvas, model;
        private Matrix4x4 frame;
        private Quaternion restRotation;
        private bool posed, spent, canPose;
        private int sequence;

        internal void Initialize(ChildhoodIIHazardKind value, Transform visual)
        {
            kind = value;
            model = visual;
            canPose = model != null && model != transform && kind is
                (ChildhoodIIHazardKind.Wire or ChildhoodIIHazardKind.Television or ChildhoodIIHazardKind.Toy
                or ChildhoodIIHazardKind.Mirror or ChildhoodIIHazardKind.Explosive);
            if (canPose)
                restRotation = model.localRotation;
            var mark = new GameObject("Room hazard · warning and debris");
            mark.transform.SetParent(transform, false);
            canvas = mark.transform;
            mark.AddComponent<MeshFilter>();
            mark.AddComponent<MeshRenderer>();
            inkMesh = new AttackEffectMesh(mark.GetComponent<MeshFilter>(), "Childhood II environmental attack", 1100, hazard: true);
            ChildhoodIIHazardVoice.Warm(kind);
        }

        internal void Cue(bool live, Vector3 origin)
        {
            if (!live)
                ++sequence;
            ChildhoodIIHazardVoice.Play(kind, live, origin + Vector3.up * .32f);
        }

        internal void Draw(Vector3 origin, Vector3 direction, float reach, float halfWidth, float radius,
            bool live, float progress)
        {
            if (inkMesh == null)
                return;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            var rotation = Quaternion.LookRotation(flat.sqrMagnitude > .0001f ? flat : Vector3.forward);
            frame = canvas.worldToLocalMatrix * Matrix4x4.TRS(origin + Vector3.up * .055f, rotation, Vector3.one);
            float t = Mathf.Clamp01(progress);
            inkMesh.Begin();
            if (live)
                DrawLive(reach, halfWidth, radius, t);
            else
                DrawWarning(reach, halfWidth, radius, t);
            inkMesh.Upload();
            PoseModel(live, t);
        }

        internal void Clear()
        {
            inkMesh?.Hide();
            RestorePose();
        }

        internal void SetSpent(bool value)
        {
            spent = value;
            if (spent)
                RestorePose();
        }

        private void OnDisable() => Clear();

        private void OnDestroy() => inkMesh?.Release();

        private void RestorePose()
        {
            if (posed && model != null)
                model.localRotation = restRotation;
            posed = false;
        }

        private void PoseModel(bool live, float t)
        {
            if (!canPose || spent || model == null)
                return;
            float load = Mathf.SmoothStep(0f, 1f, t);
            float release = 1f - load;
            float shake = (live ? release : .22f + .78f * load) *
                Mathf.Sin((live ? 2.5f : 3.5f) * Tau * t);
            Vector3 euler = kind switch
            {
                ChildhoodIIHazardKind.Wire => new(0f, .9f * shake, 1.8f * shake),
                ChildhoodIIHazardKind.Television => new(live ? -3.2f * release : 1.9f * load, 0f, .83f * shake),
                ChildhoodIIHazardKind.Mirror => new(.75f * shake, 0f, 1.55f * shake),
                ChildhoodIIHazardKind.Toy => new(live ? -14f * release : 8f * load, 4f * shake, 6f * shake),
                _ => new(1.45f * shake, 0f, 2.6f * shake)
            };
            model.localRotation = restRotation * Quaternion.Euler(euler);
            posed = true;
        }

        private void DrawWarning(float reach, float width, float radius, float t)
        {
            float gain = Mathf.Lerp(.66f, .95f, Mathf.SmoothStep(0f, 1f, t));
            Color key = kind switch
            {
                ChildhoodIIHazardKind.Television => Signal,
                ChildhoodIIHazardKind.Mirror => Glass,
                ChildhoodIIHazardKind.Toy => Spring,
                ChildhoodIIHazardKind.MovingObstacle => Chalk,
                _ => Amber
            };
            if (kind is ChildhoodIIHazardKind.Television or ChildhoodIIHazardKind.Furniture or ChildhoodIIHazardKind.MovingObstacle)
            {
                // Both edges and terminal crossbars are sketched; only the centre chevrons move.
                DrawLane(reach, width, gain, key, kind == ChildhoodIIHazardKind.Television ? .58f : .89f);
                if (kind == ChildhoodIIHazardKind.MovingObstacle)
                {
                    Chevrons(reach, width, gain, key, t);
                    float depth = radius > .05f ? radius : ChildhoodIIHazard.MovingHalfDepth;
                    Brackets(reach, width, depth, gain, key);
                }
                else if (kind == ChildhoodIIHazardKind.Television)
                {
                    Chevrons(reach * .64f, width, gain, key, t);
                    Raster(reach * .22f, width * .78f, t, gain);
                }
                else
                {
                    float cursor = reach * Mathf.Lerp(.25f, .92f, t);
                    Line(new Vector3(-width * .80f, 0f, cursor), new Vector3(width * .80f, 0f, cursor),
                        .045f, Ink(Chalk, gain), Brush.Ink);
                }
                return;
            }

            Border(radius, gain, key, true);
            switch (kind)
            {
                case ChildhoodIIHazardKind.Wire:
                    BoltMark(radius, t, gain);
                    break;
                case ChildhoodIIHazardKind.Mirror:
                    Cracks(radius * .72f, t, gain, Glass, 4);
                    break;
                case ChildhoodIIHazardKind.Floor:
                    Cracks(radius * .88f, t, gain, Amber, 5);
                    break;
                case ChildhoodIIHazardKind.Toy:
                    Coil(radius * .47f, Mathf.Lerp(.48f, .14f, t), t, gain, Spring);
                    break;
                case ChildhoodIIHazardKind.Explosive:
                    Fuse(radius, t, gain);
                    break;
            }
        }

        private void DrawLive(float reach, float width, float radius, float t)
        {
            float air = 1f - Mathf.SmoothStep(0f, 1f, t);
            switch (kind)
            {
                case ChildhoodIIHazardKind.Wire:
                    Border(radius, .72f * air, Current, false);
                    ArcDischarge(radius, t, air);
                    break;
                case ChildhoodIIHazardKind.Television:
                    Pulse(reach, width, t);
                    break;
                case ChildhoodIIHazardKind.Furniture:
                    DrawLane(reach, width, .70f * air, Wood, .60f);
                    if (t >= ChildhoodIIHazard.FurnitureContact)
                    {
                        float splash = Mathf.InverseLerp(ChildhoodIIHazard.FurnitureContact, 1f, t);
                        Cloud(Vector3.forward * reach * .64f, width * 1.1f, splash, Wood, stretch: 1.5f);
                        Fragments(Vector3.forward * reach * .57f, width * 1.15f, splash, Wood, 12, 1);
                    }
                    break;
                case ChildhoodIIHazardKind.Mirror:
                    Border(radius, .55f * air, Glass, false);
                    Fragments(Vector3.zero, radius * .86f, t, Glass, 15, 2);
                    break;
                case ChildhoodIIHazardKind.Floor:
                    // The cracked skin remains visible at full gameplay strength for every damaging frame.
                    Border(radius, .89f, Amber, false);
                    Cracks(radius * .88f, .96f, .84f, Heat, 5);
                    Cloud(Vector3.zero, radius * .54f, t, Dust);
                    Fragments(Vector3.zero, radius * .56f, t, Dust, 7, 0);
                    break;
                case ChildhoodIIHazardKind.Toy:
                    Border(radius, .54f * air, Spring, false);
                    Coil(radius * Mathf.Lerp(.60f, .34f, t), .19f + .56f * Mathf.Sin(Mathf.PI * t), t, air, Spring);
                    Fragments(Vector3.zero, radius * .71f, t, Chalk, 7, 3);
                    break;
                case ChildhoodIIHazardKind.MovingObstacle:
                    float at = reach * t;
                    DrawLane(reach, width, .54f * air, Chalk, .52f);
                    Brackets(at, width, radius > .05f ? radius : ChildhoodIIHazard.MovingHalfDepth, .58f * air, Chalk);
                    Cloud(Vector3.forward * Mathf.Max(0f, at - .34f), width, t, Dust);
                    break;
                case ChildhoodIIHazardKind.Explosive:
                    Border(radius, .62f * air, Heat, false);
                    float flash = CombatVisuals.Flash() * air * air * Mathf.Clamp01(1f - t * 5f);
                    if (flash > .015f)
                        Stamp(Vector3.up * .04f, Vector3.right * radius * .67f, Vector3.forward * radius * .67f,
                            Ink(Chalk, .63f * flash), Brush.Dust);
                    Cloud(Vector3.zero, radius * .71f, t, Dust, stretch: 1f);
                    Fragments(Vector3.zero, radius * .95f, t, Heat, 17, 0);
                    break;
            }
        }

        private void DrawLane(float reach, float width, float gain, Color hue, float edge)
        {
            if (reach <= .01f || gain < .01f)
                return;
            Color uncertain = Ink(hue, gain * edge);
            const int dashes = 6;
            for (int i = 0; i < dashes; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * width;
                float z = reach * i / dashes;
                Line(new Vector3(x, 0f, z), new Vector3(x, 0f, z + reach / dashes * .73f),
                    .05f, uncertain, Brush.Ink);
            }
            Line(new Vector3(-width, 0f, reach), new Vector3(width, 0f, reach), .041f, uncertain);
        }

        private void Chevrons(float reach, float width, float gain, Color hue, float t)
        {
            for (int i = 0; i < 3; i++)
            {
                float z = reach * (.16f + .26f * i + .10f * t);
                float notch = Mathf.Min(.17f, reach * .11f);
                Vector3 tip = new(0f, .012f, z + notch);
                Color color = Ink(hue, gain * (.77f + i * .09f));
                Line(new Vector3(-width * .46f, .012f, z - notch), tip, .053f, color);
                Line(tip, new Vector3(width * .46f, .012f, z - notch), .053f, color);
            }
        }

        private void Brackets(float center, float width, float depth, float gain, Color color)
        {
            Color rim = Ink(color, gain);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 outer = new(width * x, .01f, center + depth * z);
                Line(outer - Vector3.right * x * .24f, outer, .068f, rim);
                Line(outer, outer - Vector3.forward * z * .22f, .068f, rim);
            }
        }

        private void Raster(float center, float width, float t, float gain)
        {
            for (int i = 0; i < 3; i++)
            {
                float w = width * (.64f + .17f * i);
                float y = .11f + i * .085f + t * .06f;
                Line(new Vector3(-w, y, center), new Vector3(w, y, center),
                    .035f, Ink(Signal, gain * (.31f + i * .11f)), Brush.Ink);
            }
        }

        private void Border(float radius, float gain, Color color, bool dashed)
        {
            if (radius <= 0f || gain < .01f)
                return;
            const int sides = 32;
            Color shadow = Ink(Graphite, gain * .78f);
            Color edge = Ink(color, gain);
            for (int i = 0; i < sides; i++)
            {
                if (dashed && (i % 4) == 3)
                    continue;
                float a = Tau * i / sides;
                Vector3 from = Ray(a) * radius;
                Vector3 to = Ray(a + Tau / sides) * radius;
                Line(from, to, .082f, shadow);
                Line(from + Vector3.up * .006f, to + Vector3.up * .006f, .046f, edge, Brush.Ink);
            }
        }

        private void BoltMark(float radius, float t, float gain)
        {
            float size = radius * .36f;
            Vector3 a = new(-.22f, .016f, .78f), b = new(.48f, .016f, .18f);
            Vector3 c = new(-.4f, .016f, .01f), d = new(.17f, .016f, -.67f);
            Color line = Ink(Amber, .48f * gain);
            Line(a * size, b * size, .065f, line);
            Line(b * size, c * size, .065f, line);
            Line(c * size, d * size, .065f, line);
            Vector3 start = t < .34f ? a : t < .67f ? b : c;
            Vector3 end = t < .34f ? b : t < .67f ? c : d;
            float progress = Mathf.Clamp01(t * 3f - (t < .34f ? 0f : t < .67f ? 1f : 2f));
            Line(start * size, Vector3.Lerp(start, end, progress) * size, .069f, Ink(Chalk, gain), Brush.Ink);
        }

        private void Fuse(float radius, float t, float gain)
        {
            Vector3 a = new(-.23f, .018f, -.06f);
            Vector3 b = new(-.05f, .14f, .16f);
            Vector3 c = new(.23f, .10f, .08f);
            Line(a, b, .053f, Ink(Amber, gain), Brush.Ink);
            Line(b, c, .053f, Ink(Amber, gain), Brush.Ink);
            Vector3 light = t < .50f ? Vector3.Lerp(c, b, t * 2f) : Vector3.Lerp(b, a, t * 2f - 1f);
            float spark = .071f + radius * .04f;
            Stamp(light, Vector3.right * spark, Vector3.forward * spark, Ink(Chalk, gain), Brush.PackSpark);
            Line(Vector3.back * (.32f * radius), Vector3.back * (.32f * radius) +
                Vector3.right * Mathf.Lerp(.09f, .47f, t) * radius, .052f, Ink(Amber, gain), Brush.Ink);
        }

        private void Cracks(float radius, float t, float gain, Color hue, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 ray = Ray(i * Tau / count + .36f), side = Vector3.Cross(Vector3.up, ray);
                float reach = radius * Mathf.Lerp(.12f, .96f, t) * (i % 2 == 0 ? 1f : .79f);
                Vector3 first = ray * (reach * .31f) + side * (reach * .22f);
                Vector3 branch = ray * (reach * .68f) - side * (reach * .15f);
                Color edge = Ink(hue, gain * .83f);
                Line(Vector3.zero, first, .04f, edge, Brush.Ink);
                Line(first, branch, .044f, edge, Brush.Ink);
                Line(branch, ray * reach, .034f, edge, Brush.Ink);
                Line(first, branch + side * .24f * reach, .026f, Ink(hue, gain * .61f), Brush.Ink);
            }
        }

        private void ArcDischarge(float radius, float t, float fade)
        {
            int strands = CombatVisuals.Details(5, 2);
            for (int k = 0; k < strands; k++)
            {
                Vector3 ray = Ray(k * Tau / strands + sequence * .51f);
                Vector3 tangent = Vector3.Cross(Vector3.up, ray);
                Vector3 last = Vector3.up * (.11f + .16f * fade);
                float reach = radius * Mathf.Lerp(.53f, .98f, Mathf.SmoothStep(0f, 1f, t * 2.5f));
                float crest = Mathf.Lerp(.21f, .71f, AccessibilitySettings.FlashIntensity);
                for (int s = 1; s <= 7; s++)
                {
                    float u = s / 7f;
                    float bell = Mathf.Sin(Mathf.PI * u);
                    float zig = (s % 2 == 0 ? 1f : -1f) * .105f * bell;
                    Vector3 joint = ray * (reach * u) + tangent * zig +
                        Vector3.up * (bell * crest * Mathf.Lerp(.55f, 1f, fade) + .043f);
                    Ribbon(last, joint, .079f, .035f, Ink(Current, .83f * fade), Ink(Chalk, .52f * fade), tangent);
                    Ribbon(last, joint, .037f, .025f, Ink(Glass, .74f * fade), Ink(Current, .43f * fade), Vector3.up);
                    last = joint;
                }
            }
        }

        private void Pulse(float reach, float width, float t)
        {
            float front = reach * t, fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.89f, 1f, t)) * .39f;
            float tail = Mathf.Max(0f, front - ChildhoodIIHazard.TelevisionHalfDepth);
            float end = Mathf.Min(reach, front + ChildhoodIIHazard.TelevisionHalfDepth);
            Color edge = Ink(Signal, .92f * fade);
            Color fog = Ink(Signal, .23f * fade);
            Vector3 left = Vector3.left * width + Vector3.forward * front;
            Vector3 right = Vector3.right * width + Vector3.forward * front;
            Line(left, right, .075f, edge, Brush.Ink);
            Line(new Vector3(-width, 0f, tail), new Vector3(-width, 0f, end), .047f, edge);
            Line(new Vector3(width, 0f, tail), new Vector3(width, 0f, end), .047f, edge);
            int bars = CombatVisuals.Details(7, 3);
            for (int i = 0; i < bars; i++)
            {
                float u = (i + .5f) / bars * 2f - 1f;
                float x = u * width;
                float rise = (.27f + .52f * (1f - u * u)) * (.76f + .24f * Mathf.Sin(t * 12f + i * 1.6f));
                Vector3 heel = new(x, .02f, tail);
                Vector3 tip = new(x, rise, front);
                Vector3 ridge = new(x, rise * .49f, end);
                Triangle(heel, tip, ridge, fog, edge);
                Ribbon(heel, tip, .065f, .024f, fog, Ink(Chalk, .78f * fade), Vector3.forward);
            }
        }

        private void Coil(float radius, float height, float t, float gain, Color hue)
        {
            int turns = CombatVisuals.Details(21, 12);
            float phase = t * 7.2f;
            Vector3 last = Ray(phase) * radius;
            for (int i = 1; i <= turns; i++)
            {
                float u = i / (float)turns;
                Vector3 next = Ray(phase + u * Tau * 2f) * radius * (1f - .25f * u) + Vector3.up * (height * u);
                Ribbon(last, next, .061f, .044f, Ink(hue, gain * .47f), Ink(Chalk, gain * .88f), Vector3.up);
                last = next;
            }
        }

        private void Cloud(Vector3 origin, float spread, float t, Color hue, float stretch = 1f)
        {
            int count = CombatVisuals.Details(7);
            float opacity = Mathf.Sin(Mathf.PI * t) * (.66f - .29f * t);
            float drift = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < count; i++)
            {
                Vector3 ray = Ray(i * 2.39996f + sequence * .47f);
                Vector3 tangent = Vector3.Cross(Vector3.up, ray);
                Vector3 travel = Vector3.Scale(ray, new Vector3(1f, 1f, stretch)) * (spread * (.19f + .87f * drift));
                Vector3 p = origin + travel + Vector3.up * (spread * (.08f + .60f * t));
                float size = spread * (.24f + .38f * drift);
                Stamp(p, tangent * size, Vector3.up * (size * .83f), Ink(hue, opacity), Brush.PackSmoke);
                Stamp(p + Vector3.up * size * .20f, ray * size * .72f, Vector3.up * size,
                    Ink(Graphite, opacity * .43f), Brush.Dust);
            }
        }

        private void Fragments(Vector3 origin, float radius, float t, Color hue, int maxCount, int style)
        {
            int count = CombatVisuals.Details(maxCount, 3);
            float air = 1f - Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < count; i++)
            {
                Vector3 ray = Ray(i * 2.39996f + sequence * .41f), side = Vector3.Cross(Vector3.up, ray);
                float speed = .68f + .32f * Mathf.Abs(Mathf.Sin(i * 2.87f));
                float flight = Mathf.Clamp01(t / (.60f + .37f * speed));
                float loft = 4f * flight * (1f - flight);
                float rise = radius * loft * (.29f + .32f * speed);
                Vector3 center = origin + ray * (radius * (.115f + (.93f * speed) * flight)) + Vector3.up * (.06f + rise);
                float spin = i * 1.29f + t * (5.7f + speed * 7f);
                float size = (.075f + radius * .057f) * speed;
                Vector3 a = (side * Mathf.Cos(spin) + Vector3.up * Mathf.Sin(spin)) * size;
                Vector3 b = (Vector3.up * Mathf.Cos(spin) - side * Mathf.Sin(spin)) * size;
                float stretch = style == 1 ? 2.7f : style == 2 ? 2.1f : 1.12f;
                Color face = Ink(hue, (.61f + .29f * speed) * air);
                Color ridge = Ink(style == 2 ? Chalk : hue, air * .74f);
                Triangle(center - a, center + a * .72f + ray * size, center + b * stretch, face, ridge);
                Triangle(center + a * .72f + ray * size, center - b * .91f, center + b * stretch,
                    Ink(Graphite, air * .49f), face);
                if (style == 3 && CombatVisuals.Density > .34f)
                    Ribbon(center, center + b * 1.8f, .018f, .04f, ridge, face, Vector3.up, Brush.Ink);
                if (style == 2 && AccessibilitySettings.FlashIntensity > .15f && i % 3 == 0)
                    Ribbon(center - ray * (size * 1.64f), center, .018f, .043f,
                        Ink(hue, 0f), Ink(Chalk, air * CombatVisuals.Flash() * .82f), Vector3.up);
            }
        }

        private static Vector3 Ray(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        private void Line(Vector3 from, Vector3 to, float width, Color color, Brush brush = Brush.Flat) =>
            Ribbon(from, to, width, width, color, color, Vector3.up, brush);

        private void Ribbon(Vector3 a, Vector3 b, float startWidth, float endWidth, Color start, Color end,
            Vector3 normal, Brush brush = Brush.Ink) =>
            inkMesh.Ribbon(frame.MultiplyPoint3x4(a), frame.MultiplyPoint3x4(b), startWidth, endWidth, start, end,
                frame.MultiplyVector(normal).normalized, brush);

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color start, Color end) =>
            inkMesh.Triangle(frame.MultiplyPoint3x4(a), frame.MultiplyPoint3x4(b), frame.MultiplyPoint3x4(c), start, end);

        private void Stamp(Vector3 center, Vector3 axis, Vector3 lift, Color color, Brush brush) =>
            inkMesh.Stamp(frame.MultiplyPoint3x4(center), frame.MultiplyVector(axis), frame.MultiplyVector(lift), color, brush);
    }
}
