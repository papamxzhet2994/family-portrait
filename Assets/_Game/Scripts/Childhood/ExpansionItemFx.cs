using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Childhood
{
    internal static partial class ExpansionItemArt
    {
        internal static void Play(string id, Vector3 position, Vector3 direction, float radius = 1f, bool playAudio = true)
        {
            int index = Index(id);
            // The breath owns a persistent mesh. Slot 12 here is the aftershock warning.
            if (index < 0 || id == RunItemLoadout.DeepBreath)
                return;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            var heading = Quaternion.LookRotation(flat.sqrMagnitude < .0001f ? Vector3.forward : flat);
            bool shown = ExpansionItemFx.Add(index, position, heading, Mathf.Clamp(radius, .35f, 4.2f), Accent[index]);
            if (shown && playAudio)
                PlaySound(index, position + Vector3.up * .32f);
        }

        internal static void PlayAftershockLeadIn(Vector3 position, Vector3 direction, float radius, float seconds)
        {
            if (!(seconds > 0f))
                return;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            var heading = Quaternion.LookRotation(flat.sqrMagnitude < .0001f ? Vector3.forward : flat);
            ExpansionItemFx.Add(ExpansionItemFx.AftershockLead, position, heading, Mathf.Clamp(radius, .35f, 4.2f),
                Accent[ExpansionItemFx.Aftershock], duration: seconds);
        }

        internal static void ClearEffects() => ExpansionItemFx.ClearAll();
    }

    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class ExpansionItemFx : MonoBehaviour
    {
        private struct Burst
        {
            public Matrix4x4 Frame;
            public Vector3 Position;
            public Color Ink;
            public float Age, Radius, Duration;
            public bool Live => Duration > 0f && Age < Duration;
            public int Motif, Salt;
        }

        private const float Tau = Mathf.PI * 2f;
        // Two shared slots for routine attack decoration, one for collapse, two timed lead-ins,
        // one for the actual aftershock contact and one per rare active cast. No cross-tier stealing.
        private const int Capacity = 8, MinorSlots = 2, FirstLeadSlot = 3, LeadSlots = 2;
        internal const int Aftershock = 8, AftershockLead = 12;
        private static readonly Color Chalk = new(.93f, .90f, .79f);
        private static readonly Color Night = new(.12f, .09f, .16f);
        private static readonly Color Cyan = new(.48f, .85f, .95f);
        private static readonly Color Lilac = new(.79f, .50f, .80f);
        private static readonly Vector3 Rise = Vector3.up;
        private static ExpansionItemFx active;
        private readonly Burst[] bursts = new Burst[Capacity];
        private AttackEffectMesh surface;
        private Material lowPriorityMaterial;
        private bool occupied, added;
        private float drawnDensity = -1f, drawnFlash = -1f;
        private int sequence;
        private bool layerFadesMinor;

        private void Awake()
        {
            surface = new AttackEffectMesh(this, "Expansion items · shared combat mesh", 6400);
            var renderer = GetComponent<MeshRenderer>();
            Material warning = renderer.sharedMaterial;
            if (warning != null)
            {
                // In the same transparent pass as the hostile tell, draw item accents first.
                // Keep the shared resource itself unchanged (enemies and room hazards use it).
                lowPriorityMaterial = new Material(warning)
                {
                    name = "Item accents · beneath hostile warnings",
                    hideFlags = HideFlags.DontSave,
                    renderQueue = warning.renderQueue - 1
                };
                renderer.sharedMaterial = lowPriorityMaterial;
            }
        }

        internal static bool Add(int motif, Vector3 at, Quaternion heading, float radius, Color ink, float duration = 0f)
        {
            if (active == null)
                active = new GameObject("Expansion item combat accents").AddComponent<ExpansionItemFx>();
            return active.Enqueue(motif, at, heading, radius, ink, duration);
        }

        internal static void ClearAll()
        {
            if (active == null)
                return;
            System.Array.Clear(active.bursts, 0, active.bursts.Length);
            active.surface?.Hide();
            active.occupied = active.added = false;
        }

        private void OnDestroy()
        {
            if (active == this)
                active = null;
            surface?.Release();
            if (lowPriorityMaterial != null)
                Destroy(lowPriorityMaterial);
        }

        private bool Enqueue(int motif, Vector3 at, Quaternion heading, float radius, Color ink, float duration)
        {
            int slot = motif switch { 0 => 2, AftershockLead => PickSlot(FirstLeadSlot, LeadSlots),
                Aftershock => 5, 10 => 6, 11 => 7, _ => PickSlot(0, MinorSlots) };
            if (motif == Aftershock)
                RetireLead(at);
            else if (slot < MinorSlots)
            {
                // A shotgun/synergy can report several contacts within a single rendered frame.
                // Keep one accent per motif in the same patch instead of drawing brighter stacks.
                for (int i = 0; i < MinorSlots; i++)
                {
                    ref var old = ref bursts[i];
                    if (old.Live && old.Motif == motif && old.Age < .10f &&
                        (old.Position - at).sqrMagnitude <= .64f * .64f)
                        return false;
                }
            }
            bursts[slot] = new Burst
            {
                Frame = transform.worldToLocalMatrix * Matrix4x4.TRS(at + Rise * .05f, heading, Vector3.one),
                Position = at, Ink = ink, Radius = radius, Motif = motif, Salt = ++sequence % 83,
                Duration = duration > 0f ? duration : motif switch
                    { 0 => .51f, Aftershock => .55f, 10 => .62f, 11 => .67f, _ => .31f }
            };
            occupied = added = true;
            return true;
        }

        private int PickSlot(int first, int count)
        {
            int oldest = first;
            for (int i = first; i < first + count; i++)
            {
                if (!bursts[i].Live)
                    return i;
                if (bursts[i].Duration - bursts[i].Age < bursts[oldest].Duration - bursts[oldest].Age)
                    oldest = i;
            }
            return oldest;
        }

        private void RetireLead(Vector3 at)
        {
            int match = -1;
            for (int i = FirstLeadSlot; i < FirstLeadSlot + LeadSlots; i++)
            {
                if (bursts[i].Live && (bursts[i].Position - at).sqrMagnitude < .015f &&
                    (match < 0 || bursts[i].Age > bursts[match].Age))
                    match = i;
            }
            if (match >= 0)
                bursts[match] = default;
        }

        private void LateUpdate()
        {
            if (!occupied)
                return;
            float dt = Time.deltaTime;
            float density = CombatVisuals.Density, flash = AccessibilitySettings.FlashIntensity;
            if (dt <= 0f && !added && drawnDensity == density && drawnFlash == flash)
                return;
            drawnDensity = density;
            drawnFlash = flash;
            occupied = added = false;
            surface.Begin();
            layerFadesMinor = false;
            for (int i = MinorSlots; i < bursts.Length && !layerFadesMinor; i++)
                layerFadesMinor = bursts[i].Live;
            for (int i = 0; i < bursts.Length; i++)
            {
                ref var burst = ref bursts[i];
                if (burst.Duration <= 0f)
                    continue;
                float age = Mathf.Clamp01(burst.Age / burst.Duration);
                if (age >= 1f)
                {
                    burst = default;
                    continue;
                }
                Write(burst, age, i < MinorSlots);
                burst.Age += dt;
                occupied = true;
            }
            if (occupied)
                surface.Upload();
            else
                surface.Hide();
        }

        private void Write(in Burst b, float t, bool minor)
        {
            float fade = 1f - Mathf.SmoothStep(0f, 1f, t);
            float strength = fade * Mathf.Lerp(.47f, 1f, CombatVisuals.Density) * CombatVisuals.Flash(.72f) *
                (minor ? (layerFadesMinor ? .51f : .76f) : .90f);
            float radius = b.Radius;
            switch (b.Motif)
            {
                case 0:
                {
                    // Three low lips fold inward with open gaps. The cold narrow
                    // strokes communicate the pull without concealing active enemies.
                    float collapse = 1f - t * t;
                    Color pigment = CombatVisuals.Safe(b.Ink);
                    float rim = radius * (.16f + .78f * collapse);
                    for (int band = 0; band < 3; band++)
                    {
                        float bearing = b.Salt * .29f + band * Tau / 3f + t * .48f;
                        Arc(b.Frame, Rise * .058f, rim, bearing, 1.30f, .042f,
                            Ink(pigment, strength * .70f), 12, folded: .05f);
                        Vector3 ray = Ray(bearing + .64f);
                        Line(b.Frame, ray * (rim * .87f) + Rise * .072f, ray * (rim * .66f) + Rise * .078f,
                            .026f, Ink(Chalk, strength * .66f));
                    }
                    if (CombatVisuals.Density > .37f)
                        Flecks(b.Frame, radius, 4, t, strength * .42f, b.Salt, pigment, drawIn: true);
                    break;
                }
                case 1:
                {
                    Vector3 middle = Rise * .29f;
                    float opening = .25f + t * .44f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 f = middle + Vector3.right * (side * opening * radius);
                        Arc(b.Frame, f, .47f * radius, -1.15f + side * .14f, 2.34f, .052f,
                            Ink(side < 0 ? b.Ink : Chalk, strength), 12, folded: .28f);
                    }
                    Flecks(b.Frame, radius, CombatVisuals.Details(10, 4), t, strength, b.Salt, b.Ink, glass: true);
                    break;
                }
                case 2:
                    Scans(b.Frame, radius, t, strength, b.Salt, b.Ink);
                    break;
                case 3:
                    Nerves(b.Frame, radius, t, strength, b.Salt, b.Ink);
                    break;
                case 4:
                    Channel(b.Frame, radius, t, strength, b.Salt, b.Ink);
                    break;
                case 5:
                    Spectres(b.Frame, radius, t, strength, b.Salt, b.Ink);
                    break;
                case 6:
                {
                    float tick = radius * Mathf.Lerp(.51f, .24f, t);
                    Arc(b.Frame, Rise * .038f, tick, .08f, Tau - .16f, .045f, Ink(b.Ink, strength), 16);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 from = Ray(1.5708f * i) * (tick * 1.45f);
                        Line(b.Frame, from + Rise * .046f, from * .69f + Rise * .084f,
                            .052f, Ink(Chalk, strength));
                    }
                    break;
                }
                case 7:
                {
                    // Split lobes leave the same intentional gap as the broken diaphragm prop.
                    float s = radius * (.36f + .46f * t);
                    Arc(b.Frame, Rise * .067f, s, -.05f, 2.67f, .062f, Ink(b.Ink, strength), 14, folded: .22f);
                    Arc(b.Frame, Rise * .067f, s * .89f, 3.34f, 2.26f, .047f, Ink(Chalk, strength * .69f), 12, folded: .12f);
                    break;
                }
                case AftershockLead:
                    DrawAftershockLead(b.Frame, radius, t);
                    break;
                case Aftershock:
                    GroundShock(b.Frame, radius, t, strength, b.Salt, b.Ink);
                    break;
                case 9:
                    Slashes(b.Frame, radius, t, strength, b.Ink);
                    break;
                case 10:
                    Pixels(b.Frame, radius, t, strength, b.Salt);
                    break;
                default:
                    Paper(b.Frame, radius, t, strength, b.Salt, b.Ink);
                    break;
            }
        }

        private void Scans(Matrix4x4 local, float radius, float t, float fade, int salt, Color tone)
        {
            for (int row = 0; row < CombatVisuals.Details(8, 4); row++)
            {
                float stamp = Mathf.Repeat(salt * .126f + row * .617f, 1f);
                float y = .098f + row * .041f + t * .18f;
                float z = radius * (.10f + t * (.37f + stamp * .73f));
                float slide = stamp * .39f - .2f;
                Vector3 a = new(radius * (slide - .24f), y, z);
                Vector3 c = new(radius * (slide + .07f + .28f * stamp), y + .004f, z);
                Line(local, a, c, .029f + .032f * stamp, Ink(row % 3 == 0 ? Chalk : tone, fade * (.80f + .18f * stamp)),
                    Vector3.forward);
            }
        }

        private void Nerves(Matrix4x4 local, float radius, float t, float fade, int salt, Color tone)
        {
            int paths = CombatVisuals.Details(6, 3);
            float reach = radius * Mathf.Lerp(.19f, .90f, Mathf.SmoothStep(0f, 1f, t));
            for (int i = 0; i < paths; i++)
            {
                Vector3 ray = Ray(Tau * i / paths + .51f * salt);
                Vector3 side = Vector3.Cross(Rise, ray);
                Vector3 first = Rise * .12f, wave = ray * (reach *.35f) + side * .13f + Rise * (.14f + .18f * t);
                Vector3 joint = ray * (reach *.74f) - side * .077f + Rise * .073f;
                Line(local, first, wave, .043f, Ink(Chalk, fade));
                Line(local, wave, joint, .047f, Ink(tone, fade));
                Line(local, joint, ray * reach + Rise * .062f, .024f, Ink(Chalk, fade));
                Line(local, wave, joint + side * (reach * .27f) + Rise * .11f, .023f, Ink(tone, fade * .78f));
            }
        }

        private void Channel(Matrix4x4 local, float radius, float t, float fade, int salt, Color hue)
        {
            float frame = radius * Mathf.Lerp(.76f, .38f, t), h = Mathf.Lerp(.43f, .08f, t);
            Vector3 a = new(-frame, h, -.48f * frame);
            Vector3 b = new(frame, h, -.48f * frame);
            Vector3 c = new(frame, h, frame * .52f);
            Vector3 d = new(-frame, h, frame * .52f);
            Color edge = Ink(hue, fade);
            Line(local, a, b, .053f, edge); Line(local, b, c, .053f, edge);
            Line(local, c, d, .053f, edge); Line(local, d, a, .053f, edge);
            float fold = Mathf.SmoothStep(0f, 1f, t);
            float z = Mathf.Lerp(d.z, a.z, fold);
            Line(local, new Vector3(-frame, h + .022f, z), new Vector3(frame, h + .022f, z),
                .045f, Ink(Chalk, fade * .75f));
            Scans(local, radius * .62f, t, fade * .54f, salt, hue);
        }

        private void Spectres(Matrix4x4 local, float radius, float t, float fade, int salt, Color hue)
        {
            for (int i = -1; i <= 1; i++)
            {
                float scale = i == 0 ? 1f : .76f;
                Vector3 center = new(i * radius * .33f, .12f + (.22f + .61f * t) * scale, -.16f * radius * t);
                float width = radius * .22f * scale;
                Vector3 a = center + new Vector3(-width, .13f, 0f), b = center + new Vector3(width, .13f, 0f);
                Vector3 tip = center + new Vector3(.026f * i, -.30f * scale, 0f);
                Tri(local, a, b, tip, Ink(Night, fade * .80f), Ink(hue, fade * .45f));
                Tri(local, a, a + new Vector3(-.06f, .16f, 0f), center,
                    Ink(hue, fade * .72f), Ink(Night, fade * .75f));
                Tri(local, b, b + new Vector3(.06f, .15f, 0f), center,
                    Ink(hue, fade * .72f), Ink(Night, fade * .75f));
                Vector3 slit = center + Vector3.forward * .013f;
                Line(local, slit - Vector3.right * (width * .53f), slit - Vector3.right * (width * .24f),
                    .031f, Ink(Chalk, fade * .81f), Vector3.forward);
                Line(local, slit + Vector3.right * (width * .53f), slit + Vector3.right * (width * .24f),
                    .031f, Ink(Chalk, fade * .81f), Vector3.forward);
            }
            if (CombatVisuals.Density > .34f)
                Flecks(local, radius * .54f, 7, t, fade * .54f, salt, hue, drawIn: true);
        }

        private void DrawAftershockLead(Matrix4x4 local, float radius, float t)
        {
            // Fixed perimeter = affected ground, not a second hit. The broken rim doesn't translate
            // or flash; a short inward-facing tick closes before the real impact.
            const int marks = 12;
            Color violet = CombatVisuals.Safe(new Color(.77f, .65f, .85f));
            float ink = Mathf.Lerp(.46f, .62f, t) * CombatVisuals.Flash(.88f);
            float rise = .032f;
            for (int i = 0; i < marks; i++)
            {
                float start = i * Tau / marks;
                Vector3 a = Ray(start + .09f) * radius + Rise * rise;
                Vector3 b = Ray(start + .33f) * radius + Rise * rise;
                Line(local, a, b, .067f, Ink(Night, .55f));
                Line(local, a + Rise * .004f, b + Rise * .004f, .035f, Ink(violet, ink));
            }
            Vector3 tip = Vector3.forward * (radius * Mathf.Lerp(.46f, .20f, t)) + Rise * .046f;
            Vector3 basePoint = tip + Vector3.forward * radius * .15f;
            float barb = Mathf.Min(.095f, radius * .12f);
            Color ochre = new(.91f, .74f, .47f);
            Line(local, basePoint + Vector3.right * barb, tip, .035f, Ink(ochre, ink));
            Line(local, tip, basePoint - Vector3.right * barb, .035f, Ink(ochre, ink));
        }

        private void GroundShock(Matrix4x4 local, float radius, float t, float fade, int salt, Color hue)
        {
            float drift = 1f - (1f - t) * (1f - t);
            int rails = CombatVisuals.Details(7, 4);
            for (int i = 0; i < rails; i++)
            {
                float heading = salt * .214f + i * Tau / rails;
                Vector3 ray = Ray(heading);
                Vector3 side = Vector3.Cross(Rise, ray);
                float reach = radius * (.11f + drift * (.60f + .22f * Mathf.Abs(Mathf.Sin(i * 5.33f))));
                Vector3 knee = ray * (reach * .57f) + side * (.14f * reach) + Rise * .041f;
                Vector3 tip = ray * reach + Rise * .043f;
                Vector3 root = ray * (.15f * reach) + Rise * .044f;
                Line(local, root, knee, .055f, Ink(Night, fade * .8f));
                Line(local, knee, tip, .043f, Ink(hue, fade));
                Line(local, tip, tip + side * .21f + Rise * (Mathf.Sin(Mathf.PI * t) * .17f),
                    .027f, Ink(Chalk, fade * .69f));
            }
            Color edge = CombatVisuals.Safe(hue);
            for (int arc = 0; arc < 3; arc++)
                Arc(local, Rise * .053f, radius * (.45f + .5f * drift), salt * .6f + arc * Tau / 3f, 1.19f,
                    .043f, Ink(edge, fade * .54f), 9);
        }

        private void Slashes(Matrix4x4 local, float radius, float t, float fade, Color hue)
        {
            int blades = CombatVisuals.Details(3, 2);
            for (int i = 0; i < blades; i++)
            {
                Vector3 center = new((i - 1f) * .28f * radius, .12f + i * .12f, radius * (.17f + .59f * t));
                float reach = radius * (.36f + .57f * t) * (1f - i * .13f);
                Arc(local, center, reach, -.72f + i * .37f + t * .61f, 1.83f + i * .14f,
                    .093f - i * .019f, Ink(i == 1 ? Chalk : hue, fade), 12, folded: .46f);
            }
        }

        private void Pixels(Matrix4x4 local, float radius, float t, float fade, int salt)
        {
            int cells = CombatVisuals.Details(32, 12);
            float drift = Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < cells; i++)
            {
                Vector3 ray = Ray(salt * .47f + i * 2.39996f);
                float u = Mathf.Repeat(i * .317f + salt * .01f, 1f);
                Vector3 p = ray * (radius * (.21f + (.36f + .31f * u) * drift)) +
                    Rise * (.10f + (.21f + .68f * u) * drift);
                float size = Mathf.Lerp(.033f, .089f, u) * (1f - t * .31f);
                Color hue = i % 4 == 0 ? Lilac : Cyan;
                surface.Stamp(local.MultiplyPoint3x4(p), local.MultiplyVector(Vector3.right * size),
                    local.MultiplyVector(Rise * size), Ink(hue, fade * (.61f + .30f * u)), Brush.Flat);
                if (i % 3 == 0)
                    surface.Stamp(local.MultiplyPoint3x4(p), local.MultiplyVector(Vector3.forward * size),
                        local.MultiplyVector(Rise * size), Ink(hue, fade * .48f), Brush.Flat);
            }
        }

        private void Paper(Matrix4x4 local, float radius, float t, float fade, int salt, Color hue)
        {
            int pages = CombatVisuals.Details(14, 6);
            for (int i = 0; i < pages; i++)
            {
                float angle = salt * .53f + i * 2.39996f;
                Vector3 ray = Ray(angle), side = Vector3.Cross(Rise, ray);
                float fold = Mathf.Sin(t * (6.2f + i) + .68f * i), bias = i % 6 / 6f;
                Vector3 center = ray * (radius * (.09f + t * (.27f + .51f * bias))) +
                    Rise * (.11f + (.24f + .52f * bias) * Mathf.Sin(Mathf.PI * t));
                float size = Mathf.Lerp(.095f, .163f, bias) * Mathf.Lerp(.79f, 1.05f, t);
                Vector3 x = side * size, y = (Rise * (.75f + .23f * fold) + ray * fold) * size;
                surface.Quad(local.MultiplyPoint3x4(center - x - y), local.MultiplyPoint3x4(center + x - y * .74f),
                    local.MultiplyPoint3x4(center + x * .87f + y), local.MultiplyPoint3x4(center - x * .72f + y * .87f),
                    Ink(i % 3 == 0 ? Night : hue, fade * .84f), Ink(Chalk, fade * .75f));
                Line(local, center - x * .64f + Vector3.forward * .006f, center + x * .47f + Vector3.forward * .006f,
                    .028f, Ink(Night, fade * .57f), Vector3.forward);
            }
        }

        private void Flecks(Matrix4x4 local, float radius, int count, float t, float fade, int salt, Color hue,
            bool glass = false, bool drawIn = false)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = salt * .487f + i * 2.39996f, lean = i % 5 / 5f;
                Vector3 ray = Ray(angle), side = Vector3.Cross(Rise, ray);
                Vector3 p = ray * (radius * (.18f + (drawIn ? 1f - t : t) * (.38f + .4f * lean))) +
                    Rise * (.12f + (.13f + .41f * lean) * Mathf.Sin(Mathf.PI * t));
                float size = (glass ? .081f : .054f) * (1f + .47f * lean);
                Vector3 a = side * size, b = (Rise + ray * Mathf.Sin(angle + t * 7.6f)) * size;
                Tri(local, p - a, p + a * .67f + ray * size, p + b * (glass ? 2.1f : 1.2f),
                    Ink(hue, fade * .76f), Ink(Chalk, fade));
            }
        }

        private void Arc(Matrix4x4 local, Vector3 center, float radius, float start, float run, float width,
            Color ink, int segments, float folded = 0f)
        {
            for (int i = 0; i < segments; i++)
            {
                float u = i / (float)segments, v = (i + 1f) / segments;
                if (i % 7 == 5 && segments > 12)
                    continue;
                Vector3 a = center + Ray(start + run * u) * radius + Rise * (folded * Mathf.Sin(u * Mathf.PI));
                Vector3 b = center + Ray(start + run * v) * radius + Rise * (folded * Mathf.Sin(v * Mathf.PI));
                Line(local, a, b, width, ink);
                if (folded > .02f && CombatVisuals.Density > .3f)
                    Tri(local, a, b, (a + b) * .5f + Rise * folded * .37f,
                        Ink(ink, ink.a * .27f), Ink(Chalk, ink.a * .62f));
            }
        }

        private static Vector3 Ray(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        private void Line(Matrix4x4 local, Vector3 a, Vector3 b, float width, Color ink, Vector3 normal = default)
        {
            if (normal.sqrMagnitude < .5f)
                normal = Rise;
            surface.Ribbon(local.MultiplyPoint3x4(a), local.MultiplyPoint3x4(b), width, width,
                ink, ink, local.MultiplyVector(normal), Brush.Ink);
        }

        private void Tri(Matrix4x4 local, Vector3 a, Vector3 b, Vector3 c, Color near, Color far) =>
            surface.Triangle(local.MultiplyPoint3x4(a), local.MultiplyPoint3x4(b), local.MultiplyPoint3x4(c), near, far);
    }
}
