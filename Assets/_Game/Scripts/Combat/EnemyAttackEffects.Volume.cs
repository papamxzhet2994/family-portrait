using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        private void RenderVolume(Matrix4x4 frame, EnemyAttackFx kind, float t, float size,
            float fade, float seed, bool reduced)
        {
            switch (kind)
            {
                case EnemyAttackFx.ResonanceLink:
                case EnemyAttackFx.SpeakerBurst:
                    return;
                case EnemyAttackFx.SignalCable:
                    Coil(frame, t, size, fade, seed, reduced);
                    return;
                case EnemyAttackFx.ToyLanding:
                case EnemyAttackFx.CuddlesLanding:
                case EnemyAttackFx.CuddlesStomp:
                case EnemyAttackFx.CuddlesOuterStomp:
                case EnemyAttackFx.BossSlam:
                case EnemyAttackFx.BossPhase:
                case EnemyAttackFx.SignalStatic:
                case EnemyAttackFx.SignalSwitch:
                case EnemyAttackFx.TantrumFrenzy:
                    Debris(frame, kind, t, size, fade, seed, reduced);
                    return;
                case EnemyAttackFx.WhisperRush:
                case EnemyAttackFx.CrawlerClaw:
                case EnemyAttackFx.TantrumRush:
                case EnemyAttackFx.BossBite:
                case EnemyAttackFx.CuddlesHug:
                    Rift(frame, kind, t, size, fade, reduced);
                    return;
                default:
                    Pressure(frame, kind, t, size, fade, seed, reduced);
                    return;
            }
        }

        private void Debris(Matrix4x4 frame, EnemyAttackFx kind, float t, float size, float fade,
            float seed, bool reduced)
        {
            bool outer = kind == EnemyAttackFx.CuddlesOuterStomp;
            bool crt = kind is EnemyAttackFx.SignalStatic or EnemyAttackFx.SignalSwitch;
            bool heavy = kind is EnemyAttackFx.BossSlam or EnemyAttackFx.BossPhase or EnemyAttackFx.CuddlesStomp;
            int count = reduced ? 5 : heavy ? 14 : 9;
            Color dark = crt ? new Color(.16f, .34f, .34f) : Soot;
            Color color = crt ? Jade : (outer || heavy) ? Copper : Ceramic;
            float drift = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < count; i++)
            {
                Vector3 ray = Ray(seed + i * 2.39996f);
                float r = outer ? Mathf.Lerp(.81f, .97f, drift) :
                    Mathf.Lerp(.18f, .95f + .11f * (i % 3), drift);
                float lift = (.32f + .16f * (i % 5)) * (heavy ? 1.18f : .91f);
                Vector3 p = ray * (size * r) + Vector3.up *
                    (.05f + size * lift * 4f * t * (1f - t) * (outer ? .34f : 1f));
                float spin = seed + i * .70f + t * (6f + i % 4);
                Vector3 a = Vector3.Cross(Vector3.up, ray);
                Vector3 c = Vector3.up * Mathf.Cos(spin) + ray * Mathf.Sin(spin);
                Vector3 b = Vector3.Cross(c, a);
                float width = size * (.079f + .024f * (i % 4)) * (outer ? .48f : 1f);
                FacetedChip(frame, p, a * width, b * (width * .53f),
                    c * (width * (crt ? 2.5f : 1.65f)), Ink(dark, .87f * fade), Ink(color, .94f * fade));
            }
        }

        private void PorcelainScatter(Matrix4x4 frame, float t, float radius, float fade, float seed, bool reduced)
        {
            for (int i = 0; i < (reduced ? 4 : 12); i++)
            {
                float f = Mathf.Min(1f, t * (1.3f + .12f * (i % 4)));
                Vector3 ray = Ray(seed + 2.4f * i);
                Vector3 side = Vector3.Cross(ray, Vector3.up);
                float height = 4f * f * (1f - f) * (.24f + .11f * (i % 5));
                Vector3 p = (ray * (.2f + .82f * f) + Vector3.up * height) * radius;
                var axis = Quaternion.AngleAxis(f * 380f, side);
                FacetedChip(frame, p, side * .06f, axis * ray * .034f, axis * Vector3.up * .115f,
                    Ink(i % 3 == 0 ? Rose : Soot, fade), Ink(Ivory, fade));
            }
        }

        private void MovingStrike(Matrix4x4 frame, EnemyAttackFx kind, float travel, float t, float size,
            float fade, Color color, bool reduced)
        {
            bool claws = kind == EnemyAttackFx.CrawlerClaw;
            bool heavy = kind == EnemyAttackFx.TantrumRush;
            int count = claws ? 3 : 2;
            int steps = reduced ? 6 : 12;
            float swing = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.8f));
            for (int j = 0; j < count; ++j)
            {
                float side = j - (count - 1) * .5f;
                Vector3 Path(float u)
                {
                    float arch = Mathf.Sin(u * Mathf.PI);
                    if (claws)
                        return new Vector3((side * .33f + .32f - .65f * u) * size, .22f * arch - .095f,
                            travel * u + size * (.75f * u + .16f * side));
                    if (heavy)
                        return new Vector3(side * (1.07f + .62f * arch) * size, .88f * (1f - u) - .22f,
                            travel + size * (.88f * arch - .32f + .82f * swing));
                    // Two opposing folds close in front of the hood.
                    float angle = (u - .5f) * 2.85f;
                    return new Vector3(Mathf.Sin(angle) * size, .32f + side * (.8f - .72f * swing) * arch,
                        travel + size * (.96f * Mathf.Cos(angle) + .21f * swing));
                }
                Vector3 last = Path(0);
                Vector3 rim = last, baseEdge = last;
                for (int i = 1; i <= steps; i++)
                {
                    float u = i / (float)steps;
                    Vector3 next = Path(u);
                    float width = size * (heavy ? .24f : .14f) * Mathf.Sin(u * Mathf.PI);
                    Vector3 ridge = next + new Vector3(width, width, -.6f * width);
                    Vector3 heel = next - new Vector3(width, width * .4f, width);
                    Color core = Ink(color, .87f * fade), edge = Ink(Ivory, fade), dark = Ink(Soot, .38f * fade);
                    VolumeFace(frame, last, next, ridge, core, edge);
                    VolumeFace(frame, ridge, rim, last, edge, core);
                    VolumeFace(frame, next, last, heel, core, dark);
                    VolumeFace(frame, baseEdge, heel, last, dark, core);
                    last = next;
                    rim = ridge;
                    baseEdge = heel;
                }
                if (heavy && !reduced)
                    FacetedChip(frame, last, Vector3.right * .08f, Vector3.up * .09f, Vector3.forward * .18f,
                        Ink(Soot, fade), Ink(BloodOrange, fade));
            }
        }

        private void Rift(Matrix4x4 frame, EnemyAttackFx kind, float t, float size, float fade, bool reduced)
        {
            int cuts = reduced ? 1 : kind == EnemyAttackFx.CrawlerClaw ? 3 :
                kind == EnemyAttackFx.BossBite || kind == EnemyAttackFx.CuddlesHug ? 2 : 1;
            Color color = kind is EnemyAttackFx.TantrumRush or EnemyAttackFx.BossBite ? Copper : Ivory;
            float r = size * Mathf.Lerp(.46f, 1.08f, t);
            int steps = reduced ? 6 : 10;
            for (int blade = 0; blade < cuts; blade++)
            for (int i = 0; i < steps; i++)
            {
                float u = i / (float)steps, v = (i + 1f) / steps;
                Vector3 a = BladePoint(u, blade, cuts, r, t);
                Vector3 b = BladePoint(v, blade, cuts, r, t);
                float edge = r * .19f * Mathf.Sin(Mathf.PI * (u + v) * .5f);
                Vector3 c = a + Vector3.up * edge - Vector3.forward * edge * .26f;
                Vector3 d = b + Vector3.up * edge - Vector3.forward * edge * .26f;
                VolumeFace(frame, a, b, d, Ink(Soot, .22f * fade), Ink(color, .91f * fade));
                VolumeFace(frame, a, d, c, Ink(color, .59f * fade), Ink(Ivory, .88f * fade));
                VolumeFace(frame, c, d, b - Vector3.right * (edge * .24f),
                    Ink(color, .75f * fade), Ink(Soot, .30f * fade));
            }
        }

        private static Vector3 BladePoint(float t, int blade, int count, float reach, float sweep)
        {
            float angle = Mathf.Lerp(-1.26f, 1.26f, t) + .27f * sweep;
            float offset = (blade - (count - 1f) * .5f) * .17f;
            return new Vector3(Mathf.Sin(angle) * .83f + offset, .16f + .37f * t + offset * .43f,
                Mathf.Cos(angle) + .30f * sweep) * reach;
        }

        private void Pressure(Matrix4x4 frame, EnemyAttackFx kind, float t, float size, float fade,
            float seed, bool reduced)
        {
            // Widens in world space with separated crest fins and a receding translucent back.
            int ribs = reduced ? 5 : 10;
            Color crest = kind is EnemyAttackFx.SignalBroadcast or EnemyAttackFx.WatcherShot ? Jade :
                kind is EnemyAttackFx.BossLaugh or EnemyAttackFx.MockeryVolley ? Violet : Copper;
            Color dark = Color.Lerp(Soot, crest, .40f);
            float reach = size * Mathf.Lerp(.44f, 1.31f, t);
            float depth = size * Mathf.Lerp(.14f, .94f, t);
            for (int i = 0; i < ribs; i++)
            {
                float angle = -Mathf.PI + (i + .09f) * 2f * Mathf.PI / ribs + .13f * seed;
                float next = angle + .86f * 2f * Mathf.PI / ribs;
                Vector3 a = CrestPoint(angle, reach, depth);
                Vector3 b = CrestPoint(next, reach, depth);
                Vector3 tip = CrestPoint((angle + next) * .5f,
                    reach * (1.09f + .12f * Mathf.Sin(i * 2.35f + seed)), depth + size * .29f);
                Vector3 heel = CrestPoint((angle + next) * .5f, reach * .79f, depth - size * .43f);
                VolumeFace(frame, a, b, tip, Ink(crest, .62f * fade), Ink(Ivory, .92f * fade));
                VolumeFace(frame, b, a, heel, Ink(dark, .56f * fade), Ink(crest, .11f * fade));
                VolumeFace(frame, heel, a, tip, Ink(crest, .26f * fade), Ink(crest, .73f * fade));
            }
        }

        private static Vector3 CrestPoint(float angle, float radius, float depth) =>
            new(radius * Mathf.Cos(angle), .66f * radius * Mathf.Sin(angle), depth);

        private void Coil(Matrix4x4 frame, float t, float length, float fade, float seed, bool reduced)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(length * 5), 3, 34);
            int strands = reduced ? 1 : 2;
            for (int strand = 0; strand < strands; strand++)
            {
                Vector3 last = Vector3.zero;
                for (int i = 1; i <= steps; i++)
                {
                    float u = i / (float)steps;
                    float bell = Mathf.Sin(u * Mathf.PI);
                    float wave = u * 35f + seed + strand * Mathf.PI;
                    Vector3 p = new(.23f * Mathf.Sin(wave) * bell,
                        (.10f + .32f * Mathf.Abs(Mathf.Cos(wave))) * bell * (1f - .71f * t), length * u);
                    float w = (strand == 0 ? .076f : .043f) * (1f - .71f * t);
                    Vector3 ridge = (last + p) * .5f + Vector3.up * (w * 1.3f);
                    Color color = strand == 0 ? Copper : Jade;
                    VolumeFace(frame, last - Vector3.right * w, p - Vector3.right * w, ridge,
                        Ink(color, .70f * fade), Ink(Ivory, .89f * fade));
                    VolumeFace(frame, p + Vector3.right * w, last + Vector3.right * w, ridge,
                        Ink(Soot, .49f * fade), Ink(color, .80f * fade));
                    last = p;
                }
            }
        }

        private void FacetedChip(Matrix4x4 frame, Vector3 p, Vector3 x, Vector3 y, Vector3 z, Color dark, Color light)
        {
            Vector3 a = p + x, b = p + y, c = p - x, d = p - y;
            Vector3 tip = p + z, root = p - z * .68f;
            VolumeFace(frame, a, b, tip, dark, light);
            VolumeFace(frame, b, c, tip, light, dark);
            VolumeFace(frame, c, d, tip, dark, light);
            VolumeFace(frame, d, a, tip, light, dark);
            VolumeFace(frame, b, a, root, dark, light);
            VolumeFace(frame, c, b, root, dark, dark);
            VolumeFace(frame, d, c, root, dark, light);
            VolumeFace(frame, a, d, root, light, dark);
        }

        private void VolumeFace(Matrix4x4 frame, Vector3 a, Vector3 b, Vector3 c, Color face, Color tip) =>
            inkMesh.Triangle(frame.MultiplyPoint3x4(a), frame.MultiplyPoint3x4(b),
                frame.MultiplyPoint3x4(c), face, tip);
    }
}
